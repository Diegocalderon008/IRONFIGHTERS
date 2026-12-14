using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	public sealed class ShotsRunner : MonoBehaviour
	{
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

		private string dir;

		private int index;

		private float deadline = float.PositiveInfinity;

		private void Update()
		{
			if (!(Time.realtimeSinceStartup < deadline))
			{
				deadline = float.PositiveInfinity;
				Debug.LogWarning("[Capturas] Tiempo agotado en los estados del HUD: " + index + " imágenes en " + dir);
				Application.Quit();
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			if (Environment.GetCommandLineArgs().Any((string a) => a.Equals("-capturas", StringComparison.OrdinalIgnoreCase)))
			{
				GameObject obj = new GameObject("Capturas");
				UnityEngine.Object.DontDestroyOnLoad(obj);
				obj.AddComponent<ShotsRunner>();
			}
		}

		private IEnumerator Shot(string name)
		{
			yield return new WaitForEndOfFrame();
			Texture2D texture2D = ScreenCapture.CaptureScreenshotAsTexture();
			index++;
			File.WriteAllBytes(Path.Combine(dir, $"{index:00}_{name}.jpg"), texture2D.EncodeToJPG(90));
			UnityEngine.Object.Destroy(texture2D);
		}

		private static IEnumerator Wait(float s)
		{
			float end = Time.realtimeSinceStartup + s;
			while (Time.realtimeSinceStartup < end)
			{
				yield return null;
			}
		}

		private static IEnumerator Until(Func<bool> c, float timeout)
		{
			float end = Time.realtimeSinceStartup + timeout;
			while (Time.realtimeSinceStartup < end)
			{
				bool flag;
				try
				{
					flag = c();
				}
				catch
				{
					flag = false;
				}
				if (flag)
				{
					break;
				}
				yield return null;
			}
		}

		private static IEnumerator Load(string arena, string p1, string p2, MatchMode mode = MatchMode.VersusIA)
		{
			Session.Mode = mode;
			Session.Robots = new string[2] { p1, p2 };
			Session.Configured = true;
			Session.ShowIntro = false;
			ArenaDef arenaDef = GameCatalog.I.Arena(arena);
			SceneManager.LoadScene((arenaDef != null) ? arenaDef.escena : "Astillero");
			yield return null;
			yield return Until(() => MatchSetup.Current != null && MatchSetup.Current.Director != null, 25f);
			yield return Until(() => MatchSetup.Current.Director.Phase == RoundPhase.Combate, 12f);
		}

		private static void Place(MatchSetup m, float gap, float offset = 0f, float depth = 0f)
		{
			Vector3 vector = Quaternion.Euler(0f, m.giro, 0f) * Vector3.right;
			Vector3 vector2 = Quaternion.Euler(0f, m.giro, 0f) * Vector3.forward;
			Vector3 vector3 = m.centro + vector * offset + vector2 * depth;
			m.Director.Place(vector3 - vector * gap * 0.5f, vector3 + vector * gap * 0.5f);
		}

		private IEnumerator Start()
		{
			dir = Path.Combine(GameRoot.OutputDir, "capturas");
			Directory.CreateDirectory(dir);
			string[] files = Directory.GetFiles(dir, "*.jpg");
			for (int i = 0; i < files.Length; i++)
			{
				File.Delete(files[i]);
			}
			string perfil = GameRoot.Arg("-perfil");
			int level;
			switch (perfil)
			{
			default:
				level = 1;
				goto IL_021e;
			case "ultra":
				level = 3;
				goto IL_021e;
			case "alto":
				level = 2;
				goto IL_021e;
			case "bajo":
				level = 0;
				goto IL_021e;
			case null:
				break;
				IL_021e:
				GraphicsProfiles.Apply(level);
				break;
			}
			yield return Until(() => MenuFlow.Current != null && !SceneLoader.Busy, 40f);
			string text = GameRoot.Arg("-res");
			if (text != null)
			{
				string[] array = text.Split('x');
				if (array.Length == 2 && int.TryParse(array[0], out var result) && int.TryParse(array[1], out var result2))
				{
					Screen.SetResolution(result, result2, FullScreenMode.Windowed);
					yield return Wait(1.5f);
					Debug.Log($"[Capturas] Resolución {Screen.width}x{Screen.height}");
				}
			}
			yield return Wait(3f);
			yield return Shot("menu_hangar");
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(2f);
			yield return Shot("seleccion");
			yield return TestInput.Tap(Key.RightArrow);
			yield return Wait(1f);
			yield return Shot("seleccion_otro");
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.6f);
			MenuFlow.Current.ShowMain();
			yield return Wait(0.5f);
			for (int i2 = 0; i2 < 4; i2++)
			{
				yield return TestInput.Tap(Key.DownArrow);
			}
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(0.8f);
			yield return Shot("ajustes");
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(0.6f);
			yield return Shot("ajustes_audio");
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.4f);
			yield return TestInput.Tap(Key.DownArrow);
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(0.6f);
			yield return Shot("ajustes_graficos");
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.4f);
			yield return TestInput.Tap(Key.DownArrow);
			yield return TestInput.Tap(Key.DownArrow);
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(0.6f);
			yield return Shot("ajustes_controles_j1");
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.4f);
			yield return TestInput.Tap(Key.DownArrow);
			yield return TestInput.Tap(Key.Enter);
			yield return Wait(0.6f);
			yield return Shot("ajustes_controles_j2");
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.4f);
			yield return TestInput.Tap(Key.Escape);
			yield return Wait(0.6f);
			MenuFlow.Current.ShowJoin();
			yield return Wait(1f);
			yield return Shot("versus_union");
			MenuFlow.Current.ShowMain();
			yield return Wait(0.5f);
			MenuFlow.Current.Configure(MatchMode.VersusIA, "vertice", "remache");
			MenuFlow.Current.ShowArena();
			yield return Wait(1.2f);
			yield return Shot("seleccion_arena");
			MenuFlow.Current.ShowMain();
			yield return Wait(0.5f);
			string[] array2 = new string[3] { "astillero", "taller", "estacion" };
			foreach (string arena in array2)
			{
				yield return Load(arena, "vertice", "remache");
				MatchSetup m = MatchSetup.Current;
				if (m == null)
				{
					continue;
				}
				Scripted s0 = new Scripted();
				Scripted s1 = new Scripted();
				m.Director.SetSource(0, s0);
				m.Director.SetSource(1, s1);
				Place(m, 2.6f);
				yield return Wait(1f);
				yield return Shot(arena + "_combate");
				Place(m, 2f, m.mitad.x - 1.4f, m.mitad.y - 1.2f);
				yield return Wait(1.2f);
				yield return Shot(arena + "_esquina_fondo");
				Place(m, 2f, 0f - (m.mitad.x - 1.4f), 0f - (m.mitad.y - 1.2f));
				yield return Wait(1.2f);
				yield return Shot(arena + "_esquina_frente");
				if (arena != "astillero")
				{
					continue;
				}
				m.Pause.Open(0);
				yield return Wait(0.6f);
				yield return Shot("pausa");
				for (int i3 = 0; i3 < 2; i3++)
				{
					yield return TestInput.Tap(Key.DownArrow);
				}
				yield return TestInput.Tap(Key.Enter);
				yield return Wait(0.6f);
				yield return Shot("pausa_controles");
				yield return TestInput.Tap(Key.Escape);
				yield return Wait(0.3f);
				m.Pause.Close();
				yield return Wait(0.6f);
				Fighter A = m.Fighters[0];
				Fighter B = m.Fighters[1];
				CombatDirector d = m.Director;
				HitEvent last = default;
				bool got = false;
				d.HitResolved += (HitEvent e) =>
				{
					last = e;
					got = true;
				};
				bool whiffed = false;
				d.Whiffed += (Fighter f, MoveData mv, WhiffReason r) =>
				{
					whiffed = true;
				};
				(string, MoveInput, float, bool)[] array3 = new (string, MoveInput, float, bool)[3]
				{
					("ligero", MoveInput.Ligero, -0.25f, false),
					("bloqueo", MoveInput.Pesado, -0.3f, true),
					("pesado", MoveInput.Pesado, -0.3f, false)
				};
				for (int i3 = 0; i3 < array3.Length; i3++)
				{
					(string, MoveInput, float, bool) tuple = array3[i3];
					string name = tuple.Item1;
					MoveInput input = tuple.Item2;
					float item = tuple.Item3;
					bool item2 = tuple.Item4;
					MoveData moveData = A.data.MoveFor(input);
					Place(m, Mathf.Max(1.05f, moveData.AlcanceContra(B.data) + item));
					A.RestoreHealth();
					B.RestoreHealth();
					s1.holdBlock = item2;
					yield return Wait(0.6f);
					got = false;
					s0.next = FighterCommand.Press(input);
					yield return Until(() => got, 1.5f);
					yield return Shot(name + "_contacto");
					yield return Wait(0.12f);
					yield return Shot(name + "_reaccion");
					s1.holdBlock = false;
					yield return Wait(0.8f);
				}
				Place(m, 3.4f);
				yield return Wait(0.5f);
				whiffed = false;
				s0.next = FighterCommand.Press(MoveInput.Pesado);
				yield return Until(() => whiffed, 1.5f);
				yield return Wait(0.05f);
				yield return Shot("fallo");
				yield return Wait(1f);
				yield return SuperShots(m, A, B, s0, "vectorial");
				yield return SuperShots(m, B, A, s1, "fundicion");
				GraphicsProfiles.Apply(0);
				yield return Wait(0.5f);
				yield return SuperShots(m, B, A, s1, "fundicion_bajo", few: true);
				GraphicsProfiles.Apply(perfil switch
				{
					"ultra" => 3, 
					"alto" => 2, 
					"bajo" => 0, 
					_ => 1, 
				});
				yield return Until(() => d.Phase == RoundPhase.Combate, 9f);
				d.Wins[0] = 1;
				Place(m, Mathf.Max(1.05f, A.data.pesado.AlcanceContra(B.data) - 0.3f));
				B.DebugSetHealth(1f);
				yield return Wait(0.4f);
				s0.next = FighterCommand.Press(MoveInput.Pesado);
				yield return Until(() => m.Results != null && m.Results.IsOpen, 12f);
				yield return Wait(0.8f);
				yield return Shot("resultado");
			}
			yield return HudShots();
			Debug.Log("[Capturas] " + index + " imágenes en " + dir);
			Application.Quit();
		}

		private IEnumerator HudShots()
		{
			deadline = Time.realtimeSinceStartup + 150f;
			bool lectura = SettingsStore.Data.lecturaGolpes;
			SettingsStore.Data.lecturaGolpes = true;
			index = Mathf.Max(index, 48);
			yield return Load("astillero", "vertice", "remache");
			MatchSetup current = MatchSetup.Current;
			if (current != null && current.Director != null)
			{
				yield return VersusHudShots(current);
			}
			index = Mathf.Max(index, 53);
			yield return Load("astillero", "vertice", "remache", MatchMode.Entrenamiento);
			current = MatchSetup.Current;
			if (current != null && current.Director != null)
			{
				yield return TrainingHudShots(current);
			}
			SettingsStore.Data.lecturaGolpes = lectura;
			deadline = float.PositiveInfinity;
		}

		private static void Expect(bool ok, string name)
		{
			if (!ok)
			{
				Debug.LogWarning("[Capturas] " + name + ": no se llegó al estado esperado.");
			}
		}

		private IEnumerator VersusHudShots(MatchSetup m)
		{
			CombatDirector d = m.Director;
			Fighter A = m.Fighters[0];
			Fighter B = m.Fighters[1];
			Scripted s0 = new Scripted();
			Scripted source = new Scripted();
			d.SetSource(1, source);
			Place(m, 2.6f);
			yield return Wait(0.5f);
			A.FillSuper();
			B.FillSuper();
			yield return Wait(1.2f);
			Expect(A.SuperReady && B.SuperReady, "hud_super_listo");
			yield return Shot("hud_super_listo");
			Place(m, 2.6f);
			A.SetSuper(0f);
			B.SetSuper(0f);
			A.DebugSetHealth((float)A.MaxHealth * 0.18f);
			B.DebugSetHealth((float)B.MaxHealth * 0.62f);
			d.DebugSetClock(9.4f);
			yield return Wait(1.2f);
			yield return Until(() => d.Clock <= 7.9f, 3f);
			Expect(d.Phase == RoundPhase.Combate && d.Clock < 10f && A.Health01 < 0.25f, "hud_critico_ultimos_segundos");
			yield return Shot("hud_critico_ultimos_segundos");
			d.DebugSetClock(d.segundosRonda);
			d.SetSource(0, s0);
			int hits = 0;
			d.HitResolved += (HitEvent e) =>
			{
				if (e.attacker == A && e.outcome == HitOutcome.Impacto)
				{
					hits++;
				}
			};
			Transform counter = m.Hud.Canvas.transform.Find("J1/Combo");
			Func<bool> combo = () => (!(counter != null)) ? (hits >= 2) : counter.gameObject.activeInHierarchy;
			bool flag = false;
			for (int attempt = 0; attempt < 3; attempt++)
			{
				if (flag)
				{
					break;
				}
				Place(m, Mathf.Max(1.05f, A.data.ligero.AlcanceContra(B.data) - 0.25f));
				yield return Wait(1.4f);
				hits = 0;
				s0.next = FighterCommand.Press(MoveInput.Ligero);
				yield return Wait(0.15f);
				s0.next = FighterCommand.Press((attempt != 1) ? MoveInput.Ligero : MoveInput.Pesado);
				yield return Until(combo, 1.2f);
				flag = combo();
			}
			Expect(flag, "hud_combo");
			if (flag)
			{
				yield return Wait(0.12f);
			}
			yield return Shot("hud_combo");
			yield return Wait(1f);
			m.Rematch();
			yield return Until(() => d.Phase == RoundPhase.Preparados && d.PhaseTime >= 0.6f, 4f);
			Expect(d.Phase == RoundPhase.Preparados, "anuncio_ronda");
			yield return Shot("anuncio_ronda");
			yield return Until(() => d.Phase == RoundPhase.Combate, 6f);
			for (int attempt = 0; attempt < 3; attempt++)
			{
				if (d.Phase != RoundPhase.Combate)
				{
					break;
				}
				Place(m, Mathf.Max(1.05f, A.data.pesado.AlcanceContra(B.data) - 0.3f));
				B.DebugSetHealth(1f);
				yield return Wait(0.5f);
				s0.next = FighterCommand.Press(MoveInput.Pesado);
				yield return Until(() => d.Phase != RoundPhase.Combate, 2f);
			}
			yield return Until(() => d.Phase == RoundPhase.FinRonda && d.PhaseTime >= 0.8f, 3f);
			Expect(d.Phase == RoundPhase.FinRonda && B.IsKO, "anuncio_ko");
			yield return Shot("anuncio_ko");
		}

		private IEnumerator TrainingHudShots(MatchSetup m)
		{
			yield return Until(() => m.Training != null && m.Fighters[0].SuperReady, 5f);
			yield return Wait(1.5f);
			Expect(m.Training != null && m.Director.Phase == RoundPhase.Combate, "entrenamiento");
			yield return Shot("entrenamiento");
			if (m.Pause != null)
			{
				m.Pause.Open(0);
			}
			yield return Wait(0.6f);
			Expect(m.Pause != null && m.Pause.IsOpen, "entrenamiento_pausa");
			yield return Shot("entrenamiento_pausa");
			if (m.Pause != null)
			{
				m.Pause.Close();
			}
		}

		private IEnumerator SuperShots(MatchSetup m, Fighter atk, Fighter vic, Scripted src, string tag, bool few = false)
		{
			CombatDirector d = m.Director;
			SuperData sd = atk.data.super;
			if (sd == null || sd.golpe == null)
			{
				yield break;
			}
			float gap = Mathf.Clamp(sd.golpe.AlcanceContra(vic.data) - 0.25f, 1.05f, 3f);
			if (atk == d.Fighters[0])
			{
				Place(m, gap);
			}
			else
			{
				Place(m, gap);
			}
			atk.RestoreHealth();
			vic.RestoreHealth();
			yield return Wait(0.6f);
			atk.FillSuper();
			src.next = FighterCommand.Press(MoveInput.Super);
			MoveData mv = sd.golpe;
			if (!few)
			{
				yield return Until(() => atk.IsAttacking && atk.StateTime >= mv.anticipacion * 0.35f, 1f);
				yield return Shot(tag + "_carga1");
				yield return Until(() => atk.IsAttacking && atk.StateTime >= mv.anticipacion * 0.85f, 1f);
				yield return Shot(tag + "_carga2");
			}
			yield return Until(() => d.SuperSequenceActive, 2f);
			float[] array = ((!few) ? new float[5] { 0.06f, 0.42f, 0.8f, 1.25f, 1.7f } : new float[2] { 0.5f, 1.3f });
			float[] array2 = array;
			foreach (float t in array2)
			{
				yield return Until(() => !d.SuperSequenceActive || d.SuperTime >= t, 3f);
				if (!d.SuperSequenceActive)
				{
					break;
				}
				yield return Shot($"{tag}_t{t:0.00}".Replace(',', '.'));
			}
			yield return Until(() => !d.SuperSequenceActive, 4f);
			yield return Wait(0.4f);
			yield return Shot(tag + "_final");
			yield return Wait(2.5f);
		}
	}
}
