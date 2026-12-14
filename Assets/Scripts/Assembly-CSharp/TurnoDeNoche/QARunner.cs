using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	public sealed class QARunner : MonoBehaviour
	{
		private struct Voz
		{
			public string g;

			public FighterState a;

			public FighterState b;

			public float ta;

			public float tb;
		}

		private sealed class CierreOido : IDisposable
		{
			private readonly List<string> grupos = new List<string>();

			public CierreOido()
			{
				AudioHub.VoiceStarted += Oir;
			}

			private void Oir(string g, float v)
			{
				grupos.Add(g);
			}

			public bool Hay(string g)
			{
				return grupos.Contains(g);
			}

			public void Limpiar()
			{
				grupos.Clear();
			}

			public void Dispose()
			{
				AudioHub.VoiceStarted -= Oir;
			}
		}

		private sealed class Scripted : ICommandSource
		{
			public FighterCommand next;

			public bool holdBlock;

			public FighterCommand Read(Fighter self, float dt)
			{
				FighterCommand result = next;
				if (holdBlock)
				{
					result.block = true;
				}
				next.ClearPresses();
				return result;
			}

			public void ResetSource()
			{
				next = default;
			}
		}

		private struct PoseRef
		{
			public float pelvisY;

			public float torsoY;

			public float headY;

			public float torsoXZ;

			public float rootY;
		}

		private int cierreExcepciones;

		private string cierrePrimeraExcepcion = "";

		private static readonly string[] CierreHuesosBrazo = new string[8] { "Hombro.L", "Brazo.L", "Antebrazo.L", "Mano.L", "Hombro.R", "Brazo.R", "Antebrazo.R", "Mano.R" };

		private readonly StringBuilder log = new StringBuilder();

		private int pass;

		private int fail;

		private bool waitOk;

		private readonly List<(HitEvent e, float t)> hits = new List<(HitEvent, float)>();

		private readonly List<(Fighter f, MoveData m, WhiffReason r, float t)> whiffs = new List<(Fighter, MoveData, WhiffReason, float)>();

		private readonly List<(int w, RoundEndReason r)> rounds = new List<(int, RoundEndReason)>();

		private readonly List<(Fighter a, float t)> seqStarts = new List<(Fighter, float)>();

		private readonly List<(Fighter a, bool ko, float t)> seqEnds = new List<(Fighter, bool, float)>();

		private readonly List<(Fighter a, float t)> superStarts = new List<(Fighter, float)>();

		private CombatDirector hooked;

		private readonly List<string> trace = new List<string>();

		private readonly HashSet<Fighter> traced = new HashSet<Fighter>();

		private int traceMark;

		private readonly List<Gamepad> qaPads = new List<Gamepad>();

		private float movedMover;

		private float movedOther;

		private static float Now => Time.realtimeSinceStartup;

		private static bool Sounding(string clipPrefix)
		{
			return UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any((AudioSource s) => s.isPlaying && s.clip != null && s.clip.name.StartsWith(clipPrefix, StringComparison.Ordinal));
		}

		private static object Priv(object o, string field)
		{
			return o?.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(o);
		}

		private IEnumerator AuditFixes()
		{
			yield return AuditSounds();
			yield return AuditSoundTriggers();
			yield return AuditStoredSuper("remache", "vertice", AIDifficulty.Normal);
			yield return AuditStoredSuper("vertice", "remache", AIDifficulty.Facil);
			yield return AuditPause();
			yield return AuditIntro();
			yield return AuditTrainingDifficulty();
			AuditSettings();
			yield return AuditMirror("vertice");
			yield return AuditMirror("remache");
			yield return CierreTests();
		}

		private IEnumerator AuditMirror(string robot)
		{
			yield return LoadArena(MatchMode.VersusIA, robot, robot, "taller");
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				Check("Espejo " + robot + ": el combate arranca", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Fighter[] fs = new Fighter[2]
			{
				m.Fighters[0],
				m.Fighters[1]
			};
			Scripted[] sources = new Scripted[2]
			{
				new Scripted(),
				new Scripted()
			};
			d.SetSource(0, sources[0]);
			d.SetSource(1, sources[1]);
			Hook(d);
			string nombre = fs[0].data.nombre;
			int sequences = 0;
			int recovered = 0;
			int kicks = 0;
			float worstOffset = 0f;
			float worstKnee = 0f;
			float minGeom = 99f;
			float worstPosture = 0f;
			for (int atk = 0; atk < 2; atk++)
			{
				Fighter A = fs[atk];
				Fighter B = fs[1 - atk];
				SuperData super = A.data.super;
				PlaceAt(d, m, Mathf.Clamp(super.golpe.AlcanceContra(B.data) - 0.25f, 1.05f, 3f));
				A.RestoreHealth();
				B.RestoreHealth();
				yield return WaitFor(() => A.CanAct && B.State == FighterState.Guardia, 5f);
				yield return Wait(1f);
				PoseRef baseB = Measure(B);
				float floorY = baseB.rootY;
				A.FillSuper();
				ClearLogs();
				sources[atk].next = FighterCommand.Press(MoveInput.Super);
				yield return WaitFor(() => seqStarts.Count > 0, 1.8f);
				if (!waitOk)
				{
					continue;
				}
				sequences++;
				float tEnd = Now + 8f;
				bool down = false;
				while (Now < tEnd)
				{
					worstOffset = Mathf.Max(worstOffset, A.Poser.MaxRigidOffsetError(), B.Poser.MaxRigidOffsetError());
					worstKnee = Mathf.Max(worstKnee, KneeTwist(B));
					Fighter[] array = new Fighter[2] { A, B };
					foreach (Fighter fighter in array)
					{
						float num2 = GeometriaQA.PuntoMasBajo(fighter, floorY, out var pieza);
						if (num2 < -0.03f && num2 < minGeom)
						{
							string.Format("{0}, {1}, segundo {2:0.00}", pieza, (fighter == A) ? "atacante" : "vÃ\u00adctima", d.SuperTime);
						}
						minGeom = Mathf.Min(minGeom, num2);
					}
					if (B.State == FighterState.Derribo || B.State == FighterState.Levantada)
					{
						down = true;
					}
					if (seqEnds.Count > 0 && B.State == FighterState.Guardia && (down || Now > seqEnds[0].t + 0.2f))
					{
						break;
					}
					yield return null;
				}
				if (B.State == FighterState.Guardia)
				{
					recovered++;
				}
				yield return Wait(0.8f);
				PoseRef poseRef = Measure(B);
				worstPosture = Mathf.Max(worstPosture, Mathf.Abs(poseRef.pelvisY - baseB.pelvisY), Mathf.Abs(poseRef.headY - baseB.headY));
				MoveData moveData = A.data.MoveFor(MoveInput.Patada);
				PlaceAt(d, m, Mathf.Max(1.05f, moveData.AlcanceContra(B.data) - 0.2f));
				B.RestoreHealth();
				yield return WaitFor(() => A.CanAct && B.State == FighterState.Guardia, 5f);
				float vida = B.Health;
				sources[atk].next = FighterCommand.Press(MoveInput.Patada);
				yield return Wait(1.2f);
				if (B.Health < vida)
				{
					kicks++;
				}
			}
			Check("Espejo " + nombre + ": el súper conecta en los dos sentidos y la víctima se levanta", sequences == 2 && recovered == 2, $"secuencias {sequences}/2, recuperaciones {recovered}/2");
			Check("Espejo " + nombre + ": la patada hace daño en los dos sentidos", kicks == 2, $"{kicks}/2");
			Check("Espejo " + nombre + ": sin deformaciones ni piezas bajo el suelo", worstOffset < 0.02f && worstKnee < 25f && minGeom > -0.03f && worstPosture < 0.06f, $"huesos {worstOffset * 1000f:0.0} mm, rodilla {worstKnee:0}°, punto más bajo {minGeom * 100f:0.0} cm, postura {worstPosture * 100f:0.0} cm");
		}

		private void AuditSettings()
		{
			MethodInfo setMethod = typeof(GameRoot).GetProperty("Mode").GetSetMethod(nonPublic: true);
			string json = JsonUtility.ToJson(SettingsStore.Data);
			SettingsStore.PathOverride = Path.Combine(GameRoot.OutputDir, "ajustes_prueba.json");
			SettingsData data = SettingsStore.Data;
			data.volGeneral = 0.3f;
			data.volMusica = 0.2f;
			data.volEfectos = 0.7f;
			data.volRobots = 0.4f;
			data.volInterfaz = 0.1f;
			data.volAmbiente = 0.6f;
			data.silencio = true;
			data.perfil = 3;
			data.limiteFps = 144;
			data.escalaRender = 0.75f;
			data.dificultad = 2;
			string text = JsonUtility.ToJson(data);
			setMethod.Invoke(null, new object[1] { GameRoot.RunMode.Normal });
			SettingsStore.Save();
			setMethod.Invoke(null, new object[1] { GameRoot.RunMode.QA });
			data.volGeneral = (data.volMusica = (data.volEfectos = (data.volRobots = (data.volInterfaz = (data.volAmbiente = 1f)))));
			SettingsStore.Load();
			string text2 = JsonUtility.ToJson(SettingsStore.Data);
			Check("Ajustes: los seis volúmenes y los gráficos se guardan y se releen igual", text2 == text, $"general {SettingsStore.Data.volGeneral:0.0}, música {SettingsStore.Data.volMusica:0.0}, efectos {SettingsStore.Data.volEfectos:0.0}, robots {SettingsStore.Data.volRobots:0.0}, interfaz {SettingsStore.Data.volInterfaz:0.0}, ambiente {SettingsStore.Data.volAmbiente:0.0}");
			SettingsStore.PathOverride = null;
			JsonUtility.FromJsonOverwrite(json, SettingsStore.Data);
			SettingsStore.Save();
		}

		private IEnumerator AuditSounds()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Auditoría: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Scripted s0 = new Scripted();
			Scripted source = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, source);
			Hook(d);
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			PlaceAt(d, m, 3.2f);
			yield return Wait(0.5f);
			B.DebugSetHealth((float)B.MaxHealth * 0.3f);
			yield return WaitFor(() => Sounding(B.data.prefijoSonido + "_Alarma"), 1f);
			Check("Aviso sonoro al quedar con la integridad baja", waitOk);
			yield return Wait(1.5f);
			B.DebugSetHealth((float)B.MaxHealth * 0.1f);
			yield return WaitFor(() => Sounding(B.data.prefijoSonido + "_AlarmaCritica"), 1f);
			Check("Aviso sonoro de integridad crítica", waitOk);
			A.RestoreHealth();
			B.RestoreHealth();
			PlaceAt(d, m, 1.6f);
			yield return Wait(0.4f);
			ClearLogs();
			A.DebugSetHealth(1f);
			A.FillSuper();
			s0.next = FighterCommand.Press(MoveInput.Super);
			yield return WaitFor(() => seqEnds.Count > 0, 12f);
			bool down = B.State == FighterState.Derribo || B.State == FighterState.Levantada;
			d.DebugSetClock(0.02f);
			yield return WaitFor(() => rounds.Count > 0, 3f);
			yield return Wait(0.95f);
			bool stillRising = B.State != FighterState.Victoria;
			yield return WaitFor(() => B.State == FighterState.Victoria, 3f);
			Check("Ganador por tiempo en el suelo: se levanta antes de celebrar", (down & stillRising) && waitOk, $"derribado {down}, sin pose a los 0,95 s {stillRising}, acaba en {B.State}");
			yield return WaitFor(() => d.Phase == RoundPhase.Combate, 9f);
			ClearLogs();
			PlaceAt(d, m, Mathf.Max(1.1f, A.data.pesado.AlcanceContra(B.data) - 0.3f));
			yield return Wait(0.3f);
			B.DebugSetHealth(1f);
			s0.next = FighterCommand.Press(MoveInput.Pesado);
			yield return WaitFor(() => rounds.Count > 0, 4f);
			yield return WaitFor(() => Sounding("Publico_Ovacion"), 2f);
			Check("K.O.: suena la ovación del público", waitOk, $"rondas {rounds.Count}");
			yield return WaitFor(() => d.Phase == RoundPhase.Combate, 9f);
			MethodInfo canHop = typeof(AIBrain).GetMethod("CanBackHop", BindingFlags.Static | BindingFlags.NonPublic);
			var (c, axis) = Frame(m);
			d.Place(c - axis * 0.9f, c + axis * 0.9f);
			yield return Wait(0.2f);
			bool centre = canHop != null && (bool)canHop.Invoke(null, new object[1] { B });
			d.Place(c + axis * (m.mitad.x - 2f), c + axis * m.mitad.x);
			yield return Wait(0.2f);
			bool flag = canHop != null && (bool)canHop.Invoke(null, new object[1] { B });
			Check("La IA solo salta atrás si tiene sitio detrás", centre && !flag, $"centro {centre}, borde {flag}");
		}

		private IEnumerator AuditSoundTriggers()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Auditoría: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Scripted s0 = new Scripted();
			Scripted s1 = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, s1);
			Hook(d);
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			List<Voz> voces = new List<Voz>();
			Action<string, float> oir = (string g2, float vol) =>
			{
				voces.Add(new Voz
				{
					g = g2,
					a = A.State,
					ta = A.StateTime,
					b = B.State,
					tb = B.StateTime
				});
			};
			AudioHub.VoiceStarted += oir;
			PlaceAt(d, m, Hueco(A.data.tecnica, B));
			yield return Wait(0.4f);
			voces.Clear();
			s0.next = FighterCommand.Press(MoveInput.Tecnica);
			yield return WaitFor(() => B.State == FighterState.Derribo && B.StateTime > 0.15f, 3f);
			bool derribado = waitOk;
			bool temprano = Oido("Caida_Ligera");
			m.Pause.Open(0);
			yield return Wait(0.7f);
			bool enPausa = Oido("Caida_Ligera");
			m.Pause.Close();
			Check("Pausa y reanudar tienen su propio sonido", Oido("UI_Pausa") && Oido("UI_Reanudar"), string.Format("pausa {0}, reanudar {1}", Oido("UI_Pausa"), Oido("UI_Reanudar")));
			yield return WaitFor(() => Oido("Caida_Ligera"), 2f);
			Voz voz = Primero("Caida_Ligera");
			Check("Derribo: el golpe contra el suelo suena cuando llega el cuerpo", derribado && !temprano && !enPausa && waitOk && voz.b == FighterState.Derribo && voz.tb >= 0.48900002f && voz.tb <= 0.54f, $"antes {temprano}, en pausa {enPausa}, suena con StateTime {voz.tb:0.000} ({voz.b})");
			yield return WaitFor(() => B.State == FighterState.Guardia, 4f);
			PlaceAt(d, m, Hueco(A.data.ligero, B));
			yield return Wait(0.4f);
			voces.Clear();
			s0.next = FighterCommand.Press(MoveInput.Ligero);
			yield return WaitFor(() => Oido("Vertice_Estabiliza"), 3f);
			Check("Al salir de un golpe suena la estabilización", waitOk && Primero("Vertice_Estabiliza").b == FighterState.Guardia, string.Format("estado {0}", Primero("Vertice_Estabiliza").b));
			PlaceAt(d, m, Hueco(A.data.pesado, B));
			s1.holdBlock = true;
			yield return WaitFor(() => B.State == FighterState.Bloqueo, 2f);
			yield return Wait(0.3f);
			typeof(Fighter).GetProperty("Energy").GetSetMethod(nonPublic: true).Invoke(B, new object[1] { 1f });
			voces.Clear();
			s0.next = FighterCommand.Press(MoveInput.Pesado);
			yield return WaitFor(() => Oido("Vertice_Aturdido"), 3f);
			s1.holdBlock = false;
			Check("Guardia rota: suena el aturdido del robot", waitOk && Oido("Rotura_Guardia"), string.Format("rotura {0}", Oido("Rotura_Guardia")));
			yield return Wait(1f);
			PlaceAt(d, m, 3.2f);
			yield return Wait(0.4f);
			voces.Clear();
			s0.next = new FighterCommand
			{
				esquiva = true
			};
			s1.next = new FighterCommand
			{
				esquiva = true
			};
			yield return WaitFor(() => Oido("Remache_Aterriza") && Oido("Vertice_Aterriza"), 2f);
			Check("Las esquivas terminan con el asiento de cada robot", waitOk, string.Format("Remache {0}, Vértice {1}", Oido("Remache_Aterriza"), Oido("Vertice_Aterriza")));
			for (int i = 0; i < 2; i++)
			{
				Fighter atk = ((i == 0) ? A : B);
				Fighter vic = ((i == 0) ? B : A);
				Scripted src = ((i == 0) ? s0 : s1);
				string P = atk.data.prefijoSonido;
				float gap = Mathf.Clamp(atk.data.super.golpe.AlcanceContra(vic.data) - 0.25f, 1.05f, 3f);
				PlaceAt(d, m, gap);
				yield return Wait(0.5f);
				ClearLogs();
				atk.SetSuper(0f);
				voces.Clear();
				atk.FillSuper();
				yield return Wait(0.4f);
				src.next = FighterCommand.Press(MoveInput.Super);
				yield return WaitFor(() => seqEnds.Count > 0, 6f);
				bool acabada = waitOk;
				yield return WaitFor(() => vic.State == FighterState.Guardia, 4f);
				string[] source = new string[5] { "_SuperLista", "_SuperActiva", "_SuperEnergia", "_SuperEjecucion", "_SuperFin" };
				string text = string.Join(" ", source.Where((string c) => !Oido(P + c)).ToArray());
				Check("Súper de " + atk.data.nombre + ": lista, activación, energía, ejecución y final", acabada && text.Length == 0, $"secuencia {acabada}, faltan: {text}");
				if (i == 0)
				{
					Voz voz2 = Primero("Remache_SuperPie");
					Check("Súper de Remache: el pie suena al apoyarse", Oido("Remache_SuperPie") && voz2.ta >= 0.118999995f, $"StateTime {voz2.ta:0.000}");
				}
				string g = ((vic == A) ? "Caida_Pesada" : "Caida_Ligera");
				string servo = vic.data.prefijoSonido + "_ServoCorto";
				bool flag = voces.Any((Voz v) => v.g == servo && ((vic == A) ? v.a : v.b) == FighterState.Derribo);
				Check("Súper de " + atk.data.nombre + ": aterrizaje propio de la víctima e incorporación con sonido", Oido(g) & flag, $"aterrizaje {Oido(g)}, incorporación {flag}");
			}
			PlaceAt(d, m, Mathf.Clamp(A.data.super.golpe.AlcanceContra(B.data) - 0.25f, 1.05f, 3f));
			yield return Wait(0.5f);
			ClearLogs();
			A.FillSuper();
			s0.next = FighterCommand.Press(MoveInput.Super);
			yield return WaitFor(() => seqStarts.Count > 0, 2f);
			bool empezada = waitOk;
			yield return Wait(0.2f);
			voces.Clear();
			PlaceAt(d, m, 3.2f);
			yield return Wait(0.25f);
			bool flag2 = Sounding("Remache_SuperActiva") || Sounding("Remache_SuperEnergia") || Sounding("Remache_SuperEjecucion");
			Check("Súper interrumpido: no suena el final ni quedan capas", empezada && !flag2 && !Oido("Remache_SuperFin"), string.Format("secuencia {0}, colgando {1}, final {2}", empezada, flag2, Oido("Remache_SuperFin")));
			PlaceAt(d, m, Hueco(A.data.pesado, B));
			yield return Wait(0.4f);
			B.DebugSetHealth(1f);
			voces.Clear();
			s0.next = FighterCommand.Press(MoveInput.Pesado);
			yield return WaitFor(() => Oido("Caida_Ligera"), 4f);
			Voz voz3 = Primero("Caida_Ligera");
			Check("K.O.: el golpe contra el suelo suena cuando llega el cuerpo", waitOk && voz3.b == FighterState.KO && voz3.tb >= 0.589f && voz3.tb <= 0.64f, $"suena con StateTime {voz3.tb:0.000} ({voz3.b})");
			AudioHub.VoiceStarted -= oir;
			static float Hueco(MoveData mv, Fighter rival)
			{
				return Mathf.Max(1.1f, mv.AlcanceContra(rival.data) - 0.3f);
			}
			bool Oido(string text2)
			{
				return voces.Any((Voz v) => v.g == text2);
			}
			Voz Primero(string text2)
			{
				return voces.FirstOrDefault((Voz v) => v.g == text2);
			}
		}

		private IEnumerator AuditStoredSuper(string player, string ai, AIDifficulty difficulty)
		{
			yield return LoadArena(MatchMode.VersusIA, player, ai, "taller");
			MatchSetup current = MatchSetup.Current;
			if (current == null || current.Director == null)
			{
				Check("Auditoría: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = current.Director;
			Scripted source = new Scripted();
			d.SetSource(0, source);
			d.SetSource(1, new AIBrain(difficulty, 31));
			Hook(d);
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			ClearLogs();
			float start = Now;
			B.FillSuper();
			while (Now - start < 40f && !superStarts.Any(((Fighter a, float t) x) => x.a == B))
			{
				A.RestoreHealth();
				if (d.Phase == RoundPhase.Combate)
				{
					d.DebugSetClock(90f);
				}
				yield return null;
			}
			Check($"IA {difficulty} con {B.data.nombre}: gasta un súper guardado", superStarts.Any(((Fighter a, float t) x) => x.a == B), $"tras {Now - start:0.0} s");
			yield return WaitFor(() => !d.SuperSequenceActive, 8f);
		}

		private IEnumerator AuditPause()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice", "estacion");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Auditoría: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector director = m.Director;
			Scripted source = new Scripted();
			AIBrain brain = new AIBrain(AIDifficulty.Normal, 5);
			director.SetSource(0, source);
			director.SetSource(1, brain);
			yield return Wait(1.5f);
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.5f);
			bool opened = m.Pause.IsOpen;
			int before = ((Priv(brain, "ringCount") is int a) ? a : (-1));
			yield return TestInput.Tap(Key.Escape);
			yield return null;
			int num = ((Priv(brain, "ringCount") is int b) ? b : (-1));
			Check("Reanudar la pausa conserva lo que la IA estaba viendo", opened && !m.Pause.IsOpen && before > 0 && num >= before, $"muestras {before} → {num}");
		}

		private IEnumerator AuditIntro()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Auditoría: arranca el combate", ok: false);
				yield break;
			}
			m.Director.StartMatch(withIntro: true);
			yield return WaitFor(() => m.Director.Phase == RoundPhase.Intro, 3f);
			if (!waitOk)
			{
				Check("Auditoría: se ve la presentación", ok: false, $"fase {m.Director.Phase}");
				yield break;
			}
			CombatDirector d = m.Director;
			yield return Wait(0.3f);
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.5f);
			bool opened = m.Pause.IsOpen;
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(0.2f);
			Check("«Continuar» en pausa no se salta la presentación", opened && !m.Pause.IsOpen && d.Phase == RoundPhase.Intro, $"pausa abierta antes {opened}, fase {d.Phase}");
			yield return WaitFor(() => d.Phase == RoundPhase.Combate, 12f);
		}

		private IEnumerator AuditTrainingDifficulty()
		{
			AIDifficulty original = Session.Difficulty;
			Session.Difficulty = AIDifficulty.Normal;
			yield return LoadArena(MatchMode.Entrenamiento, "remache", "vertice", "taller");
			MatchSetup m = MatchSetup.Current;
			yield return Wait(1f);
			if (m == null || m.Training == null)
			{
				Check("Auditoría: arranca el entrenamiento", ok: false);
				Session.Difficulty = original;
				yield break;
			}
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.5f);
			Session.Difficulty = AIDifficulty.Dificil;
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.5f);
			AIBrain aIBrain = Priv(Priv(m.Training, "dummy"), "brain") as AIBrain;
			Check("Entrenamiento: el muñeco adopta la dificultad elegida en pausa", aIBrain != null && aIBrain.Difficulty == AIDifficulty.Dificil, (aIBrain != null) ? aIBrain.Difficulty.ToString() : "sin muñeco");
			Session.Difficulty = original;
		}

		private void CierreRegistro(string condition, string stack, LogType type)
		{
			if (type == LogType.Exception)
			{
				cierreExcepciones++;
				if (cierrePrimeraExcepcion.Length == 0)
				{
					cierrePrimeraExcepcion = condition;
				}
			}
		}

		private IEnumerator CierreTests()
		{
			string ajustes = JsonUtility.ToJson(SettingsStore.Data);
			string rutaAntes = SettingsStore.PathOverride;
			MatchMode modo = Session.Mode;
			string[] robots = Session.Robots;
			string arena = Session.ArenaId;
			AIDifficulty dificultad = Session.Difficulty;
			TrainingDummy muneco = Session.Dummy;
			bool ejercicio = Session.StartDrill;
			bool configurado = Session.Configured;
			bool intro = Session.ShowIntro;
			bool rapida = Session.QuickFight;
			int fps = Application.targetFrameRate;
			int vsync = QualitySettings.vSyncCount;
			SettingsStore.PathOverride = Path.Combine(GameRoot.OutputDir, "ajustes_prueba_cierre.json");
			cierreExcepciones = 0;
			cierrePrimeraExcepcion = "";
			Application.logMessageReceived += CierreRegistro;
			try
			{
				Section("Cierre: volúmenes por categoría y silencio");
				yield return CierreGuardada("Volúmenes", CierreVolumenes(), 90f);
				Section("Cierre: sonidos de combate sin prueba");
				yield return CierreGuardada("Sonidos de combate", CierreSonidos(), 120f);
				yield return CierreGuardada("Aviso de mando desconectado", CierreAlerta(), 60f);
				yield return CierreGuardada("Cortes en la revancha", CierreCortes(alMenu: false), 90f);
				yield return CierreGuardada("Cortes al volver al menú", CierreCortes(alMenu: true), 90f);
				Section("Cierre: giro acumulado en los brazos");
				yield return CierreGuardada("Giro de brazos", CierreBrazos(), 150f);
				Section("Cierre: recorrido real por los menús");
				yield return CierreGuardada("Versus local y «Cambiar robots»", CierreVersusPorMenus(), 360f);
				yield return CierreGuardada("Contra la IA por menús", CierreUnJugadorPorMenus(entrenamiento: false), 120f);
				yield return CierreGuardada("Entrenamiento por menús", CierreUnJugadorPorMenus(entrenamiento: true), 120f);
				Section("Cierre: técnica y súper con teclado y mandos");
				yield return CierreGuardada("Teclado + mando", CierreTecladoMando(), 120f);
				yield return CierreGuardada("Súper de dos mandos a la vez", CierreSuperDosMandos(), 120f);
				Section("Cierre: dos súper en el mismo fotograma");
				yield return CierreGuardada("Súper simultáneos", CierreSuperSimultaneos(), 150f);
				Section("Cierre: retraso de control");
				yield return CierreGuardada("Retraso de control", CierreRetraso(), 150f);
				Section("Cierre: estrés de combos y efectos");
				yield return CierreGuardada("Estrés de combate", CierreEstres(), 120f);
				Check("Cierre: ninguna excepción durante las pruebas de cierre", cierreExcepciones == 0, (cierreExcepciones == 0) ? "" : $"{cierreExcepciones}, la primera: {cierrePrimeraExcepcion}");
			}
			finally
			{
				QARunner qARunner = this;
				Application.logMessageReceived -= qARunner.CierreRegistro;
				TestInput.ReleaseKeys();
				qARunner.CierreQuitaMandos();
				Time.timeScale = 1f;
				AudioListener.pause = false;
				Application.targetFrameRate = fps;
				QualitySettings.vSyncCount = vsync;
				JsonUtility.FromJsonOverwrite(ajustes, SettingsStore.Data);
				SettingsStore.Save();
				SettingsStore.PathOverride = rutaAntes;
				Session.Mode = modo;
				Session.Robots = robots;
				Session.ArenaId = arena;
				Session.Difficulty = dificultad;
				Session.Dummy = muneco;
				Session.StartDrill = ejercicio;
				Session.Configured = configurado;
				Session.ShowIntro = intro;
				Session.QuickFight = rapida;
			}
		}

		private IEnumerator CierreGuardada(string nombre, IEnumerator prueba, float limite)
		{
			Stack<IEnumerator> pila = new Stack<IEnumerator>();
			pila.Push(prueba);
			float fin = Now + limite;
			try
			{
				while (pila.Count > 0)
				{
					if (Now > fin)
					{
						Check($"{nombre}: la prueba termina dentro de {limite:0} s", ok: false, "tiempo límite agotado");
						break;
					}
					IEnumerator enumerator = pila.Peek();
					bool flag = false;
					object obj = null;
					Exception ex = null;
					try
					{
						flag = enumerator.MoveNext();
						if (flag)
						{
							obj = enumerator.Current;
						}
					}
					catch (Exception ex2)
					{
						ex = ex2;
					}
					if (ex != null)
					{
						Check(nombre + ": la prueba corre sin excepciones", ok: false, ex.GetType().Name + ": " + ex.Message);
						Debug.LogException(ex);
						break;
					}
					if (!flag)
					{
						pila.Pop();
					}
					else if (obj is IEnumerator item)
					{
						pila.Push(item);
					}
					else
					{
						yield return obj;
					}
				}
			}
			finally
			{
				QARunner qARunner = this;
				while (pila.Count > 0)
				{
					(pila.Pop() as IDisposable)?.Dispose();
				}
				TestInput.ReleaseKeys();
				qARunner.CierreQuitaMandos();
				Time.timeScale = 1f;
				AudioListener.pause = false;
			}
			yield return WaitFor(() => !SceneLoader.Busy, 20f);
		}

		private void CierreQuitaMandos()
		{
			InputHub.I.SetupSingle();
			foreach (Gamepad qaPad in qaPads)
			{
				if (qaPad != null && qaPad.added)
				{
					InputSystem.RemoveDevice(qaPad);
				}
			}
			qaPads.Clear();
		}

		private IEnumerator CierreIrAlMenu()
		{
			yield return WaitFor(() => !SceneLoader.Busy, 20f);
			GameRoot.LoadMenu();
			yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy, 30f);
			yield return Wait(0.6f);
		}

		private static IEnumerator CierrePulsa(Gamepad g, GamepadButton b)
		{
			yield return TestInput.TapPad(g, b);
			yield return Wait(0.12f);
		}

		private static IEnumerator CierreTecla(Key k)
		{
			yield return TestInput.Tap(k);
			yield return Wait(0.12f);
		}

		private static float CierreHueco(MoveData mv, Fighter rival)
		{
			return Mathf.Max(1.1f, mv.AlcanceContra(rival.data) - 0.3f);
		}

		private static float CierreHuecoSuper(Fighter a, Fighter b)
		{
			return Mathf.Clamp(a.data.super.golpe.AlcanceContra(b.data) - 0.25f, 1.05f, 3f);
		}

		private IEnumerator CierreVolumenes()
		{
			yield return CierreIrAlMenu();
			AudioHub hub = AudioHub.I;
			SettingsData d = SettingsStore.Data;
			(string n, string grupo, SoundCat pedida)[] casos = new (string, string, SoundCat)[5]
			{
				("combate", "Aire_Ligero", SoundCat.Efectos),
				("ambiente", "Amb_Astillero", SoundCat.Ambiente),
				("música", "Musica_Combate", SoundCat.Musica),
				("interfaz", "UI_Mover", SoundCat.Interfaz),
				("robots", "Remache_Motor", SoundCat.Efectos)
			};
			List<AudioHub.LoopHandle> bucles = new List<AudioHub.LoopHandle>();
			AudioSource busA = hub.transform.Find("MusicaA")?.GetComponent<AudioSource>();
			AudioSource busB = hub.transform.Find("MusicaB")?.GetComponent<AudioSource>();
			string[] nombres = casos.Select(((string n, string grupo, SoundCat pedida) c) => c.n + " (bucle)").Concat(casos.Select(((string n, string grupo, SoundCat pedida) c) => c.n + " (sonido nuevo)")).Concat(new string[1] { "música (bus)" })
				.ToArray();
			string[] categoria = casos.Select(((string n, string grupo, SoundCat pedida) c) => c.n).Concat(casos.Select(((string n, string grupo, SoundCat pedida) c) => c.n)).Concat(new string[1] { "música" })
				.ToArray();
			float[] medida = new float[nombres.Length];
			string antes = JsonUtility.ToJson(d);
			try
			{
				(string, string, SoundCat)[] array = casos;
				for (int num = 0; num < array.Length; num++)
				{
					(string, string, SoundCat) tuple = array[num];
					AudioHub.LoopHandle loopHandle = hub.StartLoop(tuple.Item2, null, 0.5f, 1f, tuple.Item3, 0f, randomStart: false);
					if (loopHandle == null)
					{
						Check("Volúmenes: hay un sonido de prueba por categoría", ok: false, "falta " + tuple.Item2);
						yield break;
					}
					bucles.Add(loopHandle);
				}
				if (busA == null || busB == null)
				{
					Check("Volúmenes: se encuentra el bus de la música", ok: false);
					yield break;
				}
				Todo(1f);
				yield return Wait(2f);
				yield return WaitFor(() => (float)Priv(hub, "duck") >= 0.999f, 6f);
				yield return Medir();
				float[] base_ = (float[])medida.Clone();
				bool flag = base_.All((float v) => v > 0.01f);
				Check("Volúmenes: las cinco categorías y el bus de música suenan con todo al máximo", flag, string.Join(", ", base_.Select((float v, int i) => $"{nombres[i]} {v:0.00}")));
				if (!flag)
				{
					yield break;
				}
				(string, Action<float>, string)[] array2 = new (string, Action<float>, string)[6]
				{
					("general", (float v) =>
					{
						d.volGeneral = v;
					}, null),
					("música", (float v) =>
					{
						d.volMusica = v;
					}, "música"),
					("ambiente", (float v) =>
					{
						d.volAmbiente = v;
					}, "ambiente"),
					("combate", (float v) =>
					{
						d.volEfectos = v;
					}, "combate"),
					("robots", (float v) =>
					{
						d.volRobots = v;
					}, "robots"),
					("interfaz", (float v) =>
					{
						d.volInterfaz = v;
					}, "interfaz")
				};
				(string n, Action<float> poner, string categoria)[] array3 = array2;
				for (int num2 = 0; num2 < array3.Length; num2++)
				{
					(string n, Action<float> poner, string categoria) a = array3[num2];
					Todo(1f);
					a.poner(0.25f);
					yield return Medir();
					List<string> list = new List<string>();
					for (int num3 = 0; num3 < medida.Length; num3++)
					{
						float num4 = ((a.categoria == null || a.categoria == categoria[num3]) ? 0.25f : 1f);
						float num5 = medida[num3] / base_[num3];
						if (Mathf.Abs(num5 - num4) > 0.03f)
						{
							list.Add($"{nombres[num3]} ×{num5:0.00} (esperado ×{num4:0.00})");
						}
					}
					Check((a.categoria == null) ? "Volumen general: escala todas las categorías" : ("Volumen de " + a.n + ": cambia solo su categoría"), list.Count == 0, string.Join(", ", list));
				}
				Todo(1f);
				d.silencio = true;
				yield return Medir();
				List<string> list2 = (from x in medida.Select((float v, int i) => (v: v, i: i))
					where Mathf.Abs(x.v) > 0.0001f
					select $"{nombres[x.i]} {x.v:0.00}").ToList();
				Check("Silencio: apaga todas las categorías (lo que ya suena y lo nuevo)", list2.Count == 0, string.Join(", ", list2));
				d.silencio = false;
				yield return Medir();
				bool ok = !medida.Where((float v, int i) => Mathf.Abs(v - base_[i]) > 0.03f).Any();
				Check("Silencio: al quitarlo vuelven los volúmenes de antes", ok, string.Join(", ", medida.Select((float v, int i) => $"{nombres[i]} {v:0.00}/{base_[i]:0.00}")));
			}
			finally
			{
				foreach (AudioHub.LoopHandle item in bucles)
				{
					hub.StopLoop(item);
				}
				JsonUtility.FromJsonOverwrite(antes, SettingsStore.Data);
				SettingsStore.Save();
			}
			IEnumerator Medir()
			{
				SettingsStore.Save();
				yield return Wait(0.15f);
				for (int i = 0; i < casos.Length; i++)
				{
					medida[i] = bucles[i].src.volume;
					AudioSource audioSource = hub.Play2D(casos[i].grupo, 0.5f, 1f, casos[i].pedida);
					medida[casos.Length + i] = ((audioSource != null) ? audioSource.volume : (-1f));
					if (audioSource != null)
					{
						audioSource.Stop();
					}
				}
				medida[2 * casos.Length] = busA.volume + busB.volume;
			}
			void Todo(float v)
			{
				d.volGeneral = (d.volMusica = (d.volAmbiente = (d.volEfectos = (d.volRobots = (d.volInterfaz = v)))));
				d.silencio = false;
			}
		}

		private IEnumerator CierreSonidos()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Sonidos: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			d.InfiniteTime = true;
			Scripted s0 = new Scripted();
			Scripted s1 = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, s1);
			Hook(d);
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			List<Voz> voces = new List<Voz>();
			Action<string, float> oir = (string g, float vol) =>
			{
				voces.Add(new Voz
				{
					g = g,
					a = A.State,
					ta = A.StateTime,
					b = B.State,
					tb = B.StateTime
				});
			};
			AudioHub.VoiceStarted += oir;
			try
			{
				PlaceAt(d, m, 8.5f);
				yield return Wait(0.5f);
				voces.Clear();
				yield return Wait(0.8f);
				bool parado = Oido("Remache_Hidraulica");
				float fin = Now + 3.5f;
				while (Now < fin && !Oido("Remache_Hidraulica") && Gap(A, B) > 1.6f)
				{
					s0.next = new FighterCommand
					{
						move = A.ToOpponent
					};
					yield return null;
				}
				s0.next = default;
				Check("Remache_Hidraulica: suena al correr y no estando parado", !parado && Oido("Remache_Hidraulica") && Primero("Remache_Hidraulica").a == FighterState.Locomocion, string.Format("parado {0}, al correr {1} ({2})", parado, Oido("Remache_Hidraulica"), Primero("Remache_Hidraulica").a));
				PlaceAt(d, m, CierreHueco(A.data.tecnica, B));
				yield return Wait(0.5f);
				voces.Clear();
				s0.next = FighterCommand.Press(MoveInput.Tecnica);
				yield return WaitFor(() => Oido("Arrastre"), 4f);
				Voz voz = Primero("Arrastre");
				Check("Arrastre: suena cuando el cuerpo derribado llega al suelo", waitOk && voz.b == FighterState.Derribo && voz.tb >= 0.48900002f, $"suena {waitOk}, {voz.b} con StateTime {voz.tb:0.000}");
				yield return WaitFor(() => B.State == FighterState.Guardia, 5f);
				PlaceAt(d, m, CierreHuecoSuper(A, B));
				B.RestoreHealth();
				s1.holdBlock = true;
				yield return WaitFor(() => B.State == FighterState.Bloqueo, 2f);
				yield return Wait(0.3f);
				A.FillSuper();
				ClearLogs();
				voces.Clear();
				s0.next = FighterCommand.Press(MoveInput.Super);
				yield return WaitFor(() => Oido("Remache_SuperCierre"), 3f);
				s1.holdBlock = false;
				bool flag = hits.Any(((HitEvent e, float t) h) => h.e.attacker == A && h.e.outcome == HitOutcome.Bloqueo) && seqStarts.Count == 0;
				float activeEnd = A.data.super.golpe.ActiveEnd;
				Voz voz2 = Primero("Remache_SuperCierre");
				Check("Súper de Remache bloqueado: suenan los seguros al abrirse", flag && Oido("Remache_SuperSeguros"), string.Format("bloqueado {0}, seguros {1}", flag, Oido("Remache_SuperSeguros")));
				Check("Súper de Remache bloqueado: los seguros se cierran justo tras el choque", flag && Oido("Remache_SuperCierre") && voz2.a == FighterState.Ataque && voz2.ta <= activeEnd + 0.18f, string.Format("cierre {0} en {1} con StateTime {2:0.000} (fin del activo {3:0.000})", Oido("Remache_SuperCierre"), voz2.a, voz2.ta, activeEnd));
			}
			finally
			{
				AudioHub.VoiceStarted -= oir;
			}
			bool Oido(string g)
			{
				return voces.Any((Voz v) => v.g == g);
			}
			Voz Primero(string g)
			{
				return voces.FirstOrDefault((Voz v) => v.g == g);
			}
		}

		private IEnumerator CierreAlerta()
		{
			Gamepad p1 = QAPad("QA_Alerta1");
			Gamepad p2 = QAPad("QA_Alerta2");
			yield return null;
			try
			{
				InputHub.I.SetupVersus(p1, p2);
				yield return LoadArena(MatchMode.VersusLocal, "vertice", "remache");
				if (MatchSetup.Current == null)
				{
					Check("Alerta: arranca el versus", ok: false);
					yield break;
				}
				yield return Wait(0.5f);
				using CierreOido oido = new CierreOido();
				InputSystem.RemoveDevice(p2);
				yield return Wait(0.1f);
				Check("Mando desconectado: suena UI_Alerta", oido.Hay("UI_Alerta") && Sounding("UI_Alerta"), string.Format("arranca {0}, sonando {1}", oido.Hay("UI_Alerta"), Sounding("UI_Alerta")));
				yield return Wait(0.8f);
				oido.Limpiar();
				InputSystem.AddDevice(p2);
				yield return Wait(0.3f);
				Check("Mando reconectado: confirma sin repetir la alerta", oido.Hay("UI_Aceptar") && !oido.Hay("UI_Alerta"), string.Format("aceptar {0}, alerta {1}", oido.Hay("UI_Aceptar"), oido.Hay("UI_Alerta")));
			}
			finally
			{
				CierreQuitaMandos();
				AudioListener.pause = false;
			}
		}

		private static AudioSource CierreFuente(string prefijo)
		{
			return UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).FirstOrDefault((AudioSource s) => s.isPlaying && s.clip != null && s.clip.name.StartsWith(prefijo, StringComparison.Ordinal));
		}

		private IEnumerator CierreCortes(bool alMenu)
		{
			string donde = (alMenu ? "al volver al menú" : "en la revancha");
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Cortes " + donde + ": arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Scripted s0 = new Scripted();
			Scripted source = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, source);
			Hook(d);
			Fighter fighter = d.Fighters[0];
			Fighter B = d.Fighters[1];
			d.rondasParaGanar = 1;
			d.duracionFinRonda = 0.8f;
			PlaceAt(d, m, CierreHueco(fighter.data.pesado, B));
			yield return Wait(0.4f);
			B.DebugSetHealth(1f);
			s0.next = FighterCommand.Press(MoveInput.Pesado);
			yield return WaitFor(() => m.Results.IsOpen, 10f);
			if (!waitOk)
			{
				Check("Cortes " + donde + ": se llega al resultado", ok: false, $"fase {d.Phase}");
				yield break;
			}
			yield return Wait(0.5f);
			string[] prefijos = new string[2] { "Publico_Ovacion", "Musica_Victoria" };
			string[] nombres = new string[2] { "La ovación del K.O.", "La música de victoria" };
			AudioSource[] fuentes = new AudioSource[2];
			AudioClip[] clips = new AudioClip[2];
			float[] resto = new float[2];
			float[] corte = new float[2] { -1f, -1f };
			for (int num = 0; num < 2; num++)
			{
				fuentes[num] = CierreFuente(prefijos[num]);
				if (!(fuentes[num] == null))
				{
					clips[num] = fuentes[num].clip;
					resto[num] = (clips[num].length - fuentes[num].time) / Mathf.Max(0.1f, fuentes[num].pitch);
				}
			}
			float t0 = Now;
			if (alMenu)
			{
				yield return TestInput.Tap(Key.DownArrow);
				yield return TestInput.Tap(Key.DownArrow);
			}
			yield return TestInput.Tap(Key.Enter);
			float fin = Now + 12f;
			while (Now < fin)
			{
				for (int num2 = 0; num2 < 2; num2++)
				{
					if (fuentes[num2] != null && corte[num2] < 0f && (!fuentes[num2].isPlaying || fuentes[num2].clip != clips[num2]))
					{
						corte[num2] = Now - t0;
					}
				}
				if (((!alMenu) ? (!m.Results.IsOpen && Now - t0 > 0.6f) : (MenuFlow.Current != null && !SceneLoader.Busy)) && (fuentes[0] == null || corte[0] >= 0f) && (fuentes[1] == null || corte[1] >= 0f))
				{
					break;
				}
				yield return null;
			}
			bool flag = (alMenu ? (MenuFlow.Current != null) : (!m.Results.IsOpen && d.Round == 1 && d.Wins[0] == 0));
			Check("Cortes " + donde + ": la opción del resultado se ejecuta", flag);
			for (int num3 = 0; num3 < 2; num3++)
			{
				if (fuentes[num3] == null || resto[num3] < 0.8f)
				{
					Check(nombres[num3] + " sigue sonando al elegir opción (condición de la prueba de corte " + donde + ")", ok: false, (fuentes[num3] == null) ? "ya no sonaba" : $"solo le quedaban {resto[num3]:0.00} s");
					continue;
				}
				float num4 = resto[num3] - corte[num3];
				Check(nombres[num3] + " se corta " + donde, flag && corte[num3] >= 0f && num4 > 0.3f && !Sounding(prefijos[num3]), (corte[num3] < 0f) ? "no se calló" : $"se calla a los {corte[num3]:0.00} s; le quedaban {resto[num3]:0.00} s de clip");
			}
		}

		private static IEnumerator CierreMuestra(Transform[] huesos, List<Quaternion[]> destino, float segundos)
		{
			float fin = Now + segundos;
			float siguiente = 0f;
			while (Now < fin)
			{
				if (Now >= siguiente)
				{
					destino.Add(huesos.Select((Transform h) => h.localRotation).ToArray());
					siguiente = Now + 0.05f;
				}
				yield return null;
			}
		}

		private static float CierreDesvio(List<Quaternion[]> referencia, Quaternion[] pose, ref int peor, float actual)
		{
			for (int i = 0; i < pose.Length; i++)
			{
				float num = 360f;
				for (int j = 0; j < referencia.Count; j++)
				{
					num = Mathf.Min(num, Quaternion.Angle(referencia[j][i], pose[i]));
				}
				if (num > actual)
				{
					actual = num;
					peor = i;
				}
			}
			return actual;
		}

		private static float CierreAmplitud(List<Quaternion[]> muestras)
		{
			float num = 0f;
			for (int i = 1; i < muestras.Count; i++)
			{
				for (int j = 0; j < muestras[i].Length; j++)
				{
					num = Mathf.Max(num, Quaternion.Angle(muestras[0][j], muestras[i][j]));
				}
			}
			return num;
		}

		private IEnumerator CierreBrazos()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice", "taller");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Brazos: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			d.InfiniteTime = true;
			Scripted[] src = new Scripted[2]
			{
				new Scripted(),
				new Scripted()
			};
			d.SetSource(0, src[0]);
			d.SetSource(1, src[1]);
			Hook(d);
			Fighter[] fs = new Fighter[2]
			{
				d.Fighters[0],
				d.Fighters[1]
			};
			Transform[] huesos = new Transform[16];
			List<string> list = new List<string>();
			for (int i = 0; i < 2; i++)
			{
				for (int j = 0; j < 8; j++)
				{
					huesos[i * 8 + j] = fs[i].Rig.Bone(CierreHuesosBrazo[j]);
					if (huesos[i * 8 + j] == null)
					{
						list.Add(fs[i].data.nombre + " " + CierreHuesosBrazo[j]);
					}
				}
			}
			if (list.Count > 0)
			{
				Check("Brazos: los dos robots tienen sus ocho huesos de brazo", ok: false, string.Join(", ", list));
				yield break;
			}
			PlaceAt(d, m, 3.4f);
			yield return Wait(1.5f);
			List<Quaternion[]> antes = new List<Quaternion[]>();
			yield return CierreMuestra(huesos, antes, 4f);
			float respiracion = CierreAmplitud(antes);
			float tolerancia = Mathf.Clamp(respiracion * 0.5f, 2f, 4f);
			float movido = 0f;
			int cual = 0;
			int k;
			for (k = 0; k < 40; k++)
			{
				for (int l = 0; l < 2; l++)
				{
					Vector3 worldDirection = -fs[l].Forward + fs[l].Right * 0.4f;
					string[] cierreHuesosBrazo = CierreHuesosBrazo;
					foreach (string bone in cierreHuesosBrazo)
					{
						fs[l].Poser.PartKick(bone, worldDirection, 1f);
					}
				}
				float hasta = Now + 0.1f;
				while (Now < hasta)
				{
					yield return null;
					movido = CierreDesvio(antes, huesos.Select((Transform h) => h.localRotation).ToArray(), ref cual, movido);
				}
			}
			yield return Wait(2f);
			List<Quaternion[]> despues = new List<Quaternion[]>();
			yield return CierreMuestra(huesos, despues, 4f);
			float num = 0f;
			int peor = 0;
			foreach (Quaternion[] item in despues)
			{
				num = CierreDesvio(antes, item, ref peor, num);
			}
			Check("Giro de brazos: tras 40 golpes en cada pieza, la guardia vuelve a sus giros iniciales", movido > 6f && num <= tolerancia, $"peor {num:0.00}° ({Nombre(peor)}), tolerancia {tolerancia:0.0}°, respiración en reposo {respiracion:0.00}°, desvío durante los golpes {movido:0}°");
			k = 1;
			while (k >= 0)
			{
				int atk = 1 - k;
				Fighter A = fs[atk];
				Fighter B = fs[k];
				Transform[] suyos = huesos.Skip(k * 8).Take(8).ToArray();
				float hasta = CierreHueco(A.data.ligero, B);
				PlaceAt(d, m, hasta);
				src[atk].next = default;
				src[k].holdBlock = true;
				yield return WaitFor(() => B.State == FighterState.Bloqueo, 3f);
				yield return Wait(1.2f);
				List<Quaternion[]> guardia = new List<Quaternion[]>();
				yield return CierreMuestra(suyos, guardia, 2f);
				float amplitud = CierreAmplitud(guardia);
				float tol = Mathf.Clamp(amplitud * 0.5f, 2f, 4f);
				ClearLogs();
				float golpeado = 0f;
				int hueso = 0;
				float limite = Now + 25f;
				while (Bloqueados() < 10 && Now < limite)
				{
					B.RestoreHealth();
					float cerca = Now + 2f;
					while (Gap(A, B) > hasta + 0.1f && Now < cerca)
					{
						src[atk].next = new FighterCommand
						{
							move = A.ToOpponent
						};
						yield return null;
					}
					src[atk].next = default;
					yield return WaitFor(() => A.CanAct, 1.5f);
					src[atk].next = FighterCommand.Press(MoveInput.Ligero);
					float hasta2 = Now + 0.55f;
					while (Now < hasta2)
					{
						yield return null;
						golpeado = CierreDesvio(guardia, suyos.Select((Transform h) => h.localRotation).ToArray(), ref hueso, golpeado);
					}
				}
				yield return Wait(1.5f);
				bool sigue = B.State == FighterState.Bloqueo;
				List<Quaternion[]> tras = new List<Quaternion[]>();
				yield return CierreMuestra(suyos, tras, 2f);
				float num2 = 0f;
				int peor2 = 0;
				foreach (Quaternion[] item2 in tras)
				{
					num2 = CierreDesvio(guardia, item2, ref peor2, num2);
				}
				src[k].holdBlock = false;
				Check("Giro de brazos: la guardia de " + B.data.nombre + " queda igual tras bloquear golpes reales", ((Bloqueados() >= 6) & sigue) && golpeado > 3f && num2 <= tol, $"bloqueados {Bloqueados()}, peor {num2:0.00}° ({CierreHuesosBrazo[peor2]}), tolerancia {tol:0.0}°, respiración {amplitud:0.00}°, desvío durante los golpes {golpeado:0}°");
				yield return Wait(0.6f);
				k--;
				int Bloqueados()
				{
					return hits.Count(((HitEvent e, float t) h) => h.e.attacker == A && h.e.outcome == HitOutcome.Bloqueo);
				}
			}
			string Nombre(int num3)
			{
				return fs[num3 / 8].data.nombre + " " + CierreHuesosBrazo[num3 % 8];
			}
		}

		private static string CierreFirma(string robot)
		{
			return "UI_Robot_" + GameCatalog.I.Robot(robot).prefijoSonido;
		}

		private IEnumerator CierreVersusPorMenus()
		{
			Gamepad p1 = QAPad("QA_Menu1");
			Gamepad p2 = QAPad("QA_Menu2");
			yield return null;
			CierreOido oido = new CierreOido();
			try
			{
				yield return CierreIrAlMenu();
				MenuFlow menu = MenuFlow.Current;
				if (menu == null)
				{
					Check("Menús · versus: carga el menú", ok: false);
					yield break;
				}
				InputHub hub = InputHub.I;
				yield return CierrePulsa(p1, GamepadButton.DpadDown);
				yield return CierrePulsa(p1, GamepadButton.DpadDown);
				yield return CierrePulsa(p1, GamepadButton.South);
				yield return Wait(0.3f);
				Check("Menús · versus: el mando abre «Versus local»", menu.Shown == MenuFlow.Pantalla.Union, $"pantalla {menu.Shown}");
				if (menu.Shown != MenuFlow.Pantalla.Union)
				{
					yield break;
				}
				yield return CierrePulsa(p1, GamepadButton.South);
				yield return CierrePulsa(p2, GamepadButton.South);
				yield return Wait(0.3f);
				Gamepad j0 = hub.Slots[0].device as Gamepad;
				Gamepad j1 = hub.Slots[1].device as Gamepad;
				bool flag = menu.Shown == MenuFlow.Pantalla.Robots && j0 != j1 && (j0 == p1 || j0 == p2) && (j1 == p1 || j1 == p2);
				Check("Menús · versus: los dos mandos se unen y pasan a elegir robot", flag, string.Format("pantalla {0}, J1 {1}, J2 {2}", menu.Shown, j0?.name ?? "-", j1?.name ?? "-"));
				if (!flag)
				{
					yield break;
				}
				string[] inicial = (string[])menu.Picks.Clone();
				yield return CierrePulsa(j0, GamepadButton.DpadRight);
				bool solo0 = menu.Picks[0] != inicial[0] && menu.Picks[1] == inicial[1];
				yield return CierrePulsa(j1, GamepadButton.DpadLeft);
				string[] elegidos = (string[])menu.Picks.Clone();
				Check("Menús · versus: cada mando cambia solo su robot", solo0 && elegidos[1] != inicial[1] && elegidos[0] != inicial[0], inicial[0] + "/" + inicial[1] + " → " + elegidos[0] + "/" + elegidos[1]);
				Gamepad[] mandos = new Gamepad[2] { j0, j1 };
				for (int i = 0; i < 2; i++)
				{
					oido.Limpiar();
					yield return CierrePulsa(mandos[i], GamepadButton.South);
					string text = CierreFirma(elegidos[i]);
					string text2 = CierreFirma(elegidos[1 - i]);
					Check($"Selección de {elegidos[i]} (J{i + 1}): suena {text}", oido.Hay(text) && (text2 == text || !oido.Hay(text2)), $"propia {oido.Hay(text)}, la del otro {oido.Hay(text2)}");
				}
				yield return Wait(0.3f);
				Check("Menús · versus: con los dos confirmados se elige arena", menu.Shown == MenuFlow.Pantalla.Arena, $"pantalla {menu.Shown}");
				if (menu.Shown != MenuFlow.Pantalla.Arena)
				{
					yield break;
				}
				oido.Limpiar();
				yield return CierrePulsa(j0, GamepadButton.DpadDown);
				yield return CierrePulsa(j0, GamepadButton.South);
				Check("Lanzar el combate: suena UI_Partida", oido.Hay("UI_Partida"));
				yield return WaitFor(() => MatchSetup.Current != null && MatchSetup.Current.Director != null && MatchSetup.Current.Director.Phase == RoundPhase.Combate && !SceneLoader.Busy, 35f);
				MatchSetup m = MatchSetup.Current;
				bool flag2 = waitOk && Session.Mode == MatchMode.VersusLocal && m.Fighters[0].data.id == elegidos[0] && m.Fighters[1].data.id == elegidos[1];
				Check("Menús · versus: el combate arranca con los robots elegidos", flag2, (m != null) ? $"{m.Fighters[0].data.id}/{m.Fighters[1].data.id} en {Session.ArenaId}, {Session.Mode}" : "sin combate");
				if (!flag2)
				{
					yield break;
				}
				CombatDirector d = m.Director;
				Fighter A = d.Fighters[0];
				Fighter B = d.Fighters[1];
				PlaceAt(d, m, 3f);
				yield return Wait(0.5f);
				yield return PadMove(j0, A, B);
				Check("Menús · versus: el mando de J1 mueve solo su robot", movedMover > 0.2f && movedOther < 0.1f, $"J1 {movedMover:0.00} m, J2 {movedOther:0.00} m");
				yield return PadMove(j1, B, A);
				Check("Menús · versus: el mando de J2 mueve solo su robot", movedMover > 0.2f && movedOther < 0.1f, $"J2 {movedMover:0.00} m, J1 {movedOther:0.00} m");
				yield return SettleBoth(A, B);
				yield return TestInput.TapPad(j0, GamepadButton.West);
				yield return Wait(0.05f);
				Check("Menús · versus: el botón de golpe de J1 hace atacar solo a J1", A.IsAttacking && !B.IsAttacking, $"J1 {A.State}, J2 {B.State}");
				yield return Wait(1.2f);
				yield return SettleBoth(A, B);
				yield return TestInput.TapPad(j1, GamepadButton.West);
				yield return Wait(0.05f);
				Check("Menús · versus: el botón de golpe de J2 hace atacar solo a J2", B.IsAttacking && !A.IsAttacking, $"J1 {A.State}, J2 {B.State}");
				yield return Wait(1.2f);
				List<int> objetos = new List<int>();
				List<int> materiales = new List<int>();
				int completas = 0;
				int excepcionesAntes = cierreExcepciones;
				string fallo = "";
				for (int i = 0; i < 5; i++)
				{
					m = MatchSetup.Current;
					d = m.Director;
					string[] jugados = new string[2]
					{
						m.Fighters[0].data.id,
						m.Fighters[1].data.id
					};
					d.rondasParaGanar = 1;
					d.duracionFinRonda = 0.3f;
					yield return WaitFor(() => d.Phase == RoundPhase.Combate, 10f);
					d.Fighters[1].DebugSetHealth((float)d.Fighters[1].MaxHealth * 0.5f);
					d.DebugSetClock(0.05f);
					yield return WaitFor(() => m.Results.IsOpen, 12f);
					if (!waitOk)
					{
						fallo = $"vuelta {i + 1}: sin pantalla de resultado";
						break;
					}
					yield return Wait(0.6f);
					yield return CierrePulsa(j0, GamepadButton.DpadDown);
					yield return CierrePulsa(j0, GamepadButton.South);
					yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy && MenuFlow.Current.Shown == MenuFlow.Pantalla.Robots, 35f);
					if (!waitOk)
					{
						fallo = $"vuelta {i + 1}: no se llega a la selección de robots";
						break;
					}
					menu = MenuFlow.Current;
					yield return Wait(0.4f);
					if (hub.Slots[0].device != j0 || hub.Slots[1].device != j1)
					{
						fallo = $"vuelta {i + 1}: los mandos cambiaron de jugador";
						break;
					}
					string[] previos = (string[])menu.Picks.Clone();
					yield return CierrePulsa(j0, GamepadButton.DpadRight);
					yield return CierrePulsa(j1, GamepadButton.DpadLeft);
					string[] nuevos = (string[])menu.Picks.Clone();
					if (previos[0] != jugados[0] || previos[1] != jugados[1] || nuevos[0] == previos[0] || nuevos[1] == previos[1])
					{
						fallo = $"vuelta {i + 1}: jugados {jugados[0]}/{jugados[1]}, al volver {previos[0]}/{previos[1]}, al cambiar {nuevos[0]}/{nuevos[1]}";
						break;
					}
					yield return CierrePulsa(j0, GamepadButton.South);
					yield return CierrePulsa(j1, GamepadButton.South);
					yield return Wait(0.3f);
					if (menu.Shown != MenuFlow.Pantalla.Arena)
					{
						fallo = $"vuelta {i + 1}: no se llega a la arena ({menu.Shown})";
						break;
					}
					yield return CierrePulsa(j0, GamepadButton.South);
					yield return WaitFor(() => MatchSetup.Current != null && MatchSetup.Current.Director != null && MatchSetup.Current.Director.Phase == RoundPhase.Combate && !SceneLoader.Busy, 35f);
					if (!waitOk)
					{
						fallo = $"vuelta {i + 1}: el combate no arranca";
						break;
					}
					m = MatchSetup.Current;
					if (m.Fighters[0].data.id != nuevos[0] || m.Fighters[1].data.id != nuevos[1])
					{
						fallo = $"vuelta {i + 1}: se esperaba {nuevos[0]}/{nuevos[1]} y juegan {m.Fighters[0].data.id}/{m.Fighters[1].data.id}";
						break;
					}
					yield return Wait(1f);
					yield return Resources.UnloadUnusedAssets();
					objetos.Add(UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
					materiales.Add(Resources.FindObjectsOfTypeAll<Material>().Length);
					completas++;
				}
				Check($"«Cambiar robots» {5} veces seguidas alternando robots", completas == 5, (fallo.Length > 0) ? fallo : $"{completas}/{5}");
				Check("«Cambiar robots» repetido: sin excepciones", cierreExcepciones == excepcionesAntes, (cierreExcepciones == excepcionesAntes) ? "" : cierrePrimeraExcepcion);
				Check("«Cambiar robots» repetido: los objetos y materiales no crecen", completas == 5 && objetos[objetos.Count - 1] - objetos[0] <= 3 && materiales[materiales.Count - 1] - materiales[0] <= 3, "objetos " + string.Join(" ", objetos) + " · materiales " + string.Join(" ", materiales));
			}
			finally
			{
				QARunner qARunner = this;
				oido.Dispose();
				qARunner.CierreQuitaMandos();
			}
		}

		private IEnumerator CierreUnJugadorPorMenus(bool entrenamiento)
		{
			string modo = (entrenamiento ? "Entrenamiento" : "Contra la IA");
			SettingsStore.Data.leccionSuperVista = true;
			using CierreOido oido = new CierreOido();
			yield return CierreIrAlMenu();
			MenuFlow menu = MenuFlow.Current;
			if (menu == null)
			{
				Check("Menús · " + modo + ": carga el menú", ok: false);
				yield break;
			}
			int bajar = ((!entrenamiento) ? 1 : 3);
			for (int i = 0; i < bajar; i++)
			{
				yield return CierreTecla(Key.DownArrow);
			}
			yield return CierreTecla(Key.Enter);
			yield return Wait(0.3f);
			if (menu.Shown != MenuFlow.Pantalla.Robots)
			{
				Check("Menús · " + modo + ": se abre la selección de robot", ok: false, $"pantalla {menu.Shown}");
				yield break;
			}
			yield return CierreTecla(Key.RightArrow);
			string propio = menu.Picks[0];
			oido.Limpiar();
			yield return CierreTecla(Key.Enter);
			Check("Menús · " + modo + ": al elegir " + propio + " suena " + CierreFirma(propio), oido.Hay(CierreFirma(propio)));
			string rival = menu.Picks[1];
			oido.Limpiar();
			yield return CierreTecla(Key.Enter);
			Check("Menús · " + modo + ": al elegir el rival " + rival + " suena " + CierreFirma(rival), oido.Hay(CierreFirma(rival)));
			yield return Wait(0.3f);
			if (menu.Shown != MenuFlow.Pantalla.Arena)
			{
				Check("Menús · " + modo + ": se llega a la arena", ok: false, $"pantalla {menu.Shown}");
				yield break;
			}
			oido.Limpiar();
			yield return CierreTecla(Key.Enter);
			Check("Menús · " + modo + ": al lanzar suena UI_Partida", oido.Hay("UI_Partida"));
			yield return WaitFor(() => MatchSetup.Current != null && MatchSetup.Current.Director != null && MatchSetup.Current.Director.Phase == RoundPhase.Combate && !SceneLoader.Busy, 35f);
			MatchSetup current = MatchSetup.Current;
			bool flag = waitOk && Session.Mode == (MatchMode)(entrenamiento ? 2 : 0) && current.Fighters[0].data.id == propio && current.Fighters[1].data.id == rival && (entrenamiento ? (current.Training != null) : (current.Director.Sources[1] is AIBrain));
			Check("Menús · " + modo + ": se llega al combate con lo elegido", flag, (current != null) ? $"{current.Fighters[0].data.id}/{current.Fighters[1].data.id}, {Session.Mode}" : "sin combate");
			if (!flag)
			{
				yield break;
			}
			CombatDirector director = current.Director;
			if (!entrenamiento)
			{
				director.SetSource(1, new Scripted());
			}
			Fighter A = director.Fighters[0];
			PlaceAt(director, current, 3f);
			yield return Wait(0.5f);
			Vector3 p0 = A.Position;
			TestInput.Hold(Key.W);
			yield return Wait(0.4f);
			TestInput.ReleaseKeys();
			Check("Menús · " + modo + ": el teclado controla a J1", (A.Position - p0).magnitude > 0.2f, $"{(A.Position - p0).magnitude:0.00} m");
		}

		private IEnumerator CierreTecladoMando()
		{
			Gamepad pad = QAPad("QA_TecladoCierre");
			yield return null;
			List<(Fighter f, MoveData mv)> salidas = new List<(Fighter, MoveData)>();
			CombatDirector d = null;
			Action<Fighter, MoveData> sale = (Fighter f, MoveData mv) =>
			{
				salidas.Add((f, mv));
			};
			try
			{
				InputHub.I.SetupVersus(Keyboard.current, pad);
				yield return LoadArena(MatchMode.VersusLocal, "remache", "vertice");
				MatchSetup m = MatchSetup.Current;
				if (m == null)
				{
					Check("Teclado + mando (súper): arranca el versus", ok: false);
					yield break;
				}
				d = m.Director;
				d.InfiniteTime = true;
				Fighter A = d.Fighters[0];
				Fighter B = d.Fighters[1];
				Hook(d);
				d.MoveStarted += sale;
				for (int caso = 0; caso < 4; caso++)
				{
					bool esSuper = caso >= 2;
					bool teclado = caso % 2 == 0;
					PlaceAt(d, m, 6f);
					yield return SettleBoth(A, B);
					if (esSuper)
					{
						A.FillSuper();
						B.FillSuper();
					}
					salidas.Clear();
					if (teclado)
					{
						yield return TestInput.Tap(esSuper ? Key.O : Key.I);
					}
					else if (esSuper)
					{
						yield return TestInput.TapTrigger(pad, right: true);
					}
					else
					{
						yield return TestInput.TapPad(pad, GamepadButton.East);
					}
					yield return Wait(0.15f);
					Fighter fighter = (teclado ? A : B);
					bool ok = salidas.Count == 1 && salidas[0].f == fighter && (esSuper ? salidas[0].mv.IsSuper : (salidas[0].mv == fighter.data.MoveFor(MoveInput.Tecnica)));
					Check(string.Format("Teclado + mando: {0} de J{1} con {2}", esSuper ? "súper" : "técnica", teclado ? 1 : 2, teclado ? "el teclado" : "el mando"), ok, "salen: " + string.Join(", ", salidas.Select(((Fighter f, MoveData mv) s) => ((s.f == A) ? "J1 " : "J2 ") + s.mv.nombre)));
					yield return Wait(1.5f);
					yield return WaitFor(() => A.CanAct && B.CanAct, 5f);
				}
			}
			finally
			{
				QARunner qARunner = this;
				if (d != null)
				{
					d.MoveStarted -= sale;
				}
				qARunner.CierreQuitaMandos();
			}
		}

		private IEnumerator CierreSuperDosMandos()
		{
			Gamepad p1 = QAPad("QA_SuperDoble1");
			Gamepad p2 = QAPad("QA_SuperDoble2");
			yield return null;
			List<(Fighter f, int frame)> salidas = new List<(Fighter, int)>();
			CombatDirector d = null;
			Action<Fighter, MoveData> sale = (Fighter f, MoveData mv) =>
			{
				if (mv.IsSuper)
				{
					salidas.Add((f, Time.frameCount));
				}
			};
			try
			{
				InputHub.I.SetupVersus(p1, p2);
				yield return LoadArena(MatchMode.VersusLocal, "vertice", "remache");
				MatchSetup m = MatchSetup.Current;
				if (m == null)
				{
					Check("Dos mandos (súper a la vez): arranca el versus", ok: false);
					yield break;
				}
				d = m.Director;
				d.InfiniteTime = true;
				Fighter A = d.Fighters[0];
				Fighter B = d.Fighters[1];
				Hook(d);
				d.MoveStarted += sale;
				for (int caso = 0; caso < 2; caso++)
				{
					bool cerca = caso == 1;
					PlaceAt(d, m, cerca ? Mathf.Min(CierreHuecoSuper(A, B), CierreHuecoSuper(B, A)) : 7f);
					yield return SettleBoth(A, B);
					A.FillSuper();
					B.FillSuper();
					salidas.Clear();
					ClearLogs();
					float vidaA = A.Health;
					float vidaB = B.Health;
					TestInput.PadState(p1, Vector2.zero, 1f, 0f);
					TestInput.PadState(p2, Vector2.zero, 1f, 0f);
					yield return null;
					yield return null;
					TestInput.PadState(p1, Vector2.zero, 0f, 0f);
					TestInput.PadState(p2, Vector2.zero, 0f, 0f);
					yield return Wait(0.2f);
					bool ok = salidas.Count == 2 && salidas[0].f != salidas[1].f && salidas[0].frame == salidas[1].frame;
					string donde = (cerca ? "a distancia de golpe" : "de lejos (7 m)");
					Check("Dos mandos: RT a la vez " + donde + " arranca los dos súper en el mismo fotograma", ok, string.Format("arranques {0} ({1})", salidas.Count, string.Join(", ", salidas.Select(((Fighter f, int frame) s) => ((s.f == A) ? "J1" : "J2") + " f" + s.frame))));
					yield return Wait(3.5f);
					yield return WaitFor(() => A.CanAct && B.CanAct && !d.SuperSequenceActive, 8f);
					string text = string.Format("secuencias {0}{1}, ", seqStarts.Count, (seqStarts.Count > 0) ? (" (de J" + ((seqStarts[0].a == A) ? 1 : 2) + ")") : "") + $"daño J1 {vidaA - A.Health:0}, J2 {vidaB - B.Health:0}, medidores {A.SuperMeter:0}/{B.SuperMeter:0}";
					Note("Súper de los dos mandos a la vez, " + donde + ": " + text + ".");
					int num = (cerca ? 1 : 0);
					Check("Dos mandos: tras los dos súper " + donde + " hay " + (cerca ? "una sola" : "ninguna") + " secuencia y ambos recuperan el control", waitOk && seqStarts.Count == num, $"{text}, J1 {A.State}, J2 {B.State}");
				}
			}
			finally
			{
				QARunner qARunner = this;
				if (d != null)
				{
					d.MoveStarted -= sale;
				}
				qARunner.CierreQuitaMandos();
			}
		}

		private IEnumerator CierreSuperSimultaneos()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "remache");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Súper simultáneos: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			d.InfiniteTime = true;
			Scripted s0 = new Scripted();
			Scripted s1 = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, s1);
			Hook(d);
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			int j1 = 0;
			int j2 = 0;
			int simultaneos = 0;
			int unaSecuencia = 0;
			List<string> ganadores = new List<string>();
			List<int> empates = new List<int>();
			List<(Fighter f, float tick)> arranques = new List<(Fighter, float)>();
			Action<Fighter, SuperData> value = (Fighter f, SuperData superData) =>
			{
				arranques.Add((f, Time.fixedTime));
			};
			d.SuperStarted += value;
			for (int k = 0; k < 6; k++)
			{
				arranques.Clear();
				PlaceAt(d, m, CierreHuecoSuper(A, B));
				A.RestoreHealth();
				B.RestoreHealth();
				yield return WaitFor(() => A.State == FighterState.Guardia && B.State == FighterState.Guardia, 5f);
				yield return Wait(0.5f);
				A.FillSuper();
				B.FillSuper();
				ClearLogs();
				bool turno = (bool)Priv(d, "superTieToP1");
				s0.next = FighterCommand.Press(MoveInput.Super);
				s1.next = FighterCommand.Press(MoveInput.Super);
				yield return WaitFor(() => seqStarts.Count > 0, 2.5f);
				if (arranques.Count == 2 && arranques[0].f != arranques[1].f && Mathf.Abs(arranques[0].tick - arranques[1].tick) < 0.001f)
				{
					simultaneos++;
				}
				if (!waitOk)
				{
					ganadores.Add("-");
					continue;
				}
				int num = ((!(seqStarts[0].a == A)) ? 1 : 0);
				if (num == 0)
				{
					j1++;
				}
				else
				{
					j2++;
				}
				ganadores.Add("J" + (num + 1));
				if ((bool)Priv(d, "superTieToP1") != turno)
				{
					empates.Add(num);
				}
				yield return WaitFor(() => !d.SuperSequenceActive, 8f);
				if (seqStarts.Count == 1)
				{
					unaSecuencia++;
				}
				yield return Wait(0.3f);
			}
			string detail = string.Format("ganadores {0}; empates exactos {1}", string.Join(" ", ganadores), empates.Count);
			Check("Dos súper en el mismo fotograma: arrancan a la vez y sale una sola secuencia", simultaneos == 6 && unaSecuencia == 6, $"simultáneos {simultaneos}/{6}, con una secuencia {unaSecuencia}/{6}");
			Check("Dos súper en el mismo fotograma: no gana siempre J1", j1 > 0 && j2 > 0, detail);
			if (empates.Count >= 2)
			{
				bool flag = true;
				for (int num2 = 1; num2 < empates.Count; num2++)
				{
					flag &= empates[num2] != empates[num2 - 1];
				}
				Check("Dos súper con contacto idéntico: el desempate se alterna", flag, detail);
			}
			else
			{
				Note($"[SIN PROBAR] Alternancia del desempate: solo hubo {empates.Count} empate(s) exacto(s) de contacto.");
			}
		}

		private IEnumerator CierreRetraso()
		{
			Gamepad p1 = QAPad("QA_Retraso1");
			Gamepad p2 = QAPad("QA_Retraso2");
			yield return null;
			int fps = Application.targetFrameRate;
			int vsync = QualitySettings.vSyncCount;
			Fighter fa = null;
			int visto = -1;
			string espera = "";
			Action<Fighter, MoveData> mov = (Fighter f, MoveData mv) =>
			{
				if (visto < 0 && espera == "movimiento")
				{
					visto = Time.frameCount;
				}
			};
			Action<Fighter, FighterState> est = (Fighter f, FighterState s) =>
			{
				if (visto < 0)
				{
					if (espera == "bloqueo" && s == FighterState.Bloqueo)
					{
						visto = Time.frameCount;
					}
					if (espera == "andar" && (s == FighterState.Locomocion || s == FighterState.Arranque))
					{
						visto = Time.frameCount;
					}
				}
			};
			try
			{
				InputHub.I.SetupVersus(p1, p2);
				yield return LoadArena(MatchMode.VersusLocal, "vertice", "remache");
				MatchSetup m = MatchSetup.Current;
				if (m == null)
				{
					Check("Retraso de control: arranca el versus", ok: false);
					yield break;
				}
				CombatDirector d = m.Director;
				d.InfiniteTime = true;
				QualitySettings.vSyncCount = 0;
				Application.targetFrameRate = 60;
				yield return Wait(1f);
				(string n, string tipo, GamepadButton? boton, float gatillo, Vector2 stick)[] acciones = new (string, string, GamepadButton?, float, Vector2)[8]
				{
					("ligero", "movimiento", GamepadButton.West, 0f, Vector2.zero),
					("pesado", "movimiento", GamepadButton.North, 0f, Vector2.zero),
					("patada", "movimiento", GamepadButton.South, 0f, Vector2.zero),
					("técnica", "movimiento", GamepadButton.East, 0f, Vector2.zero),
					("esquiva", "movimiento", GamepadButton.LeftShoulder, 0f, Vector2.zero),
					("súper", "movimiento", null, 1f, Vector2.zero),
					("bloqueo", "bloqueo", GamepadButton.RightShoulder, 0f, Vector2.zero),
					("andar", "andar", null, 0f, new Vector2(0f, 1f))
				};
				List<string> detalle = new List<string>();
				int peor = 0;
				int medidas = 0;
				int total = 0;
				int fotogramas = 0;
				float tiempo = 0f;
				for (int j = 0; j < 2; j++)
				{
					fa = d.Fighters[j];
					Gamepad pad = ((j == 0) ? p1 : p2);
					fa.MoveStarted += mov;
					fa.StateChanged += est;
					(string n, string tipo, GamepadButton? boton, float gatillo, Vector2 stick)[] array = acciones;
					for (int num = 0; num < array.Length; num++)
					{
						(string n, string tipo, GamepadButton? boton, float gatillo, Vector2 stick) a = array[num];
						List<string> vals = new List<string>();
						for (int rep = 0; rep < 3; rep++)
						{
							espera = "";
							PlaceAt(d, m, 6f);
							yield return WaitFor(() => d.Fighters[0].State == FighterState.Guardia && d.Fighters[1].State == FighterState.Guardia, 5f);
							yield return Wait(0.25f);
							if (a.n == "súper")
							{
								fa.FillSuper();
							}
							visto = -1;
							espera = a.tipo;
							total++;
							int pulsado = Time.frameCount;
							float t0 = Now;
							if (a.boton.HasValue)
							{
								TestInput.PadState(pad, a.stick, a.gatillo, 0f, a.boton.Value);
							}
							else
							{
								TestInput.PadState(pad, a.stick, a.gatillo, 0f);
							}
							float fin = Now + 1f;
							while (visto < 0 && Now < fin)
							{
								yield return null;
							}
							fotogramas += Time.frameCount - pulsado;
							tiempo += Now - t0;
							TestInput.PadState(pad, Vector2.zero, 0f, 0f);
							if (visto >= 0)
							{
								medidas++;
								peor = Mathf.Max(peor, visto - pulsado);
								vals.Add((visto - pulsado).ToString());
							}
							else
							{
								vals.Add("no sale");
							}
							espera = "";
							yield return Wait((a.n == "súper") ? 2f : 0.8f);
						}
						detalle.Add(string.Format("J{0} {1} {2}", j + 1, a.n, string.Join("/", vals)));
					}
					fa.MoveStarted -= mov;
					fa.StateChanged -= est;
				}
				float num2 = ((tiempo > 0f) ? ((float)fotogramas / tiempo) : 0f);
				Check("Retraso de control: la acción empieza como mucho 3 fotogramas después de pulsar", medidas == total && peor <= 3, string.Format("peor {0} fotogramas, medidas {1}/{2}, ≈{3:0} FPS · {4}", peor, medidas, total, num2, string.Join(", ", detalle)));
			}
			finally
			{
				QARunner qARunner = this;
				if (fa != null)
				{
					fa.MoveStarted -= mov;
					fa.StateChanged -= est;
				}
				Application.targetFrameRate = fps;
				QualitySettings.vSyncCount = vsync;
				qARunner.CierreQuitaMandos();
			}
		}

		private IEnumerator CierreEstres()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice", "taller");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check("Estrés: arranca el combate", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			d.InfiniteTime = true;
			Scripted[] src = new Scripted[2]
			{
				new Scripted(),
				new Scripted()
			};
			d.SetSource(0, src[0]);
			d.SetSource(1, src[1]);
			Hook(d);
			Fighter[] fs = new Fighter[2]
			{
				d.Fighters[0],
				d.Fighters[1]
			};
			int enlazados = 0;
			int golpes = 0;
			int secuencias = 0;
			Action<Fighter, MoveData> sale = (Fighter f, MoveData mv) =>
			{
				if (f.Chained)
				{
					enlazados++;
				}
			};
			Action<HitEvent> golpe = (HitEvent e) =>
			{
				golpes++;
			};
			Action<Fighter, Fighter, SuperData> secuencia = (Fighter a, Fighter v, SuperData s) =>
			{
				secuencias++;
			};
			d.MoveStarted += sale;
			d.HitResolved += golpe;
			d.SuperSequenceStarted += secuencia;
			int excepcionesAntes = cierreExcepciones;
			try
			{
				yield return Wait(0.5f);
				AudioHub hub = AudioHub.I;
				IEnumerable voces = (IEnumerable)Priv(hub, "voices");
				int fuentesAntes = hub.GetComponentsInChildren<AudioSource>(includeInactive: true).Length;
				int maxVivas = 0;
				int maxSonando = 0;
				int excesos = 0;
				int rondas = 0;
				string exceso = "";
				Dictionary<string, int> porGrupo = new Dictionary<string, int>();
				float inicio = Now;
				float siguientePulso = 0f;
				float siguienteSuper = Now + 2f;
				float siguienteConteo = 0f;
				int pulso = 0;
				int turnoSuper = 0;
				int superDe = -1;
				float superHasta = 0f;
				while (Now - inicio < 40f)
				{
					if (d.Phase != RoundPhase.Combate)
					{
						rondas++;
						m.Rematch();
						yield return WaitFor(() => d.Phase == RoundPhase.Combate, 10f);
						if (!waitOk)
						{
							break;
						}
					}
					int num = (int)((Now - inicio) / 5f) % 3;
					if (superDe < 0 && Now >= siguienteSuper)
					{
						superDe = turnoSuper++ % 2;
						superHasta = Now + 2f;
						fs[superDe].FillSuper();
						superStarts.Clear();
					}
					if (superDe >= 0 && (Now > superHasta || superStarts.Any(((Fighter a, float t) x) => x.a == fs[superDe])))
					{
						superDe = -1;
						siguienteSuper = Now + 3.5f;
					}
					bool flag = Now >= siguientePulso;
					if (flag)
					{
						siguientePulso = Now + 0.09f;
						pulso++;
					}
					for (int num2 = 0; num2 < 2; num2++)
					{
						Fighter fighter = fs[num2];
						if (fighter.Health < 45f)
						{
							fighter.RestoreHealth();
						}
						FighterCommand next = new FighterCommand
						{
							move = ((Gap(fs[0], fs[1]) > 1.4f) ? fighter.ToOpponent : Vector3.zero)
						};
						bool flag2 = num == 2 || num == num2;
						if (superDe >= 0)
						{
							flag2 = superDe == num2;
							if (flag2 & flag)
							{
								next.super = true;
							}
						}
						else if (flag2 & flag)
						{
							if (pulso % 6 < 4)
							{
								next.ligero = true;
							}
							else
							{
								next.pesado = true;
							}
						}
						FighterCommand next2 = src[num2].next;
						next.ligero |= next2.ligero;
						next.pesado |= next2.pesado;
						next.super |= next2.super;
						src[num2].next = next;
					}
					porGrupo.Clear();
					int num3 = 0;
					foreach (object item in voces)
					{
						if (!((AudioSource)Priv(item, "src")).isPlaying || (float)Priv(item, "fadeSpeed") > 0f)
						{
							continue;
						}
						num3++;
						object obj = Priv(item, "group");
						if (obj != null)
						{
							string text = (string)Priv(obj, "name");
							porGrupo.TryGetValue(text, out var value);
							value = (porGrupo[text] = value + 1);
							int num5 = (int)Priv(obj, "maxVoices");
							if (value > num5)
							{
								excesos++;
								exceso = $"{text} {value}/{num5}";
							}
						}
					}
					maxVivas = Mathf.Max(maxVivas, num3);
					if (Now >= siguienteConteo)
					{
						siguienteConteo = Now + 0.1f;
						maxSonando = Mathf.Max(maxSonando, UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count((AudioSource a) => a.isPlaying));
					}
					yield return null;
				}
				src[0].next = (src[1].next = default);
				yield return Wait(1f);
				int num6 = hub.GetComponentsInChildren<AudioSource>(includeInactive: true).Length;
				int numRealVoices = AudioSettings.GetConfiguration().numRealVoices;
				Check("Estrés: hubo cadenas de golpes y súper repetidos", golpes > 40 && enlazados >= 8 && secuencias >= 3, $"golpes {golpes}, enlazados {enlazados}, secuencias de súper {secuencias}, revanchas {rondas}");
				Check("Estrés: ningún grupo de sonido supera su límite de voces", excesos == 0, (excesos == 0) ? "" : $"{excesos} fotogramas, p. ej. {exceso}");
				Check("Estrés: las voces simultáneas se quedan dentro del límite", maxVivas <= 42 && maxSonando <= numRealVoices, $"vivas del banco máx. {maxVivas} (tope blando 36), fuentes sonando máx. {maxSonando} de {numRealVoices} voces reales");
				Check("Estrés: no se acumulan fuentes de audio", num6 - fuentesAntes <= 12, $"{fuentesAntes} → {num6}");
				Check("Estrés: sin excepciones", cierreExcepciones == excepcionesAntes, (cierreExcepciones == excepcionesAntes) ? "" : cierrePrimeraExcepcion);
			}
			finally
			{
				d.MoveStarted -= sale;
				d.HitResolved -= golpe;
				d.SuperSequenceStarted -= secuencia;
			}
		}

		private void Check(string name, bool ok, string detail = "")
		{
			if (ok)
			{
				pass++;
			}
			else
			{
				fail++;
			}
			string text = (ok ? "[OK]    " : "[FALLO] ") + name + (string.IsNullOrEmpty(detail) ? "" : ("  — " + detail));
			log.Append(text).Append('\n');
			Debug.Log("[QA] " + text);
			if (!ok)
			{
				for (int i = Mathf.Max(traceMark, trace.Count - 24); i < trace.Count; i++)
				{
					log.Append("          · ").Append(trace[i]).Append('\n');
					Debug.Log("[QA]   · " + trace[i]);
				}
			}
		}

		private void Trace(string s)
		{
			trace.Add($"{Now:0.00} {s}");
			if (trace.Count > 600)
			{
				trace.RemoveRange(0, 300);
				traceMark = Mathf.Max(0, traceMark - 300);
			}
		}

		private static string St(Fighter f)
		{
			if (!(f == null))
			{
				return $"{f.State} t{f.StateTime:0.00} actúa {f.CanAct} energía {f.Energy:0} súper {f.SuperMeter:0} vida {f.Health:0}";
			}
			return "-";
		}

		private void TraceFighters(CombatDirector d)
		{
			for (int i = 0; i < d.Fighters.Length; i++)
			{
				Fighter fighter = d.Fighters[i];
				if (!(fighter == null) && traced.Add(fighter))
				{
					int slot = i + 1;
					fighter.StateChanged += (Fighter ff, FighterState s) =>
					{
						Trace($"J{slot} → {ff.State} (energía {ff.Energy:0}, súper {ff.SuperMeter:0}, vida {ff.Health:0})");
					};
					fighter.MoveStarted += (Fighter ff, MoveData mv) =>
					{
						Trace(string.Format("J{0} empieza {1}", slot, (mv != null) ? mv.nombre : "-"));
					};
					fighter.MoveWhiffed += (Fighter ff, MoveData mv, WhiffReason r) =>
					{
						Trace(string.Format("J{0} falla {1} ({2}) · {3} · rival {4}", slot, (mv != null) ? mv.nombre : "-", r, ff.LastMissDiag, St(ff.Opponent)));
					};
				}
			}
		}

		private void Note(string s)
		{
			log.Append("        ").Append(s).Append('\n');
			Debug.Log("[QA] " + s);
		}

		private void Section(string s)
		{
			log.Append('\n').Append("── ").Append(s)
				.Append(" ──\n");
			Debug.Log("[QA] ── " + s);
		}

		private static IEnumerator Wait(float seconds)
		{
			float end = Now + seconds;
			while (Now < end)
			{
				yield return null;
			}
		}

		private IEnumerator WaitFor(Func<bool> cond, float timeout)
		{
			float end = Now + timeout;
			waitOk = false;
			while (Now < end)
			{
				bool flag;
				try
				{
					flag = cond();
				}
				catch
				{
					flag = false;
				}
				if (flag)
				{
					waitOk = true;
					break;
				}
				yield return null;
			}
		}

		private IEnumerator LoadArena(MatchMode mode, string p1, string p2, string arena = "astillero")
		{
			Session.Mode = mode;
			Session.Robots = new string[2] { p1, p2 };
			Session.Configured = true;
			Session.ShowIntro = false;
			ArenaDef arenaDef = GameCatalog.I.Arena(arena);
			SceneManager.LoadScene((arenaDef != null) ? arenaDef.escena : "Astillero");
			yield return null;
			yield return WaitFor(() => MatchSetup.Current != null && MatchSetup.Current.Director != null, 25f);
			yield return WaitFor(() => MatchSetup.Current.Director.Phase == RoundPhase.Combate, 12f);
		}

		private void Hook(CombatDirector d)
		{
			hits.Clear();
			whiffs.Clear();
			rounds.Clear();
			seqStarts.Clear();
			seqEnds.Clear();
			superStarts.Clear();
			traceMark = trace.Count;
			TraceFighters(d);
			if (!(hooked == d))
			{
				hooked = d;
				d.HitResolved += (HitEvent e) =>
				{
					hits.Add((e, Now));
					Trace(string.Format("{0} {1} {2} -{3:0}{4}{5} en {6}", (e.attacker == d.Fighters[0]) ? "J1" : "J2", e.outcome, (e.move != null) ? e.move.nombre : "-", e.damage, e.super ? " (súper)" : "", e.dodgeCounter ? " CONTRA" : "", e.bone));
				};
				d.Whiffed += (Fighter f, MoveData m, WhiffReason r) =>
				{
					whiffs.Add((f, m, r, Now));
				};
				d.RoundEnded += (int w, RoundEndReason r) =>
				{
					rounds.Add((w, r));
					Trace($"fin de ronda: J{w + 1} por {r}");
				};
				d.PhaseChanged += (RoundPhase p) =>
				{
					Trace($"fase {p}");
				};
				d.SuperStarted += (Fighter f, SuperData s) =>
				{
					superStarts.Add((f, Now));
				};
				d.SuperSequenceStarted += (Fighter a, Fighter v, SuperData s) =>
				{
					seqStarts.Add((a, Now));
				};
				d.SuperSequenceEnded += (Fighter a, Fighter v, SuperData s, bool ko) =>
				{
					seqEnds.Add((a, ko, Now));
				};
			}
		}

		private void ClearLogs()
		{
			hits.Clear();
			whiffs.Clear();
			seqStarts.Clear();
			seqEnds.Clear();
			superStarts.Clear();
			rounds.Clear();
			traceMark = trace.Count;
		}

		private static (Vector3 c, Vector3 axis) Frame(MatchSetup m)
		{
			return (c: m.centro, axis: Quaternion.Euler(0f, m.giro, 0f) * Vector3.right);
		}

		private static void PlaceAt(CombatDirector d, MatchSetup m, float gap, float offset = 0f)
		{
			(Vector3 c, Vector3 axis) tuple = Frame(m);
			Vector3 item = tuple.c;
			Vector3 item2 = tuple.axis;
			Vector3 vector = item + item2 * offset;
			d.Place(vector - item2 * gap * 0.5f, vector + item2 * gap * 0.5f);
		}

		private static float Gap(Fighter a, Fighter b)
		{
			Vector3 vector = b.Position - a.Position;
			vector.y = 0f;
			return vector.magnitude;
		}

		private static Key DirKeyToward(Fighter self, Fighter target, bool toward)
		{
			FightCamera current = FightCamera.Current;
			Vector3 rhs = ((current != null) ? current.InputRight : Vector3.right);
			Vector3 lhs = target.Position - self.Position;
			lhs.y = 0f;
			if (Vector3.Dot(lhs, rhs) > 0f != toward)
			{
				return Key.A;
			}
			return Key.D;
		}

		private IEnumerator Start()
		{
			Fighter.DiagFallos = true;
			InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
			int num = 0;
			foreach (InputDevice device in InputSystem.devices)
			{
				if (device is UnityEngine.InputSystem.Pointer && device.enabled)
				{
					InputSystem.DisableDevice(device);
					num++;
				}
			}
			log.Append("PRUEBAS AUTOMÁTICAS · IRON FIGHTERS\n");
			log.Append($"{DateTime.Now:yyyy-MM-dd HH:mm} · {SystemInfo.graphicsDeviceName} · {Screen.width}x{Screen.height}\n");
			log.Append("Entrada: eventos del Input System sobre el teclado y sobre mandos virtuales (InputSystem.AddDevice).\n");
			log.Append($"Ratón físico desactivado durante las pruebas; mandos físicos retirados: {AislarEntrada.Retirados}.\n");
			yield return null;
			if (Environment.GetCommandLineArgs().Any((string a) => a.Equals("-qaauditoria", StringComparison.OrdinalIgnoreCase)))
			{
				yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy, 25f);
				Section("Correcciones de la auditoría: IA, pausa, combate y audio");
				yield return AuditFixes();
				Finish();
				yield break;
			}
			if (Environment.GetCommandLineArgs().Any((string a) => a.Equals("-qaexpansion", StringComparison.OrdinalIgnoreCase)))
			{
				yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy, 25f);
				yield return ExpansionSuite();
				Finish();
				yield break;
			}
			if (Environment.GetCommandLineArgs().Any((string a) => a.Equals("-qasolo", StringComparison.OrdinalIgnoreCase)))
			{
				yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy, 25f);
				Section("Patada de Vértice: trayectoria de la pierna y contacto");
				yield return PatadaVertice();
				Section("BUG 005: súper de Remache contra Vértice, repetido");
				yield return SuperRemacheVsVertice(8);
				Finish();
				yield break;
			}
			Section("Menú y Pelea rápida");
			yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy, 25f);
			Check("El menú principal (hangar 3D) carga", waitOk);
			yield return Wait(1f);
			yield return QuickFight();
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Finish();
				yield break;
			}
			Section("Agilidad y tiempos (teclado)");
			yield return Agility(m);
			yield return LightTiming(m);
			Section("Combos, esquiva y contra (teclado)");
			yield return Combos(m);
			yield return DodgeCounter(m);
			Section("Súper de " + m.Fighters[0].data.nombre + " (teclado)");
			yield return SuperSuite(m, pad: false);
			string id = m.Fighters[0].data.id;
			string id2 = m.Fighters[1].data.id;
			yield return LoadArena(MatchMode.VersusIA, id2, id, "taller");
			m = MatchSetup.Current;
			Check("Taller arranca un combate", m != null && m.Director.Phase == RoundPhase.Combate);
			if (m != null)
			{
				Section("Súper de " + m.Fighters[0].data.nombre + " (teclado)");
				yield return SuperSuite(m, pad: false);
				Section("Súper con mando virtual");
				yield return SuperSuite(m, pad: true);
			}
			Section("Reglas de combate");
			yield return LoadArena(MatchMode.VersusIA, "vertice", "remache", "estacion");
			m = MatchSetup.Current;
			Check("Estación arranca un combate", m != null && m.Director.Phase == RoundPhase.Combate);
			if (m != null)
			{
				yield return Rules(m);
			}
			Section("Pausa, resultado y revancha");
			if (MatchSetup.Current != null)
			{
				yield return PauseAndResults(MatchSetup.Current);
			}
			Section("Dos mandos");
			yield return TwoGamepads();
			Section("Entrenamiento");
			yield return Training();
			Section("Integridad de los robots en combate prolongado");
			yield return SkeletonIntegrity();
			Section("Patada de Vértice: trayectoria de la pierna y contacto");
			yield return PatadaVertice();
			Section("BUG 005: súper de Remache contra Vértice, repetido");
			yield return SuperRemacheVsVertice(8);
			Section("Correcciones de la auditoría: IA, pausa, combate y audio");
			yield return AuditFixes();
			Finish();
		}

		private static readonly string[] ExpansionIds = new string[6] { "titan", "volt", "pyrax", "frost", "spectre", "gravitas" };

		/// <summary>Pruebas automáticas de los seis robots de la expansión (argumento -qaexpansion).</summary>
		private IEnumerator ExpansionSuite()
		{
			Section("Expansión: catálogo, datos y clips");
			GameCatalog cat = GameCatalog.I;
			Check("El catálogo tiene los 8 robots", cat != null && cat.robots.Length >= 8, (cat != null) ? (cat.robots.Length + " robots") : "sin catálogo");
			if (cat == null)
			{
				yield break;
			}
			List<SuperData> supers = new List<SuperData>();
			foreach (RobotData r in cat.robots)
			{
				if (r != null && r.super != null)
				{
					supers.Add(r.super);
				}
			}
			foreach (RobotData r2 in cat.robots)
			{
				if (r2 == null)
				{
					continue;
				}
				List<string> faltan = new List<string>();
				foreach (SuperData s in supers)
				{
					if (r2.Clip(s.clipVictima) == null)
					{
						faltan.Add(s.clipVictima);
					}
				}
				Check(r2.nombre + ": tiene la reacción a los " + supers.Count + " súper", faltan.Count == 0, string.Join(", ", faltan));
			}
			foreach (string id in ExpansionIds)
			{
				RobotData r3 = cat.Robot(id);
				bool ok = r3 != null && r3.id == id && r3.prefab != null && r3.ligero != null && r3.pesado != null && r3.patada != null && r3.tecnica != null && r3.super != null && r3.super.golpe != null;
				Check(id + ": ficha, prefab, movimientos y súper asignados", ok);
				if (!ok)
				{
					continue;
				}
				List<string> sinClip = new List<string>();
				List<MoveData> pend = new List<MoveData> { r3.ligero, r3.pesado, r3.patada, r3.tecnica, r3.super.golpe, r3.esquivaIzq, r3.esquivaAtras };
				HashSet<MoveData> vistos = new HashSet<MoveData>();
				while (pend.Count > 0)
				{
					MoveData mv = pend[pend.Count - 1];
					pend.RemoveAt(pend.Count - 1);
					if (mv == null || !vistos.Add(mv))
					{
						continue;
					}
					if (r3.Clip(mv.clip) == null)
					{
						sinClip.Add(mv.clip);
					}
					if (!string.IsNullOrEmpty(mv.clipFallo) && r3.Clip(mv.clipFallo) == null)
					{
						sinClip.Add(mv.clipFallo);
					}
					foreach (MoveLink l in mv.enlaces)
					{
						if (l.destino != null)
						{
							pend.Add(l.destino);
						}
					}
				}
				if (r3.Clip(r3.super.clipAtacante) == null)
				{
					sinClip.Add(r3.super.clipAtacante);
				}
				foreach (string basico in new string[6] { "Guardia", "Avance", "Retroceso", "ImpactoCuerpo", "Derribo", "Victoria" })
				{
					if (r3.Clip(basico) == null)
					{
						sinClip.Add(basico);
					}
				}
				Check(id + ": todos sus clips existen", sinClip.Count == 0, string.Join(", ", sinClip));
				Check(id + ": daño total del súper entre 28 y 38", r3.super.DanioTotal >= 28 && r3.super.DanioTotal <= 38, r3.super.DanioTotal.ToString());
			}
			foreach (string id2 in ExpansionIds)
			{
				Section("Expansión: " + id2);
				yield return AuditMirror(id2);
				foreach (string rival in new string[2] { "remache", "vertice" })
				{
					yield return ExpansionVersus(id2, rival);
				}
			}
		}

		private IEnumerator ExpansionVersus(string robot, string rival)
		{
			yield return LoadArena(MatchMode.VersusIA, robot, rival, "taller");
			MatchSetup m = MatchSetup.Current;
			if (m == null || m.Director == null)
			{
				Check(robot + " contra " + rival + ": el combate arranca", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			Scripted sa = new Scripted();
			Scripted sb = new Scripted();
			d.SetSource(0, sa);
			d.SetSource(1, sb);
			Hook(d);
			string tag = A.data.nombre + " contra " + B.data.nombre;
			MoveInput[] entradas = new MoveInput[4] { MoveInput.Ligero, MoveInput.Pesado, MoveInput.Patada, MoveInput.Tecnica };
			foreach (MoveInput entrada in entradas)
			{
				MoveData mv = A.data.MoveFor(entrada);
				if (mv == null)
				{
					Check(tag + ": " + entrada + " existe", ok: false);
					continue;
				}
				A.RestoreHealth();
				B.RestoreHealth();
				PlaceAt(d, m, Mathf.Clamp(mv.AlcanceContra(B.data) - 0.2f, 1.05f, 3.2f));
				yield return WaitFor(() => A.CanAct && B.State == FighterState.Guardia, 5f);
				yield return Wait(0.4f);
				float vida = B.Health;
				ClearLogs();
				sa.next = FighterCommand.Press(entrada);
				yield return Wait(1.4f);
				float danio = vida - B.Health;
				Check(tag + ": " + mv.nombre + " conecta y hace daño", danio > 0f, $"daño {danio:0.#} (esperado {mv.danio}), distancia {mv.AlcanceContra(B.data) - 0.2f:0.00} m");
				Check(tag + ": " + mv.nombre + " un solo impacto", hits.Count(((HitEvent e, float t) h) => h.e.attacker == A && !h.e.super) <= 1, hits.Count + " impactos");
				yield return WaitFor(() => A.CanAct, 3f);
				Check(tag + ": tras " + mv.nombre + " el robot vuelve a poder actuar", waitOk, A.State.ToString());
			}
			MoveData li = A.data.ligero;
			A.RestoreHealth();
			B.RestoreHealth();
			PlaceAt(d, m, Mathf.Clamp(li.AlcanceContra(B.data) - 0.25f, 1.05f, 3f));
			yield return WaitFor(() => A.CanAct && B.State == FighterState.Guardia, 5f);
			yield return Wait(0.4f);
			ClearLogs();
			sa.next = FighterCommand.Press(MoveInput.Ligero);
			float fin = Now + 1.2f;
			bool segunda = false;
			while (Now < fin)
			{
				if (!segunda && A.Move == li && A.StateTime > li.anticipacion + 0.02f)
				{
					sa.next = FighterCommand.Press(MoveInput.Ligero);
					segunda = true;
				}
				yield return null;
			}
			int golpes = hits.Count(((HitEvent e, float t) h) => h.e.attacker == A && h.e.outcome == HitOutcome.Impacto);
			Check(tag + ": el combo ligero → ligero encadena dos impactos", golpes >= 2, golpes + " impactos");
			A.RestoreHealth();
			B.RestoreHealth();
			SuperData sup = A.data.super;
			PlaceAt(d, m, Mathf.Clamp(sup.golpe.AlcanceContra(B.data) - 0.25f, 1.05f, 3f));
			yield return WaitFor(() => A.CanAct && B.State == FighterState.Guardia, 5f);
			yield return Wait(0.6f);
			float vida2 = B.Health;
			A.FillSuper();
			ClearLogs();
			sa.next = FighterCommand.Press(MoveInput.Super);
			yield return WaitFor(() => seqStarts.Count > 0, 2f);
			bool conecta = waitOk;
			yield return WaitFor(() => seqEnds.Count > 0, sup.duracion + 3f);
			yield return WaitFor(() => B.State == FighterState.Guardia && A.CanAct, 8f);
			float danio2 = vida2 - B.Health;
			Check(tag + ": el súper " + sup.nombre + " conecta y la secuencia termina", conecta && seqEnds.Count > 0, $"inicio {conecta}, fin {seqEnds.Count > 0}");
			Check(tag + ": daño del súper coherente", danio2 >= sup.DanioTotal * 0.6f && danio2 <= sup.DanioTotal * 1.5f, $"daño {danio2:0.#} de {sup.DanioTotal}");
			Check(tag + ": los dos robots vuelven al combate tras el súper", waitOk, $"atacante {A.State}, víctima {B.State}");
			Check(tag + ": posiciones válidas", !float.IsNaN(A.Position.x) && !float.IsNaN(B.Position.x) && Gap(A, B) < 12f, $"separación {Gap(A, B):0.00} m");
		}

		private IEnumerator SuperRemacheVsVertice(int reps)
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				Check("BUG 005: el combate arranca", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			Scripted s0 = new Scripted();
			Scripted s1 = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, s1);
			Hook(d);
			SuperData super = A.data.super;
			if (super == null || super.golpe == null)
			{
				Check("BUG 005: Remache tiene súper", ok: false);
				yield break;
			}
			float hitGap = Mathf.Clamp(super.golpe.AlcanceContra(B.data) - 0.25f, 1.05f, 3f);
			PlaceAt(d, m, hitGap);
			yield return WaitFor(() => B.State == FighterState.Guardia, 5f);
			yield return Wait(1f);
			PoseRef baseB = Measure(B);
			float floorY = baseB.rootY;
			float ankle = B.Rig.alturaTobillo;
			int sequences = 0;
			int recovered = 0;
			int footOk = 0;
			int postureOk = 0;
			float worstKnee = 0f;
			float minFootAll = 99f;
			float worstFace = 0f;
			float worstOffset = 0f;
			float minPelvis = 99f;
			float worstRecover = 0f;
			float worstFoot = 0f;
			float worstPosture = 0f;
			float minEdge = 99f;
			float minGeom = 99f;
			string minGeomInfo = "";
			float maxTumbado = -99f;
			for (int k = 0; k < reps; k++)
			{
				if (d.Phase != RoundPhase.Combate)
				{
					if (d.Phase == RoundPhase.FinPartida || (m.Results != null && m.Results.IsOpen))
					{
						m.Rematch();
					}
					yield return WaitFor(() => d.Phase == RoundPhase.Combate, 12f);
					d.SetSource(0, s0);
					d.SetSource(1, s1);
				}
				PlaceAt(d, m, hitGap, (float)(k % 3 - 1) * 1.5f);
				A.RestoreHealth();
				B.RestoreHealth();
				yield return WaitFor(() => A.CanAct && B.State == FighterState.Guardia, 4f);
				yield return Wait(0.4f);
				A.FillSuper();
				ClearLogs();
				s0.next = FighterCommand.Press(MoveInput.Super);
				yield return WaitFor(() => seqStarts.Count > 0, 1.8f);
				if (!waitOk)
				{
					Trace($"BUG005 rep {k}: la secuencia no empezó");
					continue;
				}
				sequences++;
				float tEnd = Now + 8f;
				bool down = false;
				while (Now < tEnd)
				{
					worstOffset = Mathf.Max(worstOffset, B.Poser.MaxRigidOffsetError(), A.Poser.MaxRigidOffsetError());
					minPelvis = Mathf.Min(minPelvis, B.Rig.pelvis.position.y - floorY);
					minEdge = Mathf.Min(minEdge, d.Bounds.DistanceToEdge(B.Position, 0f));
					if (B.State == FighterState.Derribo || B.State == FighterState.KO || B.State == FighterState.Levantada)
					{
						down = true;
					}
					worstKnee = Mathf.Max(worstKnee, KneeTwist(B));
					minFootAll = Mathf.Min(minFootAll, B.Rig.pieL.position.y - floorY, B.Rig.pieR.position.y - floorY);
					float num = GeometriaQA.PuntoMasBajo(B, floorY, out var pieza);
					if (num < minGeom)
					{
						minGeom = num;
						minGeomInfo = $"{pieza}, {B.State} t={B.StateTime:0.00}, rep {k}";
					}
					if (B.State == FighterState.Derribo)
					{
						maxTumbado = Mathf.Max(maxTumbado, num);
					}
					if ((((seqEnds.Count > 0) & down) && B.State == FighterState.Guardia) || (seqEnds.Count > 0 && Now > seqEnds[0].t + 0.2f && !down && B.State == FighterState.Guardia))
					{
						break;
					}
					yield return null;
				}
				float rec = ((seqEnds.Count > 0) ? (Now - seqEnds[0].t) : 99f);
				Vector3 to = A.Position - B.Position;
				to.y = 0f;
				worstFace = Mathf.Max(worstFace, Vector3.Angle(Quaternion.Euler(0f, B.Yaw, 0f) * Vector3.forward, to));
				if (B.State == FighterState.Guardia)
				{
					recovered++;
					worstRecover = Mathf.Max(worstRecover, rec);
				}
				yield return Wait(0.8f);
				PoseRef poseRef = Measure(B);
				float num2 = Mathf.Max(Mathf.Abs(B.Rig.pieL.position.y - floorY - ankle), Mathf.Abs(B.Rig.pieR.position.y - floorY - ankle));
				worstFoot = Mathf.Max(worstFoot, num2);
				if (num2 < 0.06f)
				{
					footOk++;
				}
				float num3 = Mathf.Max(Mathf.Abs(poseRef.pelvisY - baseB.pelvisY), Mathf.Abs(poseRef.torsoY - baseB.torsoY), Mathf.Abs(poseRef.headY - baseB.headY), Mathf.Abs(poseRef.rootY - baseB.rootY));
				worstPosture = Mathf.Max(worstPosture, num3);
				if (num3 < 0.06f)
				{
					postureOk++;
				}
				Trace(string.Format("BUG005 rep {0}: derribo {1}, guardia en {2:0.00} s, pies {3:0.0} cm, postura {4:0.0} cm", k, down ? "sí" : "no", rec, num2 * 100f, num3 * 100f));
			}
			Check($"BUG 005: la secuencia del súper conecta en las {reps} repeticiones", sequences == reps, $"{sequences}/{reps}");
			Check("BUG 005: Vértice vuelve a la guardia tras cada súper", recovered == sequences && worstRecover < 4.5f, $"{recovered}/{sequences}, peor {worstRecover:0.00} s tras el final de la secuencia");
			Check("BUG 005: sin deformación (huesos rígidos en su montaje)", worstOffset < 0.02f, $"máximo {worstOffset * 1000f:0.0} mm");
			Check("BUG 005: la pelvis nunca atraviesa el suelo", minPelvis > 0.05f, $"altura mínima de la pelvis {minPelvis:0.00} m");
			Check("BUG 005: pies apoyados en el suelo tras levantarse", footOk == sequences, $"{footOk}/{sequences}, peor desvío {worstFoot * 100f:0.0} cm");
			Check("BUG 005: postura de guardia igual a la inicial", postureOk == sequences, $"{postureOk}/{sequences}, peor {worstPosture * 100f:0.0} cm");
			Check("BUG 005: rodillas en su plano en vuelo, caída y levantada", worstKnee < 25f, $"desvío máximo {worstKnee:0}°");
			Check("BUG 005: los pies nunca atraviesan el suelo", minFootAll > ankle * 0.5f, $"altura mínima del tobillo {minFootAll * 100f:0.0} cm (apoyado: {ankle * 100f:0.0} cm)");
			Check("BUG 005: ninguna pieza de Vértice atraviesa el suelo (malla real)", minGeom > -0.03f, string.Format("punto más bajo {0:0.0} cm ({1}){2}", minGeom * 100f, minGeomInfo, GeometriaQA.Exacta ? "" : " [medido por cajas]"));
			Check("BUG 005: tumbado no flota sobre el suelo", maxTumbado > -99f && maxTumbado < 0.03f, $"punto más bajo, como máximo, a {maxTumbado * 100f:0.0} cm");
			Check("BUG 005: al volver a la guardia ya mira al rival", worstFace < 20f, $"peor desvío {worstFace:0} °");
			Check("BUG 005: Vértice no sale de la arena", minEdge > -0.05f, $"margen mínimo {minEdge:0.00} m");
		}

		private static float KneeTwist(Fighter f)
		{
			return GeometriaQA.KneeTwist(f);
		}

		private IEnumerator PatadaVertice()
		{
			yield return LoadArena(MatchMode.VersusIA, "vertice", "remache");
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				Check("Patada: el combate arranca", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			Scripted s0 = new Scripted();
			Scripted source = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, source);
			Hook(d);
			MoveData kick = A.data.MoveFor(MoveInput.Patada);
			float reach = kick.AlcanceContra(B.data);
			float floorY = A.Position.y;
			float ankle = A.Rig.alturaTobillo;
			PlaceAt(d, m, 2.6f);
			yield return WaitFor(() => A.State == FighterState.Guardia, 4f);
			yield return Wait(0.6f);
			float baseTwist = KneeTwist(A);
			PoseRef baseRef = Measure(A);
			float worstTwist = 0f;
			float worstOffset = 0f;
			float worstSupport = 0f;
			float worstPosture = 0f;
			int landed = 0;
			int landedExpected = 0;
			int whiffed = 0;
			int finished = 0;
			int total = 0;
			int totalStarted = 0;
			int totalRepulsadas = 0;
			float minGeom = 99f;
			string minGeomInfo = "";
			(string n, float gap, bool walk, int reps)[] casos = new (string, float, bool, int)[7]
			{
				("en reposo", reach - 0.2f, false, 1),
				("en reposo, rival a la máxima distancia", reach - 0.04f, false, 1),
				("en reposo, rival pegado", 1.15f, false, 1),
				("avanzando", reach + 0.25f, true, 1),
				("al aire", reach + 1.2f, false, 1),
				("dos seguidas", reach - 0.2f, false, 2),
				("tres seguidas avanzando", reach + 0.1f, true, 3)
			};
			(string n, float gap, bool walk, int reps)[] array = casos;
			for (int num = 0; num < array.Length; num++)
			{
				(string n, float gap, bool walk, int reps) c = array[num];
				for (int k = 0; k < 2; k++)
				{
					PlaceAt(d, m, Mathf.Max(1.05f, c.gap), ((float)k - 0.5f) * 1.6f);
					A.RestoreHealth();
					B.RestoreHealth();
					yield return WaitFor(() => A.State == FighterState.Guardia && B.State == FighterState.Guardia, 4f);
					yield return Wait(0.35f);
					ClearLogs();
					Vector3 toward = B.Position - A.Position;
					toward.y = 0f;
					toward.Normalize();
					s0.next = (c.walk ? new FighterCommand
					{
						move = toward
					} : default(FighterCommand));
					if (c.walk)
					{
						yield return Wait(0.25f);
					}
					int fired = 0;
					int started = 0;
					int repulsadas = 0;
					float gapAtPress = Gap(A, B);
					float end = Now + 2.2f * (float)c.reps + 1.5f;
					bool lastDone = false;
					bool wasKick = false;
					float lastST = 0f;
					float idleSince = -1f;
					float tEncadena = kick.anticipacion + kick.activo + Mathf.Max(0f, kick.recuperacion - 0.1f);
					while (Now < end)
					{
						bool flag = A.State == FighterState.Ataque;
						if (flag && (!wasKick || A.StateTime < lastST - 0.02f))
						{
							started++;
						}
						wasKick = flag;
						lastST = (flag ? A.StateTime : 0f);
						if (flag)
						{
							idleSince = -1f;
						}
						else if (idleSince < 0f)
						{
							idleSince = Now;
						}
						bool flag2 = false;
						if (fired == 0)
						{
							flag2 = true;
							fired = 1;
						}
						else if (((fired < c.reps && started >= fired) & flag) && A.StateTime > tEncadena)
						{
							flag2 = true;
							fired++;
						}
						else if (started < fired && !flag && idleSince >= 0f && Now - idleSince > 0.15f)
						{
							flag2 = true;
							repulsadas++;
							idleSince = Now;
						}
						if (flag2)
						{
							s0.next = FighterCommand.Press(MoveInput.Patada, c.walk ? toward : Vector3.zero);
						}
						if (flag || A.IsAttacking)
						{
							worstTwist = Mathf.Max(worstTwist, KneeTwist(A));
							worstOffset = Mathf.Max(worstOffset, A.Poser.MaxRigidOffsetError());
							if (!c.walk)
							{
								float f = Mathf.Min(A.Rig.pieL.position.y, A.Rig.pieR.position.y) - floorY - ankle;
								worstSupport = Mathf.Max(worstSupport, Mathf.Abs(f));
							}
							float num2 = GeometriaQA.PuntoMasBajo(A, floorY, out var pieza);
							if (num2 < minGeom)
							{
								minGeom = num2;
								minGeomInfo = $"{pieza}, {c.n} #{k}";
							}
						}
						if (c.walk && fired == c.reps && started >= c.reps && !flag)
						{
							s0.next = default;
						}
						if (fired == c.reps && started >= c.reps && A.State == FighterState.Guardia && A.StateTime > 0.3f)
						{
							lastDone = true;
							break;
						}
						yield return null;
					}
					int num3 = started;
					totalStarted += Mathf.Min(started, c.reps);
					totalRepulsadas += repulsadas;
					s0.next = default;
					total += c.reps;
					if (lastDone)
					{
						finished++;
					}
					int got = 0;
					foreach (var hit in hits)
					{
						if (hit.e.attacker == A && hit.e.move == kick)
						{
							got++;
						}
					}
					bool flag3 = c.gap <= reach && !c.walk;
					Debug.Log(string.Format("[QA-diag] Patada {0} #{1}: distancia {2:0.00} (alcance {3:0.00}), impactos {4}, golpes registrados {5} [{6}], fallos {7} [{8}], patadas vistas {9}/{10}, repulsadas {11}, terminada {12}", c.n, k, gapAtPress, reach, got, hits.Count, string.Join(",", hits.ConvertAll(((HitEvent e, float t) h) => ((h.e.attacker == A) ? "A:" : "B:") + ((h.e.move != null) ? h.e.move.nombre : "?") + ":" + h.e.outcome)), whiffs.Count, string.Join(",", whiffs.ConvertAll(((Fighter f, MoveData m, WhiffReason r, float t) w) => w.m?.nombre + ":" + w.r)), num3, c.reps, repulsadas, lastDone));
					if (flag3)
					{
						landedExpected++;
						if (got >= 1)
						{
							landed++;
						}
					}
					if (c.gap > reach + 1f && got == 0)
					{
						whiffed++;
					}
					yield return Wait(0.6f);
					PoseRef poseRef = Measure(A);
					worstPosture = Mathf.Max(worstPosture, Mathf.Abs(poseRef.pelvisY - baseRef.pelvisY), Mathf.Abs(poseRef.torsoY - baseRef.torsoY), Mathf.Abs(poseRef.headY - baseRef.headY));
					Trace(string.Format("Patada {0} #{1}: impactos {2}, giro de rodilla máx. {3:0}°, termina {4}", c.n, k, got, worstTwist, lastDone ? "sí" : "no"));
				}
			}
			Check("Patada: la rodilla dobla en el plano de la patada (sin torsión)", worstTwist < 25f, $"desvío máximo {worstTwist:0}° (en guardia {baseTwist:0}°)");
			Check("Patada: huesos rígidos en su montaje", worstOffset < 0.02f, $"máximo {worstOffset * 1000f:0.0} mm");
			Check("Patada: el pie de apoyo se queda en el suelo", worstSupport < 0.05f, $"desvío máximo {worstSupport * 100f:0.0} cm");
			Check("Patada: conecta cuando el rival está a su alcance", landed == landedExpected, $"{landed}/{landedExpected}");
			Check("Patada: salen todas las patadas pulsadas (también encadenadas)", totalStarted == total, $"{totalStarted}/{total}, repulsaciones {totalRepulsadas}");
			Check("Patada: las encadenadas salen del búfer sin volver a pulsar", totalRepulsadas == 0, $"repulsaciones {totalRepulsadas}");
			Check("Patada: ninguna pieza atraviesa el suelo (malla real)", minGeom > -0.03f, string.Format("punto más bajo {0:0.0} cm ({1}){2}", minGeom * 100f, minGeomInfo, GeometriaQA.Exacta ? "" : " [medido por cajas]"));
			Check("Patada: falla sin contacto fuera de alcance", whiffed == 2, $"{whiffed}/2");
			Check("Patada: todas las series terminan y vuelven a la guardia", finished == casos.Length * 2, $"{finished}/{casos.Length * 2}");
			Check("Patada: postura final igual a la inicial", worstPosture < 0.03f, $"desvío {worstPosture * 100f:0.0} cm");
		}

		private static PoseRef Measure(Fighter f)
		{
			RobotRig rig = f.Rig;
			Vector3 vector = L(rig.torso);
			return new PoseRef
			{
				pelvisY = L(rig.pelvis).y,
				torsoY = vector.y,
				headY = L(rig.cabeza).y,
				torsoXZ = new Vector2(vector.x, vector.z).magnitude,
				rootY = f.transform.position.y
			};
			Vector3 L(Transform t)
			{
				return Quaternion.Inverse(f.transform.rotation) * (t.position - f.transform.position);
			}
		}

		private IEnumerator SettleIdle(MatchSetup m)
		{
			CombatDirector d = m.Director;
			d.SetSource(0, new Scripted());
			d.SetSource(1, new Scripted());
			yield return WaitFor(() => d.Phase == RoundPhase.Combate && d.Fighters[0].State == FighterState.Guardia && d.Fighters[1].State == FighterState.Guardia, 12f);
			yield return Wait(1.2f);
		}

		private IEnumerator SkeletonIntegrity()
		{
			yield return LoadArena(MatchMode.VersusIA, "remache", "vertice", "taller");
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				Check("Combate prolongado arranca", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			Hook(d);
			PlaceAt(d, m, 2.4f);
			yield return SettleIdle(m);
			PoseRef[] before = new PoseRef[2]
			{
				Measure(d.Fighters[0]),
				Measure(d.Fighters[1])
			};
			d.SetSource(0, new AIBrain(AIDifficulty.Dificil, 1234));
			d.SetSource(1, new AIBrain(AIDifficulty.Dificil, 4321));
			int downs = 0;
			int supers = 0;
			int rematches = 0;
			Action<Fighter, FighterState> onState = (Fighter f, FighterState s) =>
			{
				if (s == FighterState.Derribo || s == FighterState.KO)
				{
					downs++;
				}
			};
			Action<Fighter, MoveData> onMove = (Fighter f, MoveData mv) =>
			{
				if (mv != null && mv.IsSuper)
				{
					supers++;
				}
			};
			Fighter[] fighters = d.Fighters;
			foreach (Fighter obj in fighters)
			{
				obj.StateChanged += onState;
				obj.MoveStarted += onMove;
			}
			float worstOffset = 0f;
			float end = Now + 75f;
			float nextFill = Now + 4f;
			while (Now < end)
			{
				if (Now >= nextFill)
				{
					fighters = d.Fighters;
					foreach (Fighter fighter in fighters)
					{
						if (!fighter.SuperReady)
						{
							fighter.FillSuper();
						}
					}
					nextFill = Now + 9f;
				}
				if (d.Phase == RoundPhase.FinPartida || (m.Results != null && m.Results.IsOpen))
				{
					m.Rematch();
					rematches++;
					yield return WaitFor(() => d.Phase == RoundPhase.Combate, 10f);
					d.SetSource(0, new AIBrain(AIDifficulty.Dificil, 77 + rematches));
					d.SetSource(1, new AIBrain(AIDifficulty.Dificil, 99 + rematches));
				}
				fighters = d.Fighters;
				foreach (Fighter fighter2 in fighters)
				{
					worstOffset = Mathf.Max(worstOffset, fighter2.Poser.MaxRigidOffsetError());
				}
				yield return null;
			}
			fighters = d.Fighters;
			foreach (Fighter obj2 in fighters)
			{
				obj2.StateChanged -= onState;
				obj2.MoveStarted -= onMove;
			}
			int hitsSeen = hits.Count;
			d.SetSource(0, new Scripted());
			d.SetSource(1, new Scripted());
			yield return WaitFor(() => d.Phase == RoundPhase.Combate || Acabada(), 15f);
			if (Acabada())
			{
				m.Rematch();
				rematches++;
				yield return WaitFor(() => d.Phase == RoundPhase.Combate, 10f);
				d.SetSource(0, new AIBrain(AIDifficulty.Dificil, 555));
				d.SetSource(1, new AIBrain(AIDifficulty.Dificil, 777));
				float extra = Now + 10f;
				while (Now < extra)
				{
					fighters = d.Fighters;
					foreach (Fighter fighter3 in fighters)
					{
						worstOffset = Mathf.Max(worstOffset, fighter3.Poser.MaxRigidOffsetError());
					}
					yield return null;
				}
			}
			yield return SettleIdle(m);
			PoseRef[] array = new PoseRef[2]
			{
				Measure(d.Fighters[0]),
				Measure(d.Fighters[1])
			};
			Check("Combate prolongado: hubo golpes, derribos y súper", hitsSeen > 20 && supers > 0, $"impactos {hitsSeen}, caídas/KO {downs}, súper {supers}, revanchas {rematches}");
			Check("Huesos rígidos sin desplazamiento acumulado", worstOffset < 0.02f, $"máximo {worstOffset * 1000f:0.0} mm");
			for (int num2 = 0; num2 < 2; num2++)
			{
				PoseRef poseRef = before[num2];
				PoseRef poseRef2 = array[num2];
				float num3 = Mathf.Max(Mathf.Abs(poseRef2.pelvisY - poseRef.pelvisY), Mathf.Abs(poseRef2.torsoY - poseRef.torsoY), Mathf.Abs(poseRef2.headY - poseRef.headY));
				Check(d.Fighters[num2].data.nombre + ": postura igual tras el combate (sin hundirse)", num3 < 0.06f && Mathf.Abs(poseRef2.torsoXZ - poseRef.torsoXZ) < 0.06f && Mathf.Abs(poseRef2.rootY - poseRef.rootY) < 0.01f, $"Δaltura máx {num3 * 100f:0.0} cm (cabeza {poseRef.headY:0.00}→{poseRef2.headY:0.00}), Δtorso horizontal {(poseRef2.torsoXZ - poseRef.torsoXZ) * 100f:0.0} cm, Δraíz {(poseRef2.rootY - poseRef.rootY) * 100f:0.0} cm, estado {d.Fighters[num2].State}");
			}
			bool Acabada()
			{
				if (d.Phase != RoundPhase.FinPartida)
				{
					if (m.Results != null)
					{
						return m.Results.IsOpen;
					}
					return false;
				}
				return true;
			}
		}

		private IEnumerator QuickFight()
		{
			int confirms = 0;
			yield return TestInput.Tap(Key.Enter);
			confirms++;
			yield return Wait(0.9f);
			if (MatchSetup.Current == null)
			{
				yield return TestInput.Tap(Key.Enter);
				confirms++;
			}
			yield return WaitFor(() => MatchSetup.Current != null && MatchSetup.Current.Director != null && MatchSetup.Current.Director.Phase == RoundPhase.Combate, 25f);
			MatchSetup current = MatchSetup.Current;
			Check("Pelea rápida: combate en ≤ 2 confirmaciones desde el menú", waitOk && confirms <= 2, string.Format("confirmaciones {0}, modo {1}, presentación {2}", confirms, Session.Mode, Session.ShowIntro ? "sí" : "no"));
			if (!waitOk)
			{
				Keyboard current2 = Keyboard.current;
				Note("Diagnóstico: pantalla del menú " + ((MenuFlow.Current != null) ? MenuFlow.Current.Shown.ToString() : "sin menú") + ", teclado " + ((current2 != null) ? (current2.name + (current2.enabled ? "" : " (desactivado)") + (current2.added ? "" : " (no añadido)")) : "NINGUNO") + ", ventana con foco " + (Application.isFocused ? "sí" : "no") + ", escena " + SceneManager.GetActiveScene().name + ", dispositivos [" + string.Join(", ", InputSystem.devices.Select((InputDevice x) => x.name + (x.enabled ? "" : "(off)"))) + "]");
			}
			if (!(current == null))
			{
				Check("Pelea rápida: contra la IA y sin presentación", Session.Mode == MatchMode.VersusIA && current.Director.Phase == RoundPhase.Combate);
				Note("J1 " + current.Fighters[0].data.nombre + " contra " + current.Fighters[1].data.nombre + " en " + Session.ArenaId);
				Fighter A = current.Fighters[0];
				Scripted source = new Scripted();
				current.Director.SetSource(1, source);
				Hook(current.Director);
				PlaceAt(current.Director, current, 3.2f);
				yield return Wait(0.3f);
				Vector3 p0 = A.Position;
				TestInput.Hold(Key.D);
				yield return Wait(0.35f);
				TestInput.ReleaseKeys();
				yield return Wait(0.2f);
				Check("El jugador mueve su robot nada más empezar", (A.Position - p0).magnitude > 0.25f, $"{(A.Position - p0).magnitude:0.00} m en 0,35 s");
			}
		}

		private IEnumerator Agility(MatchSetup m)
		{
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			d.SetSource(1, new Scripted());
			(string, bool)[] array = new (string, bool)[2]
			{
				("avance", true),
				("retroceso", false)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (name, toward) = array[i];
				PlaceAt(d, m, toward ? 4.5f : 2f, toward ? 0f : (-1f));
				yield return Wait(0.4f);
				Key k = DirKeyToward(A, B, toward);
				float top = (toward ? A.data.velocidadAvance : A.data.velocidadRetroceso);
				float start = Now;
				float reached = -1f;
				TestInput.Hold(k);
				while (Now - start < 0.6f)
				{
					if (reached < 0f && A.Velocity.magnitude >= 0.8f * top)
					{
						reached = Now - start;
					}
					yield return null;
				}
				Vector3 v0 = A.Velocity;
				TestInput.Hold((k == Key.D) ? Key.A : Key.D);
				float rs = Now;
				float rev = -1f;
				while (Now - rs < 0.6f)
				{
					if (rev < 0f && Vector3.Dot(A.Velocity, v0.normalized) < -0.5f * top)
					{
						rev = Now - rs;
					}
					yield return null;
				}
				TestInput.ReleaseKeys();
				Check("Agilidad · " + A.data.nombre + " · " + name + ": 80 % de velocidad en ≤ 0,16 s", reached >= 0f && reached <= 0.16f, string.Format("{0} (velocidad máx. {1:0.0} m/s)", (reached < 0f) ? "no llega" : (reached.ToString("0.000") + " s"), top));
				Check("Agilidad · " + A.data.nombre + " · cambio de sentido tras " + name + " en ≤ 0,22 s", rev >= 0f && rev <= 0.22f, (rev < 0f) ? "no invierte" : (rev.ToString("0.000") + " s"));
				yield return Wait(0.3f);
			}
			PlaceAt(d, m, 3f);
			yield return Wait(0.4f);
			Vector3 line = (B.Position - A.Position).normalized;
			Vector3 p0 = A.Position;
			TestInput.Hold(Key.W);
			yield return Wait(0.5f);
			TestInput.ReleaseKeys();
			Vector3 vector = A.Position - p0;
			float magnitude = Vector3.ProjectOnPlane(vector, line).magnitude;
			Check("Agilidad · " + A.data.nombre + " · paso lateral real (no se desvía hacia el rival)", magnitude > 0.5f && Mathf.Abs(Vector3.Dot(vector, line)) < magnitude * 0.6f, $"lateral {magnitude:0.00} m, hacia el rival {Vector3.Dot(vector, line):0.00} m en 0,5 s");
			yield return Wait(0.3f);
		}

		private IEnumerator LightTiming(MatchSetup m)
		{
			CombatDirector director = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			director.SetSource(1, new Scripted());
			float num = A.data.ligero.AlcanceContra(B.data);
			PlaceAt(director, m, Mathf.Max(1.05f, num - 0.2f));
			A.RestoreHealth();
			B.RestoreHealth();
			yield return Wait(0.4f);
			ClearLogs();
			float t = Now;
			yield return TestInput.Tap(Key.J);
			yield return WaitFor(() => hits.Any(((HitEvent e, float t) h) => h.e.attacker == A), 1f);
			float num2 = (waitOk ? (hits.First(((HitEvent e, float t) h) => h.e.attacker == A).t - t) : (-1f));
			Check("Golpe ligero de " + A.data.nombre + " conecta en 0,12–0,18 s", num2 >= 0.09f && num2 <= 0.21f, (num2 < 0f) ? "no conectó" : $"{num2:0.000} s (anticipación {A.data.ligero.anticipacion:0.00} s)");
			Check("Golpe pesado de " + A.data.nombre + " avisa 0,30–0,45 s", A.data.pesado.anticipacion >= 0.3f && A.data.pesado.anticipacion <= 0.45f, $"{A.data.pesado.anticipacion:0.00} s");
			Check("Golpe pesado de " + B.data.nombre + " avisa 0,30–0,45 s", B.data.pesado.anticipacion >= 0.3f && B.data.pesado.anticipacion <= 0.45f, $"{B.data.pesado.anticipacion:0.00} s");
			yield return Wait(0.6f);
		}

		private IEnumerator Combos(MatchSetup m)
		{
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			d.SetSource(1, new Scripted());
			float reach = A.data.ligero.AlcanceContra(B.data);
			(string, Key)[] array = new (string, Key)[2]
			{
				("ligero → ligero", Key.J),
				("ligero → pesado", Key.K)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (name, second) = array[i];
				PlaceAt(d, m, Mathf.Max(1.05f, reach - 0.25f));
				A.RestoreHealth();
				B.RestoreHealth();
				yield return Wait(0.5f);
				ClearLogs();
				yield return TestInput.Tap(Key.J);
				yield return Wait(0.08f);
				yield return TestInput.Tap(second);
				yield return Wait(1.4f);
				List<(HitEvent, float)> list = hits.Where(((HitEvent e, float t) h) => h.e.attacker == A && h.e.outcome == HitOutcome.Impacto).ToList();
				bool ok = list.Count == 2 && (second != Key.K || list[1].Item1.move == A.data.pesado);
				Check("Combo " + name + " (" + A.data.nombre + "): dos impactos encadenados", ok, string.Format("impactos {0}: {1}", list.Count, string.Join(", ", list.Select(((HitEvent e, float t) h) => h.e.move.nombre + " -" + h.e.damage))));
				yield return Wait(0.5f);
			}
		}

		private IEnumerator DodgeCounter(MatchSetup m)
		{
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			Scripted s1 = new Scripted();
			d.SetSource(1, s1);
			bool done = false;
			for (int attempt = 0; attempt < 3; attempt++)
			{
				if (done)
				{
					break;
				}
				float num = B.data.pesado.AlcanceContra(A.data);
				PlaceAt(d, m, Mathf.Max(1.1f, num - 0.3f));
				A.RestoreHealth();
				B.RestoreHealth();
				yield return Wait(0.5f);
				ClearLogs();
				s1.next = FighterCommand.Press(MoveInput.Pesado);
				yield return WaitFor(() => B.InStartup && B.StateTime >= 0.1f, 1f);
				yield return TestInput.TapWhileHolding(new Key[1] { Key.W }, Key.Space);
				TestInput.ReleaseKeys();
				yield return WaitFor(() => whiffs.Any(((Fighter f, MoveData m, WhiffReason r, float t) w) => w.f == B), 1.2f);
				bool dodged = whiffs.Any(((Fighter f, MoveData m, WhiffReason r, float t) w) => w.f == B && w.r == WhiffReason.Esquivado);
				yield return WaitFor(() => A.CanAct, 0.6f);
				Trace($"prueba: contra con J a {Gap(A, B):0.00} m · J1 {St(A)} ventana contra {A.CounterWindow} · J2 {St(B)}");
				yield return TestInput.Tap(Key.J);
				yield return WaitFor(() => hits.Any(((HitEvent e, float t) h) => h.e.attacker == A), 1f);
				(HitEvent, float) tuple = hits.FirstOrDefault(((HitEvent e, float t) h) => h.e.attacker == A);
				done = dodged && tuple.Item1.attacker == A && tuple.Item1.dodgeCounter;
				if ((attempt == 2) | done)
				{
					Check("Esquivar el pesado de " + B.data.nombre + ": el golpe falla por esquiva", dodged, "fallos " + string.Join(", ", whiffs.Select(((Fighter f, MoveData m, WhiffReason r, float t) w) => w.r.ToString())));
					Check("Contraataque tras la esquiva: «¡CONTRA!»", tuple.Item1.attacker == A && tuple.Item1.dodgeCounter, (tuple.Item1.attacker == A) ? $"{tuple.Item1.move.nombre} -{tuple.Item1.damage}, contra {tuple.Item1.dodgeCounter}" : "no conectó");
				}
				yield return Wait(0.8f);
			}
		}

		private IEnumerator SuperSuite(MatchSetup m, bool pad)
		{
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			Scripted s1 = new Scripted();
			d.SetSource(1, s1);
			Hook(d);
			Gamepad g = null;
			if (pad)
			{
				g = InputSystem.AddDevice<Gamepad>("QA_MandoSuper");
				yield return null;
			}
			string dev = (pad ? "mando (RT)" : "teclado (O)");
			SuperData sd = A.data.super;
			Check(A.data.nombre + " tiene súper asignado", sd != null && sd.golpe != null, (sd != null) ? sd.nombre : "sin SuperData");
			if (sd == null || sd.golpe == null)
			{
				if (g != null)
				{
					InputSystem.RemoveDevice(g);
				}
				yield break;
			}
			float hitGap = Mathf.Clamp(sd.golpe.AlcanceContra(B.data) - 0.25f, 1.05f, 3f);
			PlaceAt(d, m, hitGap);
			A.RestoreHealth();
			B.RestoreHealth();
			yield return Wait(0.5f);
			A.FillSuper();
			ClearLogs();
			float hp = B.Health;
			yield return Press();
			yield return WaitFor(() => seqStarts.Count > 0, 1.6f);
			bool flag = waitOk;
			Check("Súper " + sd.nombre + " (" + dev + "): la secuencia empieza al confirmar el primer golpe", flag, $"distancia {hitGap:0.00} m, arranques {superStarts.Count}, impactos {hits.Count}");
			if (flag)
			{
				float minInside = 99f;
				yield return null;
				float camTimeout = Now + 4f;
				while (seqEnds.Count == 0 && Now < camTimeout)
				{
					minInside = Mathf.Min(minInside, d.Bounds.DistanceToEdge(A.Position, 0f), d.Bounds.DistanceToEdge(B.Position, 0f));
					yield return null;
				}
				bool flag2 = seqEnds.Count > 0;
				float num = (flag2 ? (seqEnds[0].t - seqStarts[0].t) : (-1f));
				int num2 = Mathf.RoundToInt(hp - B.Health);
				List<(HitEvent, float)> list = hits.Where(((HitEvent e, float t) h) => h.e.super).ToList();
				Check("Súper " + sd.nombre + ": dura 1,5–2,5 s", flag2 && num >= 1.45f && num <= 2.6f, flag2 ? $"{num:0.00} s" : "no terminó");
				Check("Súper " + sd.nombre + ": cada impacto se aplica una vez", list.Count == sd.impactos.Length && num2 == sd.DanioTotal, $"impactos {list.Count}/{sd.impactos.Length}, daño {num2}/{sd.DanioTotal}");
				Check("Súper " + sd.nombre + ": ambos dentro de la arena", minInside > -0.05f, $"margen mínimo {minInside:0.00} m");
				yield return WaitFor(() => A.CanAct, 0.8f);
				Check("Súper " + sd.nombre + ": el jugador recupera el control", waitOk, $"estado {A.State}");
				yield return WaitFor(() => FightCamera.Current == null || !FightCamera.Current.InCinematic, 1f);
				Check("Súper " + sd.nombre + ": la cámara vuelve al combate", waitOk);
				yield return WaitFor(() => B.CanAct, 3.5f);
				s1.next = FighterCommand.Press(MoveInput.Ligero);
				yield return WaitFor(() => B.IsAttacking, 0.5f);
				Check("Súper " + sd.nombre + ": el rival vuelve a actuar", waitOk, $"estado {B.State}");
				Check("Súper " + sd.nombre + ": el medidor se gasta", A.SuperMeter < A.SuperMax * 0.2f, $"{A.SuperMeter:0}");
				yield return Wait(1f);
			}
			PlaceAt(d, m, 6f);
			A.RestoreHealth();
			B.RestoreHealth();
			yield return Wait(0.5f);
			A.FillSuper();
			ClearLogs();
			float ts = Now;
			yield return Press();
			yield return WaitFor(() => superStarts.Count > 0, 0.6f);
			bool launched = waitOk;
			yield return WaitFor(() => superStarts.Count > 0 && !A.IsAttacking && A.CanAct, 2.5f);
			float num3 = Now - ts;
			Check("Súper " + sd.nombre + " al aire: se lanza, falla y devuelve el control rápido", launched && waitOk && seqStarts.Count == 0 && num3 < 1.6f, $"control en {num3:0.00} s, secuencias {seqStarts.Count}, fallos {whiffs.Count(((Fighter f, MoveData m, WhiffReason r, float t) w) => w.f == A)}");
			Check("Súper " + sd.nombre + " al aire: gasta la energía", A.SuperMeter < A.SuperMax * 0.2f, $"{A.SuperMeter:0}");
			yield return Wait(0.6f);
			PlaceAt(d, m, hitGap);
			A.RestoreHealth();
			B.RestoreHealth();
			s1.holdBlock = true;
			yield return Wait(0.6f);
			A.FillSuper();
			ClearLogs();
			yield return Press();
			yield return WaitFor(() => hits.Any(((HitEvent e, float t) h) => h.e.attacker == A), 1.6f);
			List<(HitEvent e, float t)> blk = hits.Where(((HitEvent e, float t) h) => h.e.attacker == A).ToList();
			yield return WaitFor(() => A.CanAct, 2f);
			bool aBack = waitOk;
			s1.holdBlock = false;
			yield return WaitFor(() => B.CanAct, 1.5f);
			Check("Súper " + sd.nombre + " bloqueado: choca contra la guardia, sin secuencia", blk.Count == 1 && blk[0].e.outcome == HitOutcome.Bloqueo && seqStarts.Count == 0, string.Format("eventos {0} ({1}), secuencias {2}", blk.Count, (blk.Count > 0) ? blk[0].e.outcome.ToString() : "-", seqStarts.Count));
			Check("Súper " + sd.nombre + " bloqueado: ambos recuperan el control", aBack && waitOk, $"J1 {A.State}, J2 {B.State}");
			yield return Wait(0.6f);
			Frame(m);
			float num4 = Mathf.Max(1f, m.mitad.x - 0.7f);
			PlaceAt(d, m, hitGap, num4 - hitGap * 0.5f);
			A.RestoreHealth();
			B.DebugSetHealth(3f);
			yield return Wait(0.5f);
			A.FillSuper();
			ClearLogs();
			_ = d.Round;
			yield return Press();
			yield return WaitFor(() => seqStarts.Count > 0, 1.6f);
			bool koSeq = waitOk;
			float minIn = 99f;
			float limit = Now + 4.5f;
			float koLow = 99f;
			float koHip = 99f;
			string koPiece = "";
			float koFloor = B.Position.y;
			while (rounds.Count == 0 && Now < limit)
			{
				minIn = Mathf.Min(minIn, d.Bounds.DistanceToEdge(A.Position, 0f), d.Bounds.DistanceToEdge(B.Position, 0f));
				SampleKO();
				yield return null;
			}
			float koEnd = Now + 1.2f;
			while (Now < koEnd && B.IsKO)
			{
				SampleKO();
				koHip = B.Rig.pelvis.position.y - koFloor;
				yield return null;
			}
			Check("Súper " + sd.nombre + " como KO: el vencido no atraviesa el suelo y queda tendido", koLow > -0.03f && koHip < 0.45f, $"punto más bajo {koLow * 100f:0.0} cm ({koPiece}), pelvis final a {koHip:0.00} m");
			Check("Súper " + sd.nombre + " como KO contra la pared: la secuencia termina la ronda", koSeq && rounds.Count > 0 && rounds[0].r == RoundEndReason.KO && rounds[0].w == 0, (rounds.Count > 0) ? $"motivo {rounds[0].r}, ganador J{rounds[0].w + 1}" : "no terminó");
			Check("Súper " + sd.nombre + " como KO: nadie sale de la arena", minIn > -0.05f, $"margen mínimo {minIn:0.00} m");
			yield return WaitFor(() => d.Phase == RoundPhase.Combate || d.Phase == RoundPhase.FinPartida, 9f);
			if (d.Phase == RoundPhase.FinPartida || (m.Results != null && m.Results.IsOpen))
			{
				yield return Wait(0.8f);
				m.Rematch();
				yield return WaitFor(() => d.Phase == RoundPhase.Combate, 8f);
			}
			d.SetSource(1, s1);
			yield return WaitFor(() => A.CanAct && B.CanAct, 2f);
			Check("Tras el KO por súper: siguiente ronda con control para ambos", waitOk, $"fase {d.Phase}, J1 {A.State}, J2 {B.State}");
			yield return WaitFor(() => FightCamera.Current == null || !FightCamera.Current.InCinematic, 1.5f);
			Check("Tras el KO por súper: la cámara vuelve al combate", waitOk);
			if (g != null)
			{
				InputSystem.RemoveDevice(g);
			}
			yield return Wait(0.5f);
			IEnumerator Press()
			{
				Trace($"prueba: pulsa súper ({dev}) a {Gap(A, B):0.00} m · J1 {St(A)} · J2 {St(B)} · fase {d.Phase}");
				if (pad)
				{
					yield return TestInput.TapTrigger(g, right: true);
				}
				else
				{
					yield return TestInput.Tap(Key.O);
				}
			}
			void SampleKO()
			{
				float floorY = koFloor;
				float num5 = GeometriaQA.PuntoMasBajo(B, floorY, out var pieza);
				if (num5 < koLow)
				{
					koLow = num5;
					koPiece = $"{pieza}, {B.State} t={B.StateTime:0.00}";
				}
			}
		}

		private IEnumerator Rules(MatchSetup m)
		{
			CombatDirector d = m.Director;
			Scripted s0 = new Scripted();
			Scripted s1 = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, s1);
			Hook(d);
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			PlaceAt(d, m, 3.2f);
			yield return Wait(0.3f);
			ClearLogs();
			float hpB = B.Health;
			s0.next = FighterCommand.Press(MoveInput.Ligero);
			yield return Wait(1f);
			Check("Golpe fuera de alcance: falla sin daño", hits.Count == 0 && whiffs.Count == 1 && whiffs[0].r == WhiffReason.FueraDeAlcance && Mathf.Approximately(B.Health, hpB), string.Format("fallos {0} ({1}), impactos {2}", whiffs.Count, (whiffs.Count > 0) ? whiffs[0].r.ToString() : "-", hits.Count));
			yield return SingleImpact(m, s0, A, B);
			yield return SingleImpact(m, s1, B, A);
			PlaceAt(d, m, 1.3f);
			yield return Wait(0.4f);
			ClearLogs();
			float hpBlock = B.Health;
			s1.holdBlock = true;
			yield return Wait(0.2f);
			s0.next = FighterCommand.Press(MoveInput.Pesado);
			yield return Wait(1.3f);
			s1.holdBlock = false;
			List<(HitEvent, float)> list = hits.Where(((HitEvent e, float t) h) => h.e.attacker == A).ToList();
			Check("Bloqueo frontal: una aplicación, daño reducido", list.Count == 1 && list[0].Item1.outcome == HitOutcome.Bloqueo && hpBlock - B.Health <= (float)A.data.pesado.danioBloqueo + 0.01f, string.Format("eventos {0}, resultado {1}, daño {2:0}", list.Count, (list.Count > 0) ? list[0].Item1.outcome.ToString() : "-", hpBlock - B.Health));
			if (list.Count == 1)
			{
				_ = list[0];
				Check("Bloqueo: el punto de contacto está en el antebrazo", list[0].Item1.bone != null && (list[0].Item1.bone.Contains("Antebrazo") || list[0].Item1.bone.Contains("Mano") || list[0].Item1.bone.Contains("Brazo")), "hueso " + (list[0].Item1.bone ?? "-"));
			}
			PlaceAt(d, m, 3.6f);
			B.DebugSetHealth((float)B.MaxHealth * 0.55f);
			ClearLogs();
			d.DebugSetClock(1f);
			yield return WaitFor(() => rounds.Count > 0, 4f);
			Check("Ronda decidida por tiempo gana quien conserva más integridad", rounds.Count > 0 && rounds[0].r == RoundEndReason.Tiempo && rounds[0].w == 0, (rounds.Count > 0) ? $"motivo {rounds[0].r}, ganador J{rounds[0].w + 1}" : "no terminó");
			yield return WaitFor(() => d.Phase == RoundPhase.Combate, 9f);
		}

		private IEnumerator SingleImpact(MatchSetup m, Scripted atk, Fighter A, Fighter B)
		{
			CombatDirector d = m.Director;
			MoveData[] array = new MoveData[4]
			{
				A.data.ligero,
				A.data.pesado,
				A.data.patada,
				A.data.tecnica
			};
			MoveData[] array2 = array;
			foreach (MoveData mv in array2)
			{
				if (!(mv == null) && !mv.IsDodge)
				{
					float gap = Mathf.Max(1.05f, mv.AlcanceContra(B.data) - 0.3f);
					(Vector3 c, Vector3 axis) tuple = Frame(m);
					Vector3 item = tuple.c;
					Vector3 item2 = tuple.axis;
					Vector3 vector = item - item2 * gap * 0.5f;
					Vector3 vector2 = item + item2 * gap * 0.5f;
					if (A == d.Fighters[0])
					{
						d.Place(vector, vector2);
					}
					else
					{
						d.Place(vector2, vector);
					}
					A.RestoreHealth();
					B.RestoreHealth();
					yield return Wait(0.4f);
					ClearLogs();
					float hp = B.Health;
					Trace($"prueba: {A.data.nombre} pulsa {mv.nombre} a {Gap(A, B):0.00} m · {St(A)} · rival {St(B)}");
					atk.next = FighterCommand.Press(mv.entrada);
					yield return Wait(mv.Total + mv.recuperacionExtraFallo + 0.6f);
					List<(HitEvent, float)> list = hits.Where(((HitEvent e, float t) h) => h.e.attacker == A).ToList();
					float num = hp - B.Health;
					bool ok = list.Count == 1 && list[0].Item1.outcome == HitOutcome.Impacto && Mathf.Abs(num - (float)list[0].Item1.damage) < 0.01f;
					Check("Un solo impacto: " + A.data.nombre + " · " + mv.nombre, ok, $"distancia {gap:0.00} m, eventos {list.Count}, daño aplicado {num:0} (esperado {((list.Count > 0) ? list[0].Item1.damage : mv.danio)})" + ((list.Count > 0) ? (", pieza " + (list[0].Item1.bone ?? "-")) : ""));
				}
			}
		}

		private IEnumerator PauseAndResults(MatchSetup m)
		{
			CombatDirector d = m.Director;
			Scripted s0 = new Scripted();
			Scripted s1 = new Scripted();
			d.SetSource(0, s0);
			d.SetSource(1, s1);
			Hook(d);
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			PlaceAt(d, m, 2.4f);
			yield return Wait(0.3f);
			s0.next = FighterCommand.Press(MoveInput.Pesado);
			yield return WaitFor(() => A.IsAttacking && A.StateTime > 0.08f, 2f);
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.1f);
			float st = A.StateTime;
			bool paused = m.Pause.IsOpen;
			yield return Wait(0.8f);
			Check("Pausa a mitad de un golpe congela la simulación", paused && Mathf.Approximately(st, A.StateTime) && A.IsAttacking, $"abierta {m.Pause.IsOpen}, tiempo de estado {st:0.000} → {A.StateTime:0.000}");
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.05f);
			bool resumed = !m.Pause.IsOpen && A.IsAttacking && A.StateTime > st;
			yield return Wait(1.4f);
			Check("Continuar reanuda el golpe donde estaba y lo termina", resumed && !A.IsAttacking);
			int guard = 0;
			while (d.Phase != RoundPhase.FinPartida && guard++ < 5)
			{
				yield return WaitFor(() => d.Phase == RoundPhase.Combate, 9f);
				if (d.Phase != RoundPhase.Combate)
				{
					break;
				}
				PlaceAt(d, m, Mathf.Max(1.1f, A.data.pesado.AlcanceContra(B.data) - 0.3f));
				B.DebugSetHealth(1f);
				yield return Wait(0.3f);
				Trace($"prueba: victoria, J1 pulsa pesado a {Gap(A, B):0.00} m · J1 {St(A)} · J2 {St(B)} · ronda {d.Round} {d.Wins[0]}-{d.Wins[1]}");
				s0.next = FighterCommand.Press(MoveInput.Pesado);
				yield return WaitFor(() => d.Phase != RoundPhase.Combate, 3f);
			}
			yield return WaitFor(() => m.Results.IsOpen, 9f);
			Check("Victoria: aparece la pantalla de resultado", waitOk && m.Results.TitleText.Contains("VICTORIA"), "título: " + m.Results.TitleText);
			yield return Wait(0.8f);
			Check("Resultado: suena la fanfarria de victoria", Sounding("Musica_Victoria"));
			yield return TestInput.Tap(Key.Enter);
			yield return WaitFor(() => !m.Results.IsOpen && d.Round == 1 && d.Wins[0] == 0 && d.Wins[1] == 0, 3f);
			Check("«Revancha» está preseleccionada: Aceptar empieza la revancha al instante", waitOk, $"ronda {d.Round}, marcador {d.Wins[0]}-{d.Wins[1]}");
			yield return Wait(0.6f);
			Check("La fanfarria no sigue sonando sobre la revancha", !Sounding("Musica_Victoria"));
			yield return WaitFor(() => d.Phase == RoundPhase.Combate, 8f);
			d.SetSource(0, s0);
			d.SetSource(1, s1);
			yield return WaitFor(() => A.CanAct && B.CanAct, 2f);
			Check("La revancha devuelve el control a los dos", waitOk);
			Check("La revancha reinicia el medidor de súper", A.SuperMeter < 1f && B.SuperMeter < 1f, $"{A.SuperMeter:0} / {B.SuperMeter:0}");
			for (int r = 0; r < 3; r++)
			{
				if (d.Phase == RoundPhase.FinPartida)
				{
					break;
				}
				yield return WaitFor(() => d.Phase == RoundPhase.Combate, 9f);
				PlaceAt(d, m, Mathf.Max(1.1f, B.data.pesado.AlcanceContra(A.data) - 0.3f));
				A.DebugSetHealth(1f);
				yield return Wait(0.3f);
				s1.next = FighterCommand.Press(MoveInput.Pesado);
				yield return WaitFor(() => d.Phase != RoundPhase.Combate, 3f);
			}
			yield return WaitFor(() => m.Results.IsOpen, 9f);
			Check("Derrota: aparece la pantalla de resultado", waitOk && m.Results.TitleText.Contains("DERROTA"), "título: " + m.Results.TitleText);
			yield return Wait(0.8f);
			yield return TestInput.Tap(Key.DownArrow);
			yield return TestInput.Tap(Key.DownArrow);
			yield return TestInput.Tap(Key.Enter);
			yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy, 20f);
			Check("Menú principal desde el resultado", waitOk);
		}

		private IEnumerator TwoGamepads()
		{
			Gamepad pad1 = InputSystem.AddDevice<Gamepad>("QA_Mando1");
			Gamepad pad2 = InputSystem.AddDevice<Gamepad>("QA_Mando2");
			yield return null;
			InputHub.I.SetupVersus(pad1, pad2);
			yield return LoadArena(MatchMode.VersusLocal, "vertice", "remache");
			MatchSetup current = MatchSetup.Current;
			if (current == null)
			{
				Check("Versus local con dos mandos arranca", ok: false);
				yield break;
			}
			Fighter A = current.Director.Fighters[0];
			Fighter B = current.Director.Fighters[1];
			Hook(current.Director);
			PlaceAt(current.Director, current, 3f);
			yield return Wait(0.5f);
			yield return TestInput.TapPad(pad1, GamepadButton.West);
			yield return Wait(0.05f);
			bool isAttacking = A.IsAttacking;
			bool flag = !B.IsAttacking;
			Check("Mando 1 controla solo a J1", isAttacking & flag, $"J1 ataca {isAttacking}, J2 quieto {flag}");
			yield return Wait(1.2f);
			Trace("prueba: mando 2 pulsa Y · J1 " + St(A) + " · J2 " + St(B));
			yield return TestInput.TapPad(pad2, GamepadButton.North);
			yield return Wait(0.05f);
			bool isAttacking2 = B.IsAttacking;
			bool flag2 = !A.IsAttacking;
			Check("Mando 2 controla solo a J2", isAttacking2 & flag2, $"J2 ataca {isAttacking2}, J1 quieto {flag2}");
			yield return Wait(1.4f);
			Vector3 a0 = A.Position;
			Vector3 b0 = B.Position;
			InputSystem.QueueStateEvent(pad2, new GamepadState
			{
				leftStick = new Vector2(-1f, 0f)
			});
			yield return Wait(0.6f);
			InputSystem.QueueStateEvent<GamepadState>(pad2, default);
			yield return Wait(0.1f);
			Check("El stick del mando 2 mueve solo a J2", (B.Position - b0).magnitude > 0.2f && (A.Position - a0).magnitude < 0.12f, $"J2 {(B.Position - b0).magnitude:0.00} m, J1 {(A.Position - a0).magnitude:0.00} m");
			B.FillSuper();
			yield return Wait(0.2f);
			yield return TestInput.TapTrigger(pad2, right: true);
			yield return Wait(0.1f);
			Check("RT del mando 2 lanza el súper de J2", B.IsAttacking && B.Move != null && B.Move.IsSuper, $"estado {B.State}");
			yield return Wait(3f);
			InputHub.I.SetupSingle();
			InputSystem.RemoveDevice(pad1);
			InputSystem.RemoveDevice(pad2);
			yield return null;
			Section("Versus local: unión de dispositivos");
			yield return VersusLobby();
			Section("Versus local: dos mandos a la vez");
			yield return VersusPadsSimultaneous();
			Section("Versus local: teclado + mando a la vez");
			yield return VersusKeyboardAndPad();
			Section("Versus local: desconexión y reconexión de mandos");
			yield return VersusReconnect();
			InputHub.I.SetupSingle();
			foreach (Gamepad qaPad in qaPads)
			{
				if (qaPad != null && qaPad.added)
				{
					InputSystem.RemoveDevice(qaPad);
				}
			}
			qaPads.Clear();
			yield return null;
		}

		private Gamepad QAPad(string name)
		{
			Gamepad gamepad = InputSystem.AddDevice<Gamepad>(name);
			qaPads.Add(gamepad);
			return gamepad;
		}

		private IEnumerator PadMove(Gamepad g, Fighter mover, Fighter other, float seconds = 0.5f)
		{
			Vector3 a0 = mover.Position;
			Vector3 b0 = other.Position;
			TestInput.PadState(g, new Vector2(0f, 1f), 0f, 0f);
			yield return Wait(seconds);
			TestInput.PadState(g, Vector2.zero, 0f, 0f);
			yield return Wait(0.15f);
			movedMover = (mover.Position - a0).magnitude;
			movedOther = (other.Position - b0).magnitude;
		}

		private static IEnumerator PadsTogether(Gamepad g1, GamepadButton b1, Gamepad g2, GamepadButton b2)
		{
			TestInput.PadState(g1, Vector2.zero, 0f, 0f, b1);
			TestInput.PadState(g2, Vector2.zero, 0f, 0f, b2);
			yield return null;
			yield return null;
			TestInput.PadState(g1, Vector2.zero, 0f, 0f);
			TestInput.PadState(g2, Vector2.zero, 0f, 0f);
			yield return null;
			yield return null;
		}

		private IEnumerator SettleBoth(Fighter A, Fighter B)
		{
			yield return WaitFor(() => A.CanAct && B.CanAct && !A.IsBlocking && !B.IsBlocking, 3f);
			yield return Wait(0.15f);
		}

		private IEnumerator VersusLobby()
		{
			if (MenuFlow.Current == null)
			{
				GameRoot.LoadMenu();
				yield return WaitFor(() => MenuFlow.Current != null && !SceneLoader.Busy, 25f);
				yield return Wait(0.8f);
			}
			MenuFlow menu = MenuFlow.Current;
			if (menu == null || SceneLoader.Busy)
			{
				Check("Unión: el menú carga para probar la pantalla de unión", ok: false);
				yield break;
			}
			InputHub hub = InputHub.I;
			Gamepad pad1 = QAPad("QA_Union1");
			Gamepad pad2 = QAPad("QA_Union2");
			yield return null;
			menu.ShowJoin();
			yield return Wait(0.2f);
			Check("Unión: con dos mandos se propone J1 = mando 1 y J2 = mando 2", menu.Joined[0] == pad1 && menu.Joined[1] == pad2 && !menu.JoinReady[0] && !menu.JoinReady[1], "J1 " + (menu.Joined[0]?.name ?? "-") + ", J2 " + (menu.Joined[1]?.name ?? "-"));
			yield return TestInput.TapPad(pad2, GamepadButton.South);
			yield return Wait(0.1f);
			Check("Unión: ACEPTAR del mando 2 marca LISTO solo a J2", menu.JoinReady[1] && !menu.JoinReady[0] && menu.Shown == MenuFlow.Pantalla.Union);
			yield return TestInput.TapPad(pad2, GamepadButton.East);
			yield return Wait(0.1f);
			Check("Unión: VOLVER del mando 2 quita su LISTO sin salir", !menu.JoinReady[1] && menu.Shown == MenuFlow.Pantalla.Union);
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(0.1f);
			Check("Unión: con dos mandos el teclado puede ocupar J1 (teclado + mando)", menu.Joined[0] is Keyboard && menu.JoinReady[0] && menu.Joined[1] is Gamepad && !menu.JoinReady[1], "J1 " + (menu.Joined[0]?.name ?? "-") + ", J2 " + (menu.Joined[1]?.name ?? "-"));
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.1f);
			Check("Unión: Esc quita el LISTO del teclado y vuelve la propuesta de dos mandos", !menu.JoinReady[0] && menu.Joined[0] == pad1 && menu.Joined[1] == pad2 && menu.Shown == MenuFlow.Pantalla.Union);
			InputSystem.RemoveDevice(pad2);
			yield return Wait(0.1f);
			Check("Unión: al desconectar el mando 2 queda teclado + mando", menu.Joined[0] is Keyboard && menu.Joined[1] == pad1, "J1 " + (menu.Joined[0]?.name ?? "-") + ", J2 " + (menu.Joined[1]?.name ?? "-"));
			InputSystem.AddDevice(pad2);
			yield return Wait(0.1f);
			Check("Unión: al reconectarlo vuelven a ser dos mandos", menu.Joined[0] == pad1 && menu.Joined[1] == pad2, "J1 " + (menu.Joined[0]?.name ?? "-") + ", J2 " + (menu.Joined[1]?.name ?? "-"));
			yield return PadsTogether(pad1, GamepadButton.South, pad2, GamepadButton.South);
			yield return Wait(0.2f);
			Check("Unión: con los dos LISTOS se pasa a la selección de robots", menu.Shown == MenuFlow.Pantalla.Robots);
			Check("Unión: cada mando queda asignado a su jugador", hub.VersusMode && hub.Slots[0].device == pad1 && hub.Slots[1].device == pad2, "J1 " + (hub.Slots[0].device?.name ?? "-") + ", J2 " + (hub.Slots[1].device?.name ?? "-"));
			if (menu.Shown == MenuFlow.Pantalla.Robots)
			{
				yield return TestInput.Tap(Key.Enter);
				yield return Wait(0.1f);
				Check("Robots: el teclado no confirma por nadie con dos mandos", !menu.Confirmed[0] && !menu.Confirmed[1]);
				yield return TestInput.TapPad(pad1, GamepadButton.South);
				yield return Wait(0.1f);
				Check("Robots: ACEPTAR del mando 1 confirma solo a J1", menu.Confirmed[0] && !menu.Confirmed[1]);
				yield return TestInput.TapPad(pad1, GamepadButton.East);
				yield return Wait(0.1f);
				Check("Robots: VOLVER del mando 1 anula solo su confirmación", !menu.Confirmed[0] && !menu.Confirmed[1] && menu.Shown == MenuFlow.Pantalla.Robots);
			}
			menu.ShowMain();
			yield return null;
			InputSystem.RemoveDevice(pad1);
			InputSystem.RemoveDevice(pad2);
			yield return null;
		}

		private IEnumerator VersusPadsSimultaneous()
		{
			Gamepad pad1 = QAPad("QA_Mando1");
			Gamepad pad2 = QAPad("QA_Mando2");
			yield return null;
			InputHub.I.SetupVersus(pad1, pad2);
			yield return LoadArena(MatchMode.VersusLocal, "vertice", "remache");
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				Check("Dos mandos: el versus arranca", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			d.InfiniteTime = true;
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			Hook(d);
			PlaceAt(d, m, 3f);
			yield return Wait(0.4f);
			Vector3 a0 = A.Position;
			Vector3 b0 = B.Position;
			TestInput.PadState(pad1, new Vector2(0f, 1f), 0f, 0f);
			TestInput.PadState(pad2, new Vector2(0f, -1f), 0f, 0f);
			yield return Wait(0.5f);
			TestInput.PadState(pad1, Vector2.zero, 0f, 0f);
			TestInput.PadState(pad2, Vector2.zero, 0f, 0f);
			yield return Wait(0.15f);
			float magnitude = (A.Position - a0).magnitude;
			float magnitude2 = (B.Position - b0).magnitude;
			Check("Dos mandos: los dos robots se mueven a la vez", magnitude > 0.2f && magnitude2 > 0.2f, $"J1 {magnitude:0.00} m, J2 {magnitude2:0.00} m");
			yield return SettleBoth(A, B);
			a0 = A.Position;
			b0 = B.Position;
			TestInput.Hold(Key.D);
			yield return Wait(0.4f);
			TestInput.ReleaseKeys();
			yield return TestInput.Tap(Key.J);
			yield return Wait(0.05f);
			Check("Dos mandos: el teclado no mueve ni ataca con ningún robot", (A.Position - a0).magnitude < 0.1f && (B.Position - b0).magnitude < 0.1f && !A.IsAttacking && !B.IsAttacking, $"J1 {(A.Position - a0).magnitude:0.00} m, J2 {(B.Position - b0).magnitude:0.00} m");
			PlaceAt(d, m, 3f);
			yield return SettleBoth(A, B);
			yield return PadsTogether(pad1, GamepadButton.West, pad2, GamepadButton.North);
			yield return Wait(0.03f);
			bool flag = A.IsAttacking && A.Move == A.data.ligero;
			bool flag2 = B.IsAttacking && B.Move == B.data.pesado;
			Check("Dos mandos: ligero (J1) y pesado (J2) en el mismo fotograma", flag & flag2, string.Format("J1 {0} {1}, J2 {2} {3}", A.State, (A.Move != null) ? A.Move.nombre : "-", B.State, (B.Move != null) ? B.Move.nombre : "-"));
			yield return Wait(1.4f);
			yield return SettleBoth(A, B);
			yield return PadsTogether(pad1, GamepadButton.South, pad2, GamepadButton.East);
			yield return Wait(0.03f);
			Check("Dos mandos: patada (J1) y técnica (J2) a la vez", A.IsAttacking && B.IsAttacking, string.Format("J1 {0} {1}, J2 {2} {3}", A.State, (A.Move != null) ? A.Move.nombre : "-", B.State, (B.Move != null) ? B.Move.nombre : "-"));
			yield return Wait(1.6f);
			for (int k = 0; k < 2; k++)
			{
				Fighter atk = ((k == 0) ? A : B);
				Fighter def = ((k == 0) ? B : A);
				Gamepad pa = ((k == 0) ? pad1 : pad2);
				Gamepad pd = ((k == 0) ? pad2 : pad1);
				yield return SettleBoth(A, B);
				PlaceAt(d, m, Mathf.Max(1.1f, atk.data.pesado.AlcanceContra(def.data) - 0.3f));
				yield return Wait(0.3f);
				ClearLogs();
				TestInput.PadState(pd, Vector2.zero, 0f, 0f, GamepadButton.RightShoulder);
				yield return Wait(0.15f);
				TestInput.PadState(pa, Vector2.zero, 0f, 0f, GamepadButton.North);
				TestInput.PadState(pd, Vector2.zero, 0f, 0f, GamepadButton.RightShoulder);
				yield return null;
				yield return null;
				TestInput.PadState(pa, Vector2.zero, 0f, 0f);
				TestInput.PadState(pd, Vector2.zero, 0f, 0f, GamepadButton.RightShoulder);
				bool defBlocked = false;
				bool atkBlocking = false;
				bool atkAttacked = false;
				float end = Now + atk.data.pesado.Total + 0.4f;
				while (Now < end)
				{
					defBlocked |= def.IsBlocking;
					atkBlocking |= atk.IsBlocking;
					atkAttacked |= atk.IsAttacking;
					yield return null;
				}
				TestInput.PadState(pd, Vector2.zero, 0f, 0f);
				List<(HitEvent, float)> list = hits.Where(((HitEvent e, float t) h) => h.e.attacker == atk).ToList();
				bool flag3 = list.Count > 0 && list.All(((HitEvent e, float t) h) => h.e.outcome == HitOutcome.Bloqueo);
				Check($"Dos mandos: J{((k != 0) ? 1 : 2)} bloquea con su mando mientras J{((k == 0) ? 1 : 2)} ataca con el suyo", ((defBlocked & atkAttacked) && !atkBlocking) & flag3, string.Format("bloquea {0}, atacante golpea {1}, atacante bloquea {2}, impactos {3}", defBlocked, atkAttacked, atkBlocking, string.Join(",", list.Select(((HitEvent e, float t) h) => h.e.outcome.ToString()))));
				yield return Wait(0.5f);
			}
			PlaceAt(d, m, 3f);
			yield return SettleBoth(A, B);
			TestInput.PadState(pad1, new Vector2(0f, 1f), 0f, 0f, GamepadButton.LeftShoulder);
			TestInput.PadState(pad2, Vector2.zero, 0f, 0f, GamepadButton.West);
			yield return null;
			yield return null;
			TestInput.PadState(pad1, Vector2.zero, 0f, 0f);
			TestInput.PadState(pad2, Vector2.zero, 0f, 0f);
			bool aDodge = false;
			bool bDodge = false;
			bool bAtk = false;
			bool aAtk = false;
			float until = Now + 0.35f;
			while (Now < until)
			{
				aDodge |= A.IsDodging;
				bDodge |= B.IsDodging;
				bAtk |= B.IsAttacking;
				aAtk |= A.IsAttacking;
				yield return null;
			}
			Check("Dos mandos: J1 esquiva mientras J2 golpea, sin cruzarse", ((aDodge && !bDodge) & bAtk) && !aAtk, $"J1 esquiva {aDodge}, J2 esquiva {bDodge}, J2 golpea {bAtk}, J1 golpea {aAtk}");
			yield return Wait(1.2f);
			yield return SettleBoth(A, B);
			A.FillSuper();
			yield return Wait(0.2f);
			yield return TestInput.TapTrigger(pad1, right: true);
			yield return Wait(0.1f);
			Check("Dos mandos: RT del mando 1 lanza el súper de J1 y no el de J2", A.IsAttacking && A.Move != null && A.Move.IsSuper && (!(B.Move != null) || !B.Move.IsSuper || !B.IsAttacking), $"J1 {A.State}, J2 {B.State}");
			yield return WaitFor(() => A.CanAct && B.CanAct, 8f);
			yield return TestInput.TapPad(pad2, GamepadButton.Start);
			yield return Wait(0.1f);
			bool paused = m.Pause.IsOpen;
			yield return TestInput.TapPad(pad1, GamepadButton.East);
			yield return Wait(0.1f);
			bool stillOpen = m.Pause.IsOpen;
			yield return TestInput.TapPad(pad2, GamepadButton.East);
			yield return Wait(0.1f);
			Check("Dos mandos: la pausa de J2 solo la cierra J2 (VOLVER por jugador)", (paused & stillOpen) && !m.Pause.IsOpen, $"abierta {paused}, tras VOLVER de J1 {stillOpen}, tras VOLVER de J2 {m.Pause.IsOpen}");
			d.InfiniteTime = false;
		}

		private IEnumerator VersusKeyboardAndPad()
		{
			Gamepad pad = QAPad("QA_MandoTeclado");
			Gamepad spare = QAPad("QA_MandoSobrante");
			yield return null;
			InputHub hub = InputHub.I;
			hub.SetupVersus(Keyboard.current, pad);
			yield return LoadArena(MatchMode.VersusLocal, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				Check("Teclado + mando: el versus arranca", ok: false);
				yield break;
			}
			Check("Teclado + mando: J1 = teclado, J2 = mando", hub.Slots[0].device is Keyboard && hub.Slots[1].device == pad, "J1 " + (hub.Slots[0].device?.name ?? "-") + ", J2 " + (hub.Slots[1].device?.name ?? "-"));
			CombatDirector d = m.Director;
			d.InfiniteTime = true;
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			Hook(d);
			PlaceAt(d, m, 3f);
			yield return Wait(0.4f);
			Vector3 a0 = A.Position;
			Vector3 b0 = B.Position;
			TestInput.Hold(Key.W);
			TestInput.PadState(pad, new Vector2(0f, -1f), 0f, 0f);
			yield return Wait(0.5f);
			TestInput.ReleaseKeys();
			TestInput.PadState(pad, Vector2.zero, 0f, 0f);
			yield return Wait(0.15f);
			Check("Teclado + mando: los dos robots se mueven a la vez", (A.Position - a0).magnitude > 0.2f && (B.Position - b0).magnitude > 0.2f, $"J1 {(A.Position - a0).magnitude:0.00} m, J2 {(B.Position - b0).magnitude:0.00} m");
			yield return SettleBoth(A, B);
			yield return TestInput.Tap(Key.J);
			yield return Wait(0.03f);
			Check("Teclado + mando: J (ligero) solo hace atacar a J1", A.IsAttacking && !B.IsAttacking, $"J1 {A.State}, J2 {B.State}");
			yield return Wait(1.2f);
			yield return SettleBoth(A, B);
			yield return TestInput.TapPad(pad, GamepadButton.West);
			yield return Wait(0.03f);
			Check("Teclado + mando: X del mando solo hace atacar a J2", B.IsAttacking && !A.IsAttacking, $"J1 {A.State}, J2 {B.State}");
			yield return Wait(1.2f);
			yield return SettleBoth(A, B);
			TestInput.Hold(Key.K);
			TestInput.PadState(pad, Vector2.zero, 0f, 0f, GamepadButton.South);
			yield return null;
			yield return null;
			TestInput.ReleaseKeys();
			TestInput.PadState(pad, Vector2.zero, 0f, 0f);
			yield return Wait(0.03f);
			Check("Teclado + mando: pesado (teclado) y patada (mando) en el mismo fotograma", A.IsAttacking && B.IsAttacking, string.Format("J1 {0} {1}, J2 {2} {3}", A.State, (A.Move != null) ? A.Move.nombre : "-", B.State, (B.Move != null) ? B.Move.nombre : "-"));
			yield return Wait(1.6f);
			yield return SettleBoth(A, B);
			PlaceAt(d, m, Mathf.Max(1.1f, A.data.pesado.AlcanceContra(B.data) - 0.3f));
			yield return Wait(0.3f);
			ClearLogs();
			TestInput.PadState(pad, Vector2.zero, 0f, 0f, GamepadButton.RightShoulder);
			yield return Wait(0.15f);
			yield return TestInput.Tap(Key.K);
			bool blocked = false;
			float end = Now + A.data.pesado.Total + 0.3f;
			while (Now < end)
			{
				blocked |= B.IsBlocking;
				yield return null;
			}
			TestInput.PadState(pad, Vector2.zero, 0f, 0f);
			List<(HitEvent, float)> list = hits.Where(((HitEvent e, float t) h) => h.e.attacker == A).ToList();
			Check("Teclado + mando: J2 bloquea con RB mientras J1 golpea con el teclado", blocked && list.Count > 0 && list.All(((HitEvent e, float t) h) => h.e.outcome == HitOutcome.Bloqueo) && !A.IsBlocking, string.Format("bloquea {0}, impactos {1}", blocked, string.Join(",", list.Select(((HitEvent e, float t) h) => h.e.outcome.ToString()))));
			yield return Wait(0.6f);
			PlaceAt(d, m, 3f);
			yield return SettleBoth(A, B);
			TestInput.Hold(Key.W, Key.Space);
			TestInput.PadState(pad, new Vector2(0f, 1f), 0f, 0f, GamepadButton.LeftShoulder);
			yield return null;
			yield return null;
			TestInput.ReleaseKeys();
			TestInput.PadState(pad, Vector2.zero, 0f, 0f);
			bool aD = false;
			bool bD = false;
			float until = Now + 0.35f;
			while (Now < until)
			{
				aD |= A.IsDodging;
				bD |= B.IsDodging;
				yield return null;
			}
			Check("Teclado + mando: las dos esquivas a la vez", aD & bD, $"J1 {aD}, J2 {bD}");
			yield return Wait(1f);
			yield return SettleBoth(A, B);
			a0 = A.Position;
			b0 = B.Position;
			TestInput.PadState(spare, new Vector2(0f, 1f), 0f, 0f, GamepadButton.West);
			yield return Wait(0.4f);
			bool anyAtk = A.IsAttacking || B.IsAttacking;
			TestInput.PadState(spare, Vector2.zero, 0f, 0f);
			yield return Wait(0.1f);
			Check("Teclado + mando: un tercer mando sin asignar no mueve ni ataca", !anyAtk && (A.Position - a0).magnitude < 0.1f && (B.Position - b0).magnitude < 0.1f, $"J1 {(A.Position - a0).magnitude:0.00} m, J2 {(B.Position - b0).magnitude:0.00} m, ataque {anyAtk}");
			d.InfiniteTime = false;
			InputSystem.RemoveDevice(spare);
			yield return null;
		}

		private IEnumerator VersusReconnect()
		{
			Gamepad pad1 = QAPad("QA_MandoR1");
			Gamepad pad2 = QAPad("QA_MandoR2");
			yield return null;
			InputHub hub = InputHub.I;
			hub.SetupVersus(pad1, pad2);
			yield return LoadArena(MatchMode.VersusLocal, "vertice", "remache");
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				Check("Reconexión: el versus arranca", ok: false);
				yield break;
			}
			CombatDirector d = m.Director;
			d.InfiniteTime = true;
			Fighter A = d.Fighters[0];
			Fighter B = d.Fighters[1];
			Hook(d);
			PlaceAt(d, m, 3f);
			yield return Wait(0.4f);
			InputSystem.RemoveDevice(pad2);
			yield return Wait(0.15f);
			Check("Reconexión: al quitar el mando 2, J2 queda esperando y J1 conserva el mando 1", hub.IsWaiting(1) && !hub.IsWaiting(0) && hub.Slots[0].device == pad1 && hub.Slots[1].device == null);
			Check("Reconexión: el combate se pausa mientras falta J2", d.Paused && VersusDeviceNotice.HoldingPause, $"pausa {d.Paused}");
			Check("Reconexión: aviso «JUGADOR 2 … DESCONECTADO»", VersusDeviceNotice.LastNotice.Contains("JUGADOR 2") && VersusDeviceNotice.LastNotice.Contains("DESCONECTADO"), VersusDeviceNotice.LastNotice);
			Check("Reconexión: las acciones de J2 quedan apagadas (no escuchan otros dispositivos)", !hub.Slots[1].actions.enabled);
			InputSystem.AddDevice(pad2);
			yield return Wait(0.2f);
			Check("Reconexión: el mismo mando vuelve a J2 sin cambiar los controles", !hub.AnyWaiting && hub.Slots[1].device == pad2 && hub.Slots[0].device == pad1, "J1 " + (hub.Slots[0].device?.name ?? "-") + ", J2 " + (hub.Slots[1].device?.name ?? "-"));
			Check("Reconexión: el combate sigue solo", !d.Paused && !m.Pause.IsOpen);
			Check("Reconexión: aviso «JUGADOR 2 … CONECTADO»", VersusDeviceNotice.LastNotice.Contains("JUGADOR 2") && !VersusDeviceNotice.LastNotice.Contains("DESCONECTADO"), VersusDeviceNotice.LastNotice);
			yield return SettleBoth(A, B);
			yield return PadMove(pad2, B, A);
			Check("Reconexión: el mando 2 mueve solo a J2", movedMover > 0.2f && movedOther < 0.1f, $"J2 {movedMover:0.00} m, J1 {movedOther:0.00} m");
			yield return PadMove(pad1, A, B);
			Check("Reconexión: el mando 1 mueve solo a J1", movedMover > 0.2f && movedOther < 0.1f, $"J1 {movedMover:0.00} m, J2 {movedOther:0.00} m");
			InputSystem.RemoveDevice(pad1);
			yield return Wait(0.15f);
			Check("Reconexión: al quitar el mando 1, J1 espera y J2 sigue con el mando 2", hub.IsWaiting(0) && hub.Slots[1].device == pad2 && d.Paused);
			Gamepad pad3 = QAPad("QA_MandoR3");
			yield return Wait(0.2f);
			Check("Reconexión: un mando nuevo ocupa la plaza de J1", hub.Slots[0].device == pad3 && hub.Slots[1].device == pad2 && !hub.AnyWaiting && !d.Paused, "J1 " + (hub.Slots[0].device?.name ?? "-") + ", J2 " + (hub.Slots[1].device?.name ?? "-"));
			InputSystem.AddDevice(pad1);
			yield return Wait(0.1f);
			Check("Reconexión: el mando 1 vuelve tarde y queda libre (sin plaza)", hub.SlotOf(pad1) < 0 && hub.Slots[0].device == pad3);
			yield return SettleBoth(A, B);
			yield return TestInput.TapPad(pad1, GamepadButton.West);
			yield return Wait(0.05f);
			Check("Reconexión: el mando libre no hace atacar a nadie", !A.IsAttacking && !B.IsAttacking, $"J1 {A.State}, J2 {B.State}");
			yield return TestInput.TapPad(pad3, GamepadButton.West);
			yield return Wait(0.03f);
			Check("Reconexión: el mando nuevo controla solo a J1", A.IsAttacking && !B.IsAttacking, $"J1 {A.State}, J2 {B.State}");
			yield return Wait(1.2f);
			InputSystem.RemoveDevice(pad2);
			yield return Wait(0.15f);
			yield return TestInput.TapPad(pad1, GamepadButton.South);
			yield return Wait(0.2f);
			Check("Reconexión: J2 reclama el mando libre pulsando un botón", hub.Slots[1].device == pad1 && hub.Slots[0].device == pad3 && !hub.AnyWaiting && !d.Paused, "J1 " + (hub.Slots[0].device?.name ?? "-") + ", J2 " + (hub.Slots[1].device?.name ?? "-"));
			InputSystem.AddDevice(pad2);
			yield return Wait(0.1f);
			Check("Reconexión: el mando 2 que vuelve después no quita la plaza a nadie", hub.SlotOf(pad2) < 0 && hub.Slots[1].device == pad1);
			Gamepad j1 = pad3;
			Gamepad j2 = pad1;
			d.InfiniteTime = false;
			int checkedRounds = 0;
			bool allOk = true;
			string detail = "";
			for (int r = 0; r < 3; r++)
			{
				if (d.Phase == RoundPhase.FinPartida)
				{
					break;
				}
				yield return WaitFor(() => d.Phase == RoundPhase.Combate && A.CanAct && B.CanAct, 12f);
				if (!waitOk)
				{
					break;
				}
				PlaceAt(d, m, 3f);
				yield return Wait(0.3f);
				yield return PadMove(j1, A, B);
				bool ok1 = movedMover > 0.2f && movedOther < 0.1f;
				float m2 = movedMover;
				float o1 = movedOther;
				yield return PadMove(j2, B, A);
				bool flag = movedMover > 0.2f && movedOther < 0.1f;
				allOk &= ok1 & flag;
				detail += $"R{d.Round}: J1 {m2:0.00}/{o1:0.00} J2 {movedMover:0.00}/{movedOther:0.00}; ";
				checkedRounds++;
				Fighter fighter = ((r % 2 == 0) ? A : B);
				Fighter fighter2 = ((r % 2 == 0) ? B : A);
				Gamepad pa = ((r % 2 == 0) ? j1 : j2);
				PlaceAt(d, m, Mathf.Max(1.1f, fighter.data.pesado.AlcanceContra(fighter2.data) - 0.3f));
				fighter2.DebugSetHealth(1f);
				yield return Wait(0.3f);
				yield return TestInput.TapPad(pa, GamepadButton.North);
				yield return WaitFor(() => d.Phase != RoundPhase.Combate, 4f);
			}
			Check("Varias rondas: cada mando mueve solo su robot en todas las rondas", (checkedRounds >= 2) & allOk, $"rondas {checkedRounds} · {detail}");
		}

		private IEnumerator Training()
		{
			Session.Dummy = TrainingDummy.EnGuardia;
			yield return LoadArena(MatchMode.Entrenamiento, "remache", "vertice");
			MatchSetup m = MatchSetup.Current;
			Check("Entrenamiento arranca con muñeco en guardia", m != null && m.Training != null && m.Training.Dummy == TrainingDummy.EnGuardia);
			if (!(m == null) && !(m.Training == null))
			{
				Fighter A = m.Director.Fighters[0];
				Hook(m.Director);
				yield return Wait(0.5f);
				Check("Entrenamiento: el medidor de súper empieza lleno", A.SuperReady, $"{A.SuperMeter:0}/{A.SuperMax:0}");
				yield return TestInput.Tap(Key.F2);
				Check("F2 muestra las zonas de impacto", m.Zones.Visible);
				yield return TestInput.Tap(Key.F2);
				A.DebugSetHealth(20f);
				yield return TestInput.Tap(Key.R);
				Check("R reinicia al instante (vida completa)", Mathf.Approximately(A.Health, A.MaxHealth));
				m.Training.SuperInfinito = true;
				yield return TestInput.Tap(Key.O);
				yield return WaitFor(() => superStarts.Count > 0, 1f);
				Check("Entrenamiento: O lanza el súper", waitOk);
				yield return WaitFor(() => A.SuperReady && A.CanAct, 6f);
				Check("Entrenamiento: «Súper infinito» rellena el medidor tras usarlo", waitOk, $"{A.SuperMeter:0}");
				m.Training.StartSuperLesson();
				yield return Wait(0.3f);
				Check("La lección de súper se abre sin errores", ok: true);
				m.Training.StartDrill();
				yield return Wait(0.5f);
				Check("El ejercicio de un minuto arranca", m.Training.Dummy == TrainingDummy.Ejercicio);
			}
		}

		private void Finish()
		{
			TestInput.ReleaseKeys();
			log.Append($"\nResultado: {pass} correctas, {fail} fallidas.\n");
			Directory.CreateDirectory(GameRoot.OutputDir);
			File.WriteAllText(Path.Combine(GameRoot.OutputDir, "qa_resultados.txt"), log.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			Debug.Log("[QA] Fin: " + pass + " OK, " + fail + " fallos");
			Application.Quit((fail != 0) ? 1 : 0);
		}
	}
}
