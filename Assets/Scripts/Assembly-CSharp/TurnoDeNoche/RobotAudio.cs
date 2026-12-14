using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	[RequireComponent(typeof(Fighter))]
	public sealed class RobotAudio : MonoBehaviour
	{
		private struct Pending
		{
			public float at;

			public string group;

			public Vector3 pos;

			public float vol;

			public float pitch;
		}

		private struct CueVoice
		{
			public AudioHub.VoiceRef voice;

			public bool hasDuration;
		}

		private const float WhooshLead = 0.05f;

		private const float StepCooldown = 0.4f;

		private const float GiroCooldown = 0.35f;

		private const float GuardSwallow = 0.2f;

		private const float GuardAfterBlock = 0.35f;

		private const float GuardRepeat = 0.15f;

		private const float LandedWindow = 0.6f;

		private const int MaxCueVoices = 12;

		private const float SuperCueSpatial = 0.5f;

		private const int SuperCuePriority = 8;

		public const float ContactoDerribo = 0.49f;

		public const float ContactoKO = 0.59f;

		private const float EspaldaSeIncorpora = 0.1f;

		private const float EspaldaPie1 = 0.5f;

		private const float EspaldaPie2 = 0.62f;

		private const float EstabilizaCooldown = 0.8f;

		private const float HidraulicaCooldown = 0.7f;

		private Fighter f;

		private CombatDirector dir;

		private string P;

		private bool heavyBody;

		private AudioHub.LoopHandle motor;

		private AudioHub.LoopHandle servo;

		private readonly List<Pending> pending = new List<Pending>(8);

		private readonly CueVoice[] cueVoices = new CueVoice[12];

		private float lastYaw;

		private float servoLevel;

		private float giroCooldown;

		private float arranqueCooldown;

		private float frenadoCooldown;

		private float motorLevel = 1f;

		private float sequenceDim = 1f;

		private float dimLevel = 1f;

		private FighterState lastState = FighterState.Espera;

		private int whooshSerial = -1;

		private AudioHub.VoiceRef charge;

		private int chargeSerial = -1;

		private AudioHub.VoiceRef guard;

		private float guardAt = -10f;

		private float blockHitAt = -10f;

		private float superVictimExitAt = -10f;

		private string gPaso;

		private string gContrapeso;

		private string gServoCorto;

		private string gEsquiva;

		private string gBrazo;

		private string gArranque;

		private string gFrenado;

		private string gGiro;

		private string gGuardia;

		private string gLevantada;

		private string gVictoria;

		private string gCaida;

		private string gAlarma;

		private string gAlarmaCritica;

		private string gAterriza;

		private string gEstabiliza;

		private string gAturdido;

		private string gSuperActiva;

		private string gSuperEnergia;

		private string gSuperEjecucion;

		private string gSuperFin;

		private int alarmStage;

		private bool caidaPendiente;

		private AudioHub.VoiceRef arrastre;

		private int espaldaPaso;

		private int aterrizaSerial = -1;

		private float estabilizaCooldown;

		private float hidraulicaCooldown;

		public void Init(Fighter fighter)
		{
			if (fighter == null || fighter.data == null || f != null)
			{
				return;
			}
			f = fighter;
			P = (string.IsNullOrEmpty(f.data.prefijoSonido) ? "Remache" : f.data.prefijoSonido);
			heavyBody = ExpansionRoster.HeavyBody(P);
			gPaso = P + "_Paso";
			gContrapeso = P + "_Contrapeso";
			gServoCorto = P + "_ServoCorto";
			gEsquiva = P + "_Esquiva";
			gBrazo = P + "_Brazo";
			gArranque = P + "_Arranque";
			gFrenado = P + "_Frenado";
			gGiro = P + "_Giro";
			gGuardia = P + "_Guardia";
			gLevantada = P + "_Levantada";
			gVictoria = P + "_Victoria";
			gCaida = (heavyBody ? "Caida_Pesada" : "Caida_Ligera");
			gAlarma = P + "_Alarma";
			gAlarmaCritica = P + "_AlarmaCritica";
			gAterriza = P + "_Aterriza";
			gEstabiliza = P + "_Estabiliza";
			gAturdido = P + "_Aturdido";
			gSuperActiva = P + "_SuperActiva";
			gSuperEnergia = P + "_SuperEnergia";
			gSuperEjecucion = P + "_SuperEjecucion";
			gSuperFin = P + "_SuperFin";
			AudioHub i = AudioHub.I;
			motor = i.StartLoop(P + "_Motor", base.transform, 0.22f, 1f, SoundCat.Efectos, 0.75f);
			if (motor != null)
			{
				motor.persistent = true;
			}
			if (i.Has(P + "_ServoBucle"))
			{
				servo = i.StartLoop(P + "_ServoBucle", (f.Rig != null && f.Rig.cintura != null) ? f.Rig.cintura : base.transform, 0f, 1f, SoundCat.Efectos, 0.75f);
				if (servo != null)
				{
					servo.persistent = true;
				}
			}
			lastYaw = f.Yaw;
			lastState = f.State;
			whooshSerial = f.MoveSerial;
			f.Footstep += OnFootstep;
			f.MoveStarted += OnMoveStarted;
			f.MoveActive += OnMoveActive;
			f.StateChanged += OnState;
			if (f.Damage != null)
			{
				f.Damage.PartDetached += OnPartDetached;
			}
			TrySubscribeDirector();
		}

		private void TrySubscribeDirector()
		{
			CombatDirector instance = CombatDirector.Instance;
			if (!(instance == null) && !(instance == dir))
			{
				UnsubscribeDirector();
				dir = instance;
				dir.SuperCue += OnSuperCue;
				dir.SuperStarted += OnSuperStarted;
				dir.SuperSequenceStarted += OnSuperSequenceStarted;
				dir.SuperSequenceEnded += OnSuperSequenceEnded;
			}
		}

		private void UnsubscribeDirector()
		{
			if ((object)dir != null)
			{
				dir.SuperCue -= OnSuperCue;
				dir.SuperStarted -= OnSuperStarted;
				dir.SuperSequenceStarted -= OnSuperSequenceStarted;
				dir.SuperSequenceEnded -= OnSuperSequenceEnded;
				dir = null;
			}
		}

		private void OnDestroy()
		{
			UnsubscribeDirector();
			if ((object)f != null)
			{
				f.Footstep -= OnFootstep;
				f.MoveStarted -= OnMoveStarted;
				f.MoveActive -= OnMoveActive;
				f.StateChanged -= OnState;
				if ((object)f.Damage != null)
				{
					f.Damage.PartDetached -= OnPartDetached;
				}
			}
			pending.Clear();
			if (AudioHub.Exists)
			{
				AudioHub i = AudioHub.I;
				StopOwnedVoices(0.06f);
				i.StopLoop(motor);
				i.StopLoop(servo);
				motor = (servo = null);
			}
		}

		private static AudioSource Hub(string group, Vector3 pos, float vol, float pitch, int priority = 128)
		{
			return AudioHub.I.Play(group, pos, vol, pitch, SoundCat.Efectos, 0.7f, priority);
		}

		private void Schedule(float delay, string group, Vector3 pos, float vol, float pitch)
		{
			pending.Add(new Pending
			{
				at = Time.time + delay,
				group = group,
				pos = pos,
				vol = vol,
				pitch = pitch
			});
		}

		private void OnPartDetached(ArmorPart part, Vector3 pos)
		{
			Hub("Placa_Cae", pos, 0.9f, 1f);
		}

		private void OnFootstep(Fighter x, bool left, float intensity, Vector3 pos)
		{
			if (x.State == FighterState.SuperVictima)
			{
				return;
			}
			float num = Mathf.Clamp01(intensity);
			if (heavyBody)
			{
				Hub(gPaso, pos, 0.55f + 0.45f * num, 0.96f + 0.06f * num, 90);
				Schedule(0.085f + 0.03f * (1f - num), gContrapeso, pos + Vector3.up * 1.2f, 0.35f + 0.35f * num, 1f);
				if (num > 0.75f)
				{
					Fx.I.Dust(pos, 0.35f * num);
				}
				if (hidraulicaCooldown <= 0f && x.State == FighterState.Locomocion && x.data != null && x.Velocity.magnitude > x.data.velocidadAvance * 0.8f)
				{
					Hub("Remache_Hidraulica", pos + Vector3.up * 0.6f, 0.22f, 1f, 130);
					hidraulicaCooldown = 0.7f;
				}
			}
			else
			{
				Hub(gPaso, pos, 0.35f + 0.4f * num, 1.02f + 0.05f * num, 100);
				Hub(gServoCorto, pos + Vector3.up * 0.6f, 0.18f + 0.2f * num, left ? 1.06f : 1.12f, 140);
			}
		}

		private void OnMoveStarted(Fighter x, MoveData m)
		{
			if (m == null)
			{
				return;
			}
			if (m.IsDodge)
			{
				Hub(gEsquiva, x.Position + Vector3.up, 0.85f, 1f, 70);
				return;
			}
			StopCharge(0.03f);
			if (m.IsSuper)
			{
				whooshSerial = x.MoveSerial;
				return;
			}
			Vector3 hitboxCenter = x.HitboxCenter;
			float num = Mathf.Max(0f, x.StateTime);
			if (!string.IsNullOrEmpty(m.sonidoCarga) && num < m.anticipacion - 0.02f)
			{
				float num2 = m.anticipacion - num;
				Transform transform = ((x.Rig != null) ? x.Rig.Bone(m.hueso) : null);
				charge = AudioHub.I.PlayTracked(m.sonidoCarga, hitboxCenter, 1f, 1f, SoundCat.Efectos, 0.7f, 0, (transform != null) ? transform : base.transform, num2 + 0.02f, 0.04f, num, 0.02f);
				chargeSerial = x.MoveSerial;
				AudioHub.I.Duck(0.4f, num2 + 0.35f);
			}
			Hub(gBrazo, hitboxCenter, m.pesado ? 0.38f : 0.24f, m.pesado ? 0.94f : 1.05f, 110);
			CheckWhoosh();
		}

		private void OnMoveActive(Fighter x, MoveData m)
		{
			if (!(m == null) && !m.IsDodge && !m.IsSuper)
			{
				CheckWhoosh();
				StopCharge(0.03f);
				if (!string.IsNullOrEmpty(m.sonidoBarrido))
				{
					Hub(m.sonidoBarrido, x.HitboxCenter, 0.75f, 1f, 30);
				}
			}
		}

		private void CheckWhoosh()
		{
			if (!(f == null) && f.IsAttacking)
			{
				MoveData move = f.Move;
				if (!(move == null) && !move.IsSuper && !move.IsDodge && f.MoveSerial != whooshSerial && !(f.StateTime < move.anticipacion - 0.05f))
				{
					whooshSerial = f.MoveSerial;
					Hub(move.pesado ? "Aire_Pesado" : "Aire_Ligero", f.HitboxCenter, move.pesado ? 0.9f : 0.65f, 1f, 60);
				}
			}
		}

		private void StopCharge(float fade)
		{
			if (charge.IsValid)
			{
				if (AudioHub.Exists)
				{
					AudioHub.I.Stop(charge, fade);
				}
				charge = default;
				chargeSerial = -1;
			}
		}

		private void OnState(Fighter x, FighterState s)
		{
			FighterState fighterState = lastState;
			lastState = s;
			Vector3 vector = x.Position + Vector3.up;
			float time = Time.time;
			if (fighterState == FighterState.SuperVictima && s != FighterState.SuperVictima)
			{
				superVictimExitAt = time;
			}
			bool flag = time - superVictimExitAt < 0.6f;
			if (s != FighterState.Derribo && s != FighterState.KO)
			{
				caidaPendiente = false;
			}
			switch (s)
			{
			case FighterState.Guardia:
				if ((fighterState == FighterState.Impacto || fighterState == FighterState.Rotura) && estabilizaCooldown <= 0f)
				{
					Hub(gEstabiliza, vector, 0.45f, 1f, 120);
					estabilizaCooldown = 0.8f;
				}
				break;
			case FighterState.Arranque:
				if (arranqueCooldown <= 0f)
				{
					Hub(gArranque, vector, 0.45f, 1f, 120);
					arranqueCooldown = 0.4f;
				}
				break;
			case FighterState.Frenado:
				if (frenadoCooldown <= 0f)
				{
					Hub(gFrenado, x.Position, 0.5f, 1f, 120);
					frenadoCooldown = 0.4f;
				}
				break;
			case FighterState.Giro:
				if (giroCooldown <= 0f)
				{
					Hub(gGiro, vector, 0.55f, 1f, 110);
					giroCooldown = 0.35f;
				}
				break;
			case FighterState.Bloqueo:
				if (fighterState != FighterState.BloqueoImpacto && fighterState != FighterState.Bloqueo && fighterState != FighterState.Rotura && time - blockHitAt > 0.35f && time - guardAt > 0.15f)
				{
					guard = AudioHub.I.PlayTracked(gGuardia, vector + Vector3.up * 0.3f, 0.3f, 1f, SoundCat.Efectos, 0.7f, 120);
					guardAt = time;
				}
				break;
			case FighterState.BloqueoImpacto:
				blockHitAt = time;
				SwallowGuard(time);
				StopCharge(0.03f);
				break;
			case FighterState.Rotura:
				blockHitAt = time;
				SwallowGuard(time);
				StopCharge(0.03f);
				StopStartupCues(0.05f);
				Hub("Rotura_Guardia", vector + Vector3.up * 0.4f, 1f, 1f, 20);
				Schedule(0.12f, gAturdido, vector + Vector3.up * 0.4f, 0.6f, 1f);
				break;
			case FighterState.Impacto:
				StopCharge(0.03f);
				StopStartupCues(0.05f);
				break;
			case FighterState.Derribo:
				StopCharge(0.03f);
				StopStartupCues(0.05f);
				if (!flag)
				{
					caidaPendiente = true;
				}
				else
				{
					espaldaPaso = 1;
				}
				break;
			case FighterState.Levantada:
				Hub(gLevantada, vector, 0.7f, 1f, 60);
				break;
			case FighterState.KO:
				StopCharge(0.03f);
				StopStartupCues(0.05f);
				if (!flag && fighterState != FighterState.Derribo)
				{
					caidaPendiente = true;
				}
				Hub("KO_Apagado", vector + Vector3.up * 0.5f, 0.9f, heavyBody ? 0.85f : 1.1f, 10);
				break;
			case FighterState.Victoria:
				Hub(gVictoria, vector, 0.7f, 1f, 80);
				break;
			case FighterState.SuperVictima:
				StopCharge(0.03f);
				SwallowGuard(time);
				StopCueVoices(0.05f, onlyWithDuration: true);
				break;
			case FighterState.Intro:
			case FighterState.Espera:
				ResetLayers();
				break;
			case FighterState.Locomocion:
			case FighterState.Esquiva:
			case FighterState.Ataque:
			case FighterState.SuperAtaque:
				break;
			}
		}

		private void SwallowGuard(float now)
		{
			if (guard.IsValid)
			{
				if (now - guardAt < 0.2f && AudioHub.Exists)
				{
					AudioHub.I.Stop(guard, 0.02f);
				}
				guard = default;
			}
		}

		private void ResetLayers()
		{
			pending.Clear();
			StopOwnedVoices(0.05f);
			giroCooldown = (arranqueCooldown = (frenadoCooldown = 0f));
			blockHitAt = (guardAt = (superVictimExitAt = -10f));
			sequenceDim = 1f;
			caidaPendiente = false;
			espaldaPaso = 0;
			estabilizaCooldown = (hidraulicaCooldown = 0f);
			if (f != null)
			{
				whooshSerial = (aterrizaSerial = f.MoveSerial);
			}
		}

		private void StopOwnedVoices(float fade)
		{
			StopCharge(fade);
			if (guard.IsValid && AudioHub.Exists)
			{
				AudioHub.I.Stop(guard, fade);
			}
			guard = default;
			if (arrastre.IsValid && AudioHub.Exists)
			{
				AudioHub.I.Stop(arrastre, fade);
			}
			arrastre = default;
			StopCueVoices(fade, onlyWithDuration: false);
		}

		private void OnSuperStarted(Fighter who, SuperData sd)
		{
			if (!(who != f) && !(f == null))
			{
				whooshSerial = f.MoveSerial;
				StopCharge(0.03f);
				float num = ((sd != null && sd.golpe != null) ? sd.golpe.anticipacion : 0.5f);
				AudioHub.I.Duck(0.45f, num + 0.3f);
				Vector3 pos = f.Position + Vector3.up * 1.4f;
				PlaySuperLayer(gSuperActiva, pos, 0.55f, null, 0f, cutWithSuper: true);
				PlaySuperLayer(gSuperEnergia, pos, 0.45f, base.transform, num, cutWithSuper: true);
			}
		}

		private void PlaySuperLayer(string group, Vector3 pos, float vol, Transform follow, float duration, bool cutWithSuper)
		{
			AudioHub.VoiceRef v = AudioHub.I.PlayTracked(group, pos, vol, 1f, SoundCat.Efectos, 0.5f, 8, follow, duration, 0.06f, 0f, 0.015f);
			if (v.IsValid)
			{
				RememberCue(v, cutWithSuper);
			}
		}

		private void OnSuperSequenceStarted(Fighter atk, Fighter vic, SuperData sd)
		{
			if (!(f == null) && (!(atk != f) || !(vic != f)))
			{
				sequenceDim = 0.55f;
				if (atk == f)
				{
					AudioHub.I.Duck(0.3f, ((sd != null) ? sd.duracion : 2f) + 0.5f);
					PlaySuperLayer(gSuperEjecucion, f.Position + Vector3.up * 1.4f, 0.5f, null, 0f, cutWithSuper: true);
				}
			}
		}

		private void OnSuperSequenceEnded(Fighter atk, Fighter vic, SuperData sd, bool ko)
		{
			if (!(f == null) && (!(atk != f) || !(vic != f)))
			{
				sequenceDim = 1f;
				StopCueVoices(0.15f, onlyWithDuration: true);
				if (atk == f && sd != null && dir != null && dir.SuperTime >= sd.duracion - 0.05f)
				{
					PlaySuperLayer(gSuperFin, f.Position + Vector3.up * 1.4f, 0.45f, null, 0f, cutWithSuper: false);
				}
			}
		}

		private void OnSuperCue(SuperCueEvent e)
		{
			if (!e.sound || f == null || e.owner != f)
			{
				return;
			}
			string nombre = e.cue.nombre;
			if (!string.IsNullOrEmpty(nombre))
			{
				AudioHub i = AudioHub.I;
				float volume = ((e.cue.intensidad > 0f) ? e.cue.intensidad : 1f) * CueVolume(nombre);
				float duracion = e.cue.duracion;
				bool flag = duracion > 0.01f;
				AudioHub.VoiceRef v = i.PlayTracked(follow: (flag && e.anchor != null) ? e.anchor : null, fadeOut: flag ? Mathf.Clamp(duracion * 0.25f, 0.03f, 0.2f) : 0.08f, group: nombre, pos: e.position, volume: volume, pitch: 1f, cat: SoundCat.Efectos, spatial: 0.5f, priority: 8, duration: flag ? duracion : 0f, startTime: 0f, pitchJitter: 0.015f);
				if (v.IsValid)
				{
					RememberCue(v, flag);
				}
				if (nombre == "Caida_Super")
				{
					Hub(gCaida, e.position, 0.45f, 1f, 30);
				}
			}
		}

		private static float CueVolume(string group)
		{
			return group switch
			{
				"Remache_SuperPie" => 1f, 
				"Remache_SuperSeguros" => 0.75f, 
				"Remache_SuperCompresion" => 0.85f, 
				"Remache_SuperDescarga" => 1f, 
				"Remache_SuperCierre" => 0.8f, 
				"Remache_SuperVapor" => 0.6f, 
				"Remache_SuperFallo" => 0.9f, 
				"Vertice_SuperAgacha" => 0.7f, 
				"Vertice_SuperCarga" => 0.8f, 
				"Vertice_SuperCarrera" => 0.9f, 
				"Vertice_SuperFrenazo" => 0.85f, 
				"Caida_Super" => 1f, 
				_ => 1f, 
			};
		}

		private void RememberCue(AudioHub.VoiceRef v, bool hasDuration)
		{
			int num = -1;
			AudioHub i = AudioHub.I;
			for (int j = 0; j < cueVoices.Length; j++)
			{
				if (!cueVoices[j].voice.IsValid || !i.IsPlaying(cueVoices[j].voice))
				{
					num = j;
					break;
				}
			}
			if (num < 0)
			{
				num = 0;
				for (int k = 0; k < cueVoices.Length; k++)
				{
					if (!cueVoices[k].hasDuration)
					{
						num = k;
						break;
					}
				}
			}
			cueVoices[num] = new CueVoice
			{
				voice = v,
				hasDuration = hasDuration
			};
		}

		private void StopCueVoices(float fade, bool onlyWithDuration)
		{
			bool exists = AudioHub.Exists;
			for (int i = 0; i < cueVoices.Length; i++)
			{
				CueVoice cueVoice = cueVoices[i];
				if (cueVoice.voice.IsValid && (!onlyWithDuration || cueVoice.hasDuration))
				{
					if (exists)
					{
						AudioHub.I.Stop(cueVoice.voice, fade);
					}
					cueVoices[i] = default;
				}
			}
		}

		private void StopStartupCues(float fade)
		{
			if (!InSuperSequence())
			{
				StopCueVoices(fade, onlyWithDuration: true);
			}
		}

		private bool InSuperSequence()
		{
			if (f != null)
			{
				if (!f.InSuperSequence)
				{
					if (dir != null && dir.SuperSequenceActive)
					{
						if (!(dir.SuperAttacker == f))
						{
							return dir.SuperVictim == f;
						}
						return true;
					}
					return false;
				}
				return true;
			}
			return false;
		}

		private bool InSuperContext()
		{
			if (f != null)
			{
				if (!InSuperSequence())
				{
					if (f.IsAttacking && f.Move != null)
					{
						return f.Move.IsSuper;
					}
					return false;
				}
				return true;
			}
			return false;
		}

		private void FixedUpdate()
		{
			if (!(f == null))
			{
				CheckWhoosh();
				if (charge.IsValid && (chargeSerial != f.MoveSerial || !f.IsAttacking || f.Move == null || f.StateTime >= f.Move.anticipacion))
				{
					StopCharge(0.03f);
				}
				TickCaida();
				TickLevantadaEspalda();
				TickAterrizaje();
			}
		}

		private void TickCaida()
		{
			if (caidaPendiente)
			{
				bool flag = f.State == FighterState.KO;
				if (!flag && f.State != FighterState.Derribo)
				{
					caidaPendiente = false;
				}
				else if (!(f.StateTime < (flag ? 0.59f : 0.49f) - 0.0001f))
				{
					caidaPendiente = false;
					Hub(gCaida, f.Position, 1f, flag ? 0.92f : 1f, flag ? 10 : 20);
					Fx.I.Dust(f.Position, flag ? 1.2f : (heavyBody ? 1f : 0.7f));
					arrastre = AudioHub.I.PlayTracked("Arrastre", f.Position, 0.3f, 1f, SoundCat.Efectos, 0.7f, 100, null, 0.45f, 0.18f);
				}
			}
		}

		private void TickLevantadaEspalda()
		{
			if (espaldaPaso == 0)
			{
				return;
			}
			float num = 0.45000005f;
			float num2;
			if (f.State == FighterState.Derribo)
			{
				num2 = f.StateTime - (1.05f - num);
			}
			else
			{
				if (f.State != FighterState.Levantada)
				{
					espaldaPaso = 0;
					return;
				}
				num2 = num + f.StateTime;
			}
			if (espaldaPaso == 1)
			{
				if (!(num2 < 0.1f))
				{
					Hub(gServoCorto, f.Position + Vector3.up * 0.8f, 0.55f, 0.92f, 100);
					espaldaPaso = 2;
				}
			}
			else if (!(num2 < ((espaldaPaso == 2) ? 0.5f : 0.62f)))
			{
				Hub(gPaso, f.Position, 0.3f, 1f, 110);
				espaldaPaso = ((espaldaPaso == 2) ? 3 : 0);
			}
		}

		private void TickAterrizaje()
		{
			if (f.IsDodging && !(f.Move == null) && f.MoveSerial != aterrizaSerial && !(f.StateTime < f.Move.ActiveEnd - 0.0001f))
			{
				aterrizaSerial = f.MoveSerial;
				Hub(gAterriza, f.Position, 0.35f, 1f, 110);
			}
		}

		private void Update()
		{
			if (f == null)
			{
				return;
			}
			if (dir == null)
			{
				TrySubscribeDirector();
			}
			float deltaTime = Time.deltaTime;
			giroCooldown -= deltaTime;
			arranqueCooldown -= deltaTime;
			frenadoCooldown -= deltaTime;
			estabilizaCooldown -= deltaTime;
			hidraulicaCooldown -= deltaTime;
			int num = ((f.Health01 < 0.15f) ? 2 : ((f.Health01 < 0.35f) ? 1 : 0));
			if (num > alarmStage && f.Health > 0f && !f.IsKO)
			{
				Hub((num == 2) ? gAlarmaCritica : gAlarma, f.Position + Vector3.up * 1.5f, 0.8f, 1f, 40);
			}
			alarmStage = num;
			float time = Time.time;
			for (int num2 = this.pending.Count - 1; num2 >= 0; num2--)
			{
				if (!(time < this.pending[num2].at))
				{
					Pending pending = this.pending[num2];
					this.pending.RemoveAt(num2);
					Hub(pending.group, pending.pos, pending.vol, pending.pitch, 120);
				}
			}
			if (!InSuperContext())
			{
				for (int i = 0; i < cueVoices.Length; i++)
				{
					if (cueVoices[i].voice.IsValid && cueVoices[i].hasDuration)
					{
						AudioHub.I.Stop(cueVoices[i].voice, 0.1f);
						cueVoices[i] = default;
					}
				}
				if (sequenceDim < 1f)
				{
					sequenceDim = 1f;
				}
			}
			float magnitude = f.Velocity.magnitude;
			float num3 = (f.IsAttacking ? 0.25f : 0f);
			float num4 = (f.IsKO ? 0f : 1f);
			motorLevel = Mathf.MoveTowards(motorLevel, num4, deltaTime * ((num4 < motorLevel) ? 0.6f : 2f));
			dimLevel = Mathf.MoveTowards(dimLevel, sequenceDim, deltaTime * 2.5f);
			if (motor != null)
			{
				float vol = (0.16f + 0.08f * Mathf.Clamp01(magnitude / 2f) + num3 * 0.3f) * motorLevel * dimLevel;
				float b = (heavyBody ? 0.95f : 1f) + 0.12f * Mathf.Clamp01(magnitude / 2.5f) + num3 * 0.2f;
				motor.Set(vol, Mathf.Lerp(0.45f, b, motorLevel));
			}
			float num5 = ((deltaTime > 0f) ? (Mathf.Abs(Mathf.DeltaAngle(lastYaw, f.Yaw)) / deltaTime) : 0f);
			lastYaw = f.Yaw;
			float num6 = Mathf.Clamp01(num5 / 280f) * 0.8f + Mathf.Clamp01(magnitude / 2.8f) * 0.35f + (f.IsDodging ? 0.6f : 0f);
			servoLevel = Mathf.MoveTowards(servoLevel, num6 * motorLevel * dimLevel, deltaTime * 5f);
			if (servo != null)
			{
				servo.Set(servoLevel * 0.5f, 0.85f + servoLevel * 0.6f);
			}
		}
	}
}
