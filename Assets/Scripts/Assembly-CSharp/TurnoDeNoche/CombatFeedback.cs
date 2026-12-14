using UnityEngine;

namespace TurnoDeNoche
{
	public sealed class CombatFeedback : MonoBehaviour
	{
		private CombatDirector d;

		private Hud hud;

		private bool[] human = new bool[2];

		private RoundPhase lastPhase;

		private int superDamage;

		public static readonly Color SparkWarm = new Color(1f, 0.62f, 0.25f);

		public static readonly Color SparkCold = new Color(0.7f, 0.85f, 1f);

		private static readonly Color SparkVertice = new Color(0.72f, 0.92f, 1f);

		private static readonly Color ChipMetal = new Color(0.62f, 0.42f, 0.14f);

		private static readonly Color ChipCeramic = new Color(0.85f, 0.84f, 0.8f);

		private static string inkHex;

		private const int TrailCap = 12;

		private readonly Vector3[][] trail = new Vector3[2][]
		{
			new Vector3[12],
			new Vector3[12]
		};

		private readonly int[] trailCount = new int[2];

		private readonly int[] trailSerial = new int[2] { -1, -1 };

		public void Init(CombatDirector director, Hud h, bool humanP1, bool humanP2)
		{
			Unsubscribe();
			d = director;
			hud = h;
			human[0] = humanP1;
			human[1] = humanP2;
			if (inkHex == null)
			{
				inkHex = UIKit.Hex(UIKit.Ink);
			}
			if (!(d == null))
			{
				d.HitResolved += OnHit;
				d.Whiffed += OnWhiff;
				d.RoundEnded += OnRoundEnded;
				d.PhaseChanged += OnPhase;
				d.SuperCue += OnSuperCue;
				d.SuperSequenceStarted += OnSuperSequenceStarted;
			}
		}

		private void OnDestroy()
		{
			Unsubscribe();
		}

		private void Unsubscribe()
		{
			if ((object)d != null)
			{
				d.HitResolved -= OnHit;
				d.Whiffed -= OnWhiff;
				d.RoundEnded -= OnRoundEnded;
				d.PhaseChanged -= OnPhase;
				d.SuperCue -= OnSuperCue;
				d.SuperSequenceStarted -= OnSuperSequenceStarted;
				d = null;
			}
		}

		private static bool IsCeramic(Fighter f, string part)
		{
			if (f != null && f.data != null && f.data.id == "vertice" && part != null)
			{
				if (!part.Contains("Placa") && !part.Contains("Cabeza"))
				{
					return part.Contains("Pecho");
				}
				return true;
			}
			return false;
		}

		private void Rumble(Fighter f, float low, float high, float seconds)
		{
			if (!(f == null) && !(d == null))
			{
				int slot = f.Slot;
				if (slot >= 0 && slot <= 1 && human[slot])
				{
					int slot2 = ((d.Mode == MatchMode.VersusLocal) ? slot : 0);
					InputHub.I.Rumble(slot2, low, high, seconds);
				}
			}
		}

		private void FixedUpdate()
		{
			if (d == null)
			{
				return;
			}
			for (int i = 0; i < 2; i++)
			{
				Fighter fighter = d.Fighters[i];
				if (fighter == null || fighter.Move == null || fighter.State != FighterState.Ataque || !fighter.InActive)
				{
					continue;
				}
				if (trailSerial[i] != fighter.MoveSerial)
				{
					trailSerial[i] = fighter.MoveSerial;
					trailCount[i] = 0;
				}
				Vector3[] array = trail[i];
				if (trailCount[i] < 12)
				{
					array[trailCount[i]++] = fighter.HitboxCenter;
					continue;
				}
				for (int j = 1; j < 12; j++)
				{
					array[j - 1] = array[j];
				}
				array[11] = fighter.HitboxCenter;
			}
		}

		private float HitstopSeconds(in HitEvent e, bool heavy)
		{
			if (d == null)
			{
				return 0.05f;
			}
			int b;
			if (!e.super)
			{
				b = ((e.outcome == HitOutcome.Bloqueo) ? (d.pausaBloqueo + (heavy ? 1 : 0)) : ((!e.knockout) ? (heavy ? d.pausaPesado : d.pausaLigero) : d.pausaKO));
			}
			else
			{
				SuperImpact superImpact = SuperImpactOf(in e, out var ok);
				b = (ok ? superImpact.pausa : 4);
			}
			return (float)Mathf.Max(1, b) / 60f;
		}

		private SuperImpact SuperImpactOf(in HitEvent e, out bool ok)
		{
			ok = false;
			SuperData superData = ((d != null) ? d.ActiveSuper : null);
			if (superData == null && e.attacker != null && e.attacker.data != null)
			{
				superData = e.attacker.data.super;
			}
			if (superData != null && superData.impactos != null && e.superIndex >= 0 && e.superIndex < superData.impactos.Length)
			{
				ok = true;
				return superData.impactos[e.superIndex];
			}
			SuperImpact[] array = ((superData != null && superData.id == "vertice_vectorial") ? SuperTimeline.VerticeImpactos() : ((superData != null && superData.id == "remache_fundicion") ? SuperTimeline.RemacheImpactos() : null));
			if (array != null && e.superIndex >= 0 && e.superIndex < array.Length)
			{
				ok = true;
				return array[e.superIndex];
			}
			return default;
		}

		private static void ContactSurface(in HitEvent e, out Vector3 point, out Vector3 normal)
		{
			Vector3 vector = ((e.direction.sqrMagnitude > 1E-06f) ? e.direction.normalized : Vector3.forward);
			normal = -vector;
			point = (e.super ? (e.point - vector * 0.15f) : e.point);
			Fighter defender = e.defender;
			if (defender == null || defender.data == null || defender.data.zonas == null)
			{
				return;
			}
			RobotRig rig = defender.Rig;
			if (rig == null)
			{
				return;
			}
			HurtboxSpec[] zonas = defender.data.zonas;
			bool super = e.super;
			int num = ((!super && e.zone >= 0 && e.zone < zonas.Length) ? e.zone : (-1));
			Vector3 vector2 = Vector3.zero;
			Vector3 vector3 = Vector3.zero;
			float num2 = 0f;
			if (num >= 0)
			{
				HurtboxSpec hurtboxSpec = zonas[num];
				Transform transform = rig.Bone(hurtboxSpec.hueso);
				if (transform == null)
				{
					num = -1;
				}
				else
				{
					Vector3 vector4 = transform.TransformPoint(hurtboxSpec.desde);
					Vector3 vector5 = transform.TransformPoint(hurtboxSpec.hasta);
					vector2 = Closest(vector4, vector5, e.point);
					vector3 = vector5 - vector4;
					num2 = hurtboxSpec.radio;
				}
			}
			if (num < 0)
			{
				float num3 = float.MaxValue;
				for (int i = 0; i < zonas.Length; i++)
				{
					HurtboxSpec hurtboxSpec2 = zonas[i];
					if ((string.IsNullOrEmpty(e.bone) || !(hurtboxSpec2.hueso == e.bone)) && (string.IsNullOrEmpty(e.part) || !(hurtboxSpec2.pieza == e.part)))
					{
						continue;
					}
					Transform transform2 = rig.Bone(hurtboxSpec2.hueso);
					if (!(transform2 == null))
					{
						Vector3 vector6 = transform2.TransformPoint(hurtboxSpec2.desde);
						Vector3 vector7 = transform2.TransformPoint(hurtboxSpec2.hasta);
						Vector3 vector8 = Closest(vector6, vector7, e.point);
						float magnitude = (e.point - vector8).magnitude;
						float num4 = (super ? (magnitude - hurtboxSpec2.radio * 0.25f) : Mathf.Abs(magnitude - hurtboxSpec2.radio));
						if (num4 < num3)
						{
							num3 = num4;
							num = i;
							vector2 = vector8;
							vector3 = vector7 - vector6;
							num2 = hurtboxSpec2.radio;
						}
					}
				}
				if (num < 0)
				{
					return;
				}
			}
			Vector3 vector9 = e.point - vector2;
			float magnitude2 = vector9.magnitude;
			if (super || magnitude2 < num2 * 0.6f || magnitude2 < 0.0001f)
			{
				vector9 = -vector;
				if (vector3.sqrMagnitude > 1E-06f)
				{
					Vector3 normalized = vector3.normalized;
					Vector3 vector10 = vector9 - Vector3.Dot(vector9, normalized) * normalized;
					if (vector10.sqrMagnitude > 0.05f)
					{
						vector9 = vector10.normalized;
					}
				}
				point = vector2 + vector9 * num2;
			}
			else
			{
				vector9 /= magnitude2;
				if (Vector3.Dot(vector9, -vector) < -0.1f)
				{
					vector9 = (vector9 - vector * 1.2f).normalized;
				}
			}
			normal = vector9;
		}

		private static Vector3 Closest(Vector3 a, Vector3 b, Vector3 p)
		{
			Vector3 vector = b - a;
			float sqrMagnitude = vector.sqrMagnitude;
			if (sqrMagnitude < 1E-08f)
			{
				return a;
			}
			float num = Mathf.Clamp01(Vector3.Dot(p - a, vector) / sqrMagnitude);
			return a + vector * num;
		}

		private static string StruckBone(in HitEvent e)
		{
			if (!string.IsNullOrEmpty(e.bone))
			{
				return e.bone;
			}
			Fighter defender = e.defender;
			if (defender != null && defender.data != null && defender.data.zonas != null && e.zone >= 0 && e.zone < defender.data.zonas.Length)
			{
				return defender.data.zonas[e.zone].hueso;
			}
			RobotRig robotRig = ((defender != null) ? defender.Rig : null);
			if (!(robotRig != null) || !(robotRig.torso != null))
			{
				return "Torso";
			}
			return robotRig.torso.name;
		}

		private static void BlockArms(in HitEvent e, out string main, out string other)
		{
			main = (other = null);
			RobotRig robotRig = ((e.defender != null) ? e.defender.Rig : null);
			if (robotRig == null)
			{
				main = e.bone;
				return;
			}
			string text = ((robotRig.antebrazoL != null) ? robotRig.antebrazoL.name : null);
			string text2 = ((robotRig.antebrazoR != null) ? robotRig.antebrazoR.name : null);
			if (!string.IsNullOrEmpty(e.bone) && (e.bone == text || e.bone == text2))
			{
				main = e.bone;
				other = ((e.bone == text) ? text2 : text);
			}
			else if (robotRig.antebrazoL != null && robotRig.antebrazoR != null)
			{
				bool flag = (robotRig.antebrazoL.position - e.point).sqrMagnitude <= (robotRig.antebrazoR.position - e.point).sqrMagnitude;
				main = (flag ? text : text2);
				other = (flag ? text2 : text);
			}
			else
			{
				main = text ?? text2 ?? e.bone;
			}
		}

		private void OnHit(HitEvent e)
		{
			if (e.attacker == null || e.defender == null)
			{
				return;
			}
			if (e.super)
			{
				OnSuperImpact(in e);
				return;
			}
			_ = AudioHub.I;
			Fx i = Fx.I;
			FightCamera current = FightCamera.Current;
			MoveData move = e.move;
			bool flag = move != null && move.IsSuper;
			bool flag2 = (move != null && move.pesado) | flag;
			float num = HitstopSeconds(in e, flag2);
			ContactSurface(in e, out var point, out var normal);
			Vector3 vector = ((e.direction.sqrMagnitude > 1E-06f) ? e.direction.normalized : e.attacker.Forward);
			Vector3 dir = ((e.sweepDir.sqrMagnitude > 0.01f) ? e.sweepDir : vector);
			RobotPoser poser = e.defender.Poser;
			RobotPoser poser2 = e.attacker.Poser;
			string text = ((!string.IsNullOrEmpty(e.attackerBone)) ? e.attackerBone : ((move != null) ? move.hueso : null));
			if (e.outcome == HitOutcome.Bloqueo)
			{
				BlockArms(in e, out var main, out var other);
				if (poser != null)
				{
					if (!string.IsNullOrEmpty(main))
					{
						poser.PartKick(main, vector, flag2 ? 0.85f : 0.5f);
					}
					if (!string.IsNullOrEmpty(other))
					{
						poser.PartKick(other, vector, flag2 ? 0.45f : 0.25f);
					}
				}
				if (poser2 != null && !string.IsNullOrEmpty(text))
				{
					poser2.ClampHand(text, e.point, num + 0.03f);
				}
				CombatSounds.Block(in e, point, flag2);
				i.BlockBurst(point, normal, flag2 ? 1f : 0.55f);
				i.Dust(e.defender.Position - vector * 0.15f, flag2 ? 0.45f : 0.22f);
				if (current != null)
				{
					current.AddTrauma(flag2 ? 0.12f : 0.05f);
				}
				Rumble(e.defender, flag2 ? 0.35f : 0.18f, 0.05f, flag2 ? 0.1f : 0.06f);
				Rumble(e.attacker, 0.1f, 0.12f, 0.05f);
				string text2 = (flag ? "SÚPER BLOQUEADO" : (e.edge ? "BLOQUEO · CONTRA EL BORDE" : "BLOQUEO"));
				bool flag3 = e.defender.State == FighterState.Rotura;
				if (flag3)
				{
					text2 = "GUARDIA ROTA";
				}
				hud?.Readout(e.defender.Slot, text2, flag3 ? UIKit.Danger : UIKit.Cyan);
				return;
			}
			if (poser != null)
			{
				poser.PartKick(StruckBone(in e), vector, (e.knockout | flag2) ? 1f : ((e.dodgeCounter || e.counter) ? 0.7f : 0.5f));
			}
			if (poser2 != null && !string.IsNullOrEmpty(text))
			{
				poser2.ClampHand(text, e.point, num + 0.03f);
			}
			bool flag4 = IsCeramic(e.defender, e.part);
			CombatSounds.Hit(in e, point, flag2, flag4);
			float strength = ((flag2 || e.knockout) ? 1.15f : ((e.dodgeCounter || e.counter) ? 0.75f : 0.55f));
			i.Sparks(point, normal, dir, strength, SparkWarm);
			i.Star(point, flag2 ? 1f : 0.55f, new Color(1f, 0.85f, 0.6f));
			i.Flash(point, flag2 ? 1f : 0.45f, SparkWarm);
			i.Chips(point, normal + vector * 0.6f, flag2 ? 1f : 0.35f, flag4 ? ChipCeramic : ChipMetal);
			if (flag2 || e.knockout)
			{
				i.Ring(point, 1.1f, 0.16f, new Color(1f, 0.78f, 0.5f));
				i.SmokePuff(point, 0.6f);
				i.Dust(e.defender.Position + vector * 0.1f, 0.7f);
			}
			if (e.knockdown || e.knockout)
			{
				i.Dust(e.defender.Position, 1f);
			}
			if (current != null)
			{
				if (e.knockout)
				{
					current.AddTrauma(0.6f);
					current.Kick(1.5f);
				}
				else if (flag2)
				{
					current.AddTrauma(0.42f);
					current.Kick(1.2f);
				}
				else
				{
					current.AddTrauma((e.dodgeCounter || e.counter) ? 0.16f : 0.1f);
					current.Kick((e.dodgeCounter || e.counter) ? 0.6f : 0.35f);
				}
			}
			Rumble(e.defender, flag2 ? 0.85f : 0.4f, flag2 ? 0.55f : 0.3f, flag2 ? 0.22f : 0.1f);
			Rumble(e.attacker, flag2 ? 0.3f : 0.15f, flag2 ? 0.5f : 0.3f, 0.07f);
			string text3 = (e.dodgeCounter ? "¡CONTRA!" : (e.counter ? "CONTRAGOLPE" : (e.flank ? "POR EL FLANCO" : (flag2 ? "IMPACTO FUERTE" : "IMPACTO"))));
			if (e.edge)
			{
				text3 += " · BORDE";
			}
			if (e.knockdown)
			{
				text3 += " · DERRIBO";
			}
			Color color = ((e.dodgeCounter || e.counter || e.flank) ? UIKit.Ochre : UIKit.Good);
			hud?.Readout(e.attacker.Slot, text3 + "  <color=#" + inkHex + ">-" + e.damage + "</color>", color);
		}

		private void OnSuperImpact(in HitEvent e)
		{
			AudioHub i = AudioHub.I;
			Fx i2 = Fx.I;
			FightCamera current = FightCamera.Current;
			SuperImpact superImpact = SuperImpactOf(in e, out var ok);
			float num = ((ok && superImpact.sacudida > 0f) ? Mathf.Clamp01(superImpact.sacudida) : 0.6f);
			bool flag = e.superFinisher || (ok && superImpact.remate);
			ContactSurface(in e, out var point, out var normal);
			Vector3 vector = ((e.direction.sqrMagnitude > 1E-06f) ? e.direction.normalized : e.attacker.Forward);
			RobotPoser poser = e.defender.Poser;
			if (poser != null)
			{
				poser.PartKick(StruckBone(in e), vector, flag ? 1f : Mathf.Lerp(0.6f, 1f, num));
			}
			string text = (ok ? superImpact.sonido : null);
			if (string.IsNullOrEmpty(text) || !i.Has(text))
			{
				text = "Golpe_Metal_Pesado";
			}
			CombatSounds.SuperImpact(in e, text, point, flag);
			bool flag2 = e.attacker.data != null && e.attacker.data.id == "vertice";
			Color color = (flag2 ? SparkVertice : ExpansionRoster.SparkFor(e.attacker, SparkWarm));
			float num2 = (flag ? 1.5f : Mathf.Lerp(0.9f, 1.35f, num));
			i2.Sparks(point, normal, vector, num2, color);
			if (flag2)
			{
				i2.Sparks(point, normal, -vector, num2 * 0.45f, SparkWarm);
			}
			i2.Star(point, 1f, flag2 ? new Color(0.85f, 0.95f, 1f) : new Color(1f, 0.88f, 0.65f));
			i2.Flash(point, flag ? 1f : 0.8f, color);
			i2.Chips(point, normal + vector * 0.6f, flag ? 1f : 0.7f, IsCeramic(e.defender, e.part) ? ChipCeramic : ChipMetal);
			if (flag)
			{
				i2.SmokePuff(point, 0.8f);
			}
			if (current != null)
			{
				current.AddTrauma(Mathf.Lerp(0.2f, 0.55f, num));
				current.Kick(flag ? 1.5f : (0.9f * num + 0.3f));
			}
			Rumble(e.defender, Mathf.Lerp(0.5f, 1f, num), Mathf.Lerp(0.3f, 0.7f, num), flag ? 0.3f : 0.16f);
			Rumble(e.attacker, Mathf.Lerp(0.25f, 0.5f, num), Mathf.Lerp(0.3f, 0.6f, num), 0.1f);
			superDamage += Mathf.Max(0, e.damage);
			if (flag)
			{
				hud?.Readout(e.attacker.Slot, "¡SÚPER!  <color=#" + inkHex + ">-" + superDamage + "</color>", UIKit.Ochre);
			}
		}

		private void OnSuperSequenceStarted(Fighter atk, Fighter vic, SuperData sd)
		{
			superDamage = 0;
		}

		private void OnSuperCue(SuperCueEvent e)
		{
			if (!e.sound && !string.IsNullOrEmpty(e.cue.nombre))
			{
				Fx.I.PlayCue(e);
			}
		}

		private void OnWhiff(Fighter f, MoveData m, WhiffReason reason)
		{
			if (f == null || f.data == null)
			{
				return;
			}
			AudioHub i = AudioHub.I;
			string prefijoSonido = f.data.prefijoSonido;
			bool flag = m != null && (m.pesado || m.IsSuper);
			Vector3 pos = f.Position + Vector3.up * 1.1f;
			bool num = reason != WhiffReason.Interrumpido;
			if (num && f.Poser != null)
			{
				f.Poser.Overreach(f.Forward, flag ? 1f : 0.4f);
			}
			int slot = f.Slot;
			if (num && slot >= 0 && slot < 2 && m != null && trailSerial[slot] == f.MoveSerial && trailCount[slot] >= 2)
			{
				Vector3[] array = trail[slot];
				float strength = (flag ? 1f : 0.7f);
				for (int j = 1; j < trailCount[slot]; j++)
				{
					Fx.I.Streak(array[j - 1], array[j], strength);
				}
				trailCount[slot] = 0;
			}
			if (m != null && (m.avanceFallo > 0.01f || m.pesado || m.IsSuper))
			{
				i.Play(prefijoSonido + "_Desequilibrio", pos, 0.85f, 1f, SoundCat.Efectos, 0.7f, 40);
				i.Play("Raspado", f.Position + f.Forward * 0.4f, 0.6f, 1f, SoundCat.Efectos, 0.7f, 90);
				Fx.I.Dust(f.Position + f.Forward * 0.45f, 0.3f);
			}
			else
			{
				i.Play(prefijoSonido + "_ServoCorto", pos, 0.35f, 0.9f, SoundCat.Efectos, 0.7f, 120);
			}
			string text = ((!(m != null) || !m.IsSuper) ? (reason switch
			{
				WhiffReason.FueraDeAlcance => "FALLO · FUERA DE ALCANCE", 
				WhiffReason.Esquivado => "FALLO · ESQUIVADO", 
				_ => "FALLO", 
			}) : ((reason == WhiffReason.Esquivado) ? "SÚPER · ESQUIVADO" : "SÚPER · FALLO"));
			hud?.Readout(f.Slot, text, UIKit.Dim);
			if (reason == WhiffReason.Esquivado && f.Opponent != null && m != null)
			{
				hud?.Readout(f.Opponent.Slot, (m.recuperacion + m.recuperacionExtraFallo > 0.35f || m.IsSuper) ? "ESQUIVA · ¡CASTIGA!" : "ESQUIVA", UIKit.Ochre);
			}
		}

		private void OnRoundEnded(int winner, RoundEndReason reason)
		{
			AudioHub i = AudioHub.I;
			if (reason == RoundEndReason.KO || reason == RoundEndReason.DobleKO)
			{
				i.Play2D("UI_KO", 1f, 1f, SoundCat.Efectos);
				i.Duck(0.25f, 2.5f);
				i.PlayDelayed(0.5f, "Publico_Ovacion", Vector3.zero, 0.8f, 1f, SoundCat.Ambiente, 0f, 150);
				Fighter target = ((winner >= 0) ? d.Fighters[1 - winner] : d.Fighters[0]);
				FightCamera.Current?.PlayShot(FightCamera.Shot.KO, target);
				hud?.Announce("K.O.", (winner >= 0) ? (d.Fighters[winner].data.nombre.ToUpperInvariant() + " GANA LA RONDA") : "DOBLE K.O.", UIKit.Ochre, 2.4f, band: true);
			}
			else
			{
				i.Play2D("UI_Tiempo", 1f, 1f, SoundCat.Efectos);
				string small = ((winner >= 0) ? (d.Fighters[winner].data.nombre.ToUpperInvariant() + " GANA POR INTEGRIDAD") : "EMPATE");
				hud?.Announce("TIEMPO", small, UIKit.Ink, 2.4f, band: true);
			}
			if (reason == RoundEndReason.Tiempo)
			{
				InputHub.I.StopAllRumble();
			}
		}

		private void OnPhase(RoundPhase p)
		{
			AudioHub i = AudioHub.I;
			FightCamera current = FightCamera.Current;
			RoundPhase roundPhase = lastPhase;
			lastPhase = p;
			trailCount[0] = (trailCount[1] = 0);
			superDamage = 0;
			switch (p)
			{
			case RoundPhase.Intro:
				current?.PlayShot(FightCamera.Shot.IntroA, d.Fighters[0]);
				break;
			case RoundPhase.Preparados:
				if (current != null)
				{
					if (roundPhase == RoundPhase.Intro)
					{
						current.ReturnToCombat();
					}
					else
					{
						current.CutToCombat();
					}
				}
				if (d.Mode != MatchMode.Entrenamiento)
				{
					bool flag = d.Wins[0] == d.rondasParaGanar - 1 && d.Wins[1] == d.rondasParaGanar - 1;
					hud?.Announce(flag ? "RONDA FINAL" : ("RONDA " + d.Round), (GameCatalog.I != null && GameCatalog.I.Arena(Session.ArenaId) != null) ? (GameCatalog.I.Arena(Session.ArenaId).nombre ?? "").ToUpperInvariant() : "", UIKit.Ink, d.duracionPreparados);
					i.Play2D("UI_Ronda", 0.9f, 1f, SoundCat.Efectos);
				}
				break;
			case RoundPhase.Combate:
				if (current != null)
				{
					if (roundPhase == RoundPhase.Preparados)
					{
						current.ReturnToCombat();
					}
					else
					{
						current.CutToCombat();
					}
				}
				if (d.Mode != MatchMode.Entrenamiento)
				{
					hud?.Announce("¡PELEA!", null, UIKit.Ochre, 0.8f);
					i.Play2D("UI_Pelea", 1f, 1f, SoundCat.Efectos);
				}
				break;
			case RoundPhase.FinPartida:
				current?.ReturnToCombat();
				break;
			case RoundPhase.FinRonda:
				break;
			}
		}
	}
}
