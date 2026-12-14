using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	public sealed class AnimCapRunner : MonoBehaviour
	{
		private sealed class Scripted : ICommandSource
		{
			public FighterCommand next;

			public FighterCommand Read(Fighter self, float dt)
			{
				FighterCommand result = next;
				next.ClearPresses();
				return result;
			}

			public void ResetSource()
			{
				next = default;
			}
		}

		private string dir;

		private Camera side;

		private Camera quarter;

		private Fighter subject;

		private Fighter rival;

		private StringBuilder csv;

		private new string tag;

		private int frame;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			if (Environment.GetCommandLineArgs().Any((string a) => a.Equals("-animcap", StringComparison.OrdinalIgnoreCase)))
			{
				GameObject obj = new GameObject("AnimCap");
				UnityEngine.Object.DontDestroyOnLoad(obj);
				obj.AddComponent<AnimCapRunner>();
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

		private static IEnumerator Wait(float s)
		{
			float end = Time.realtimeSinceStartup + s;
			while (Time.realtimeSinceStartup < end)
			{
				yield return null;
			}
		}

		private Camera MakeCam(string n, Rect r)
		{
			GameObject obj = new GameObject(n);
			UnityEngine.Object.DontDestroyOnLoad(obj);
			Camera camera = obj.AddComponent<Camera>();
			camera.rect = r;
			camera.depth = 50f;
			camera.fieldOfView = 40f;
			camera.nearClipPlane = 0.05f;
			return camera;
		}

		private IEnumerator Start()
		{
			dir = Path.Combine(GameRoot.OutputDir ?? ".", "animcap");
			Directory.CreateDirectory(dir);
			string[] files = Directory.GetFiles(dir);
			for (int i = 0; i < files.Length; i++)
			{
				File.Delete(files[i]);
			}
			csv = new StringBuilder("escena;frame;estado;t;flexL;flexR;torsionRodillaL;torsionRodillaR;pieLy;pieRy;pelvisY;desvioRigido_mm;puntoMasBajo_cm;piezaMasBaja;fixedTime\n");
			yield return Until(() => MenuFlow.Current != null && !SceneLoader.Busy, 40f);
			Session.Mode = MatchMode.VersusIA;
			Session.Robots = new string[2] { "remache", "vertice" };
			Session.Configured = true;
			Session.ShowIntro = false;
			ArenaDef arenaDef = GameCatalog.I.Arena("astillero");
			SceneManager.LoadScene((arenaDef != null) ? arenaDef.escena : "Astillero");
			yield return null;
			yield return Until(() => MatchSetup.Current != null && MatchSetup.Current.Director != null, 25f);
			yield return Until(() => MatchSetup.Current.Director.Phase == RoundPhase.Combate, 12f);
			MatchSetup m = MatchSetup.Current;
			CombatDirector d = m.Director;
			Fighter R = m.Fighters[0];
			Fighter V = m.Fighters[1];
			Scripted sR = new Scripted();
			Scripted sV = new Scripted();
			d.SetSource(0, sR);
			d.SetSource(1, sV);
			side = MakeCam("CapLateral", new Rect(0f, 0f, 0.5f, 1f));
			quarter = MakeCam("CapTresCuartos", new Rect(0.5f, 0f, 0.5f, 1f));
			subject = V;
			rival = R;
			MoveData kick = V.data.MoveFor(MoveInput.Patada);
			(string, float)[] array = new (string, float)[2]
			{
				("patada_impacto", -0.2f),
				("patada_aire", 1.2f)
			};
			for (int num = 0; num < array.Length; num++)
			{
				(string, float) tuple = array[num];
				string name = tuple.Item1;
				float item = tuple.Item2;
				Place(m, Mathf.Max(1.05f, kick.AlcanceContra(R.data) + item));
				R.RestoreHealth();
				V.RestoreHealth();
				yield return Until(() => V.State == FighterState.Guardia && R.State == FighterState.Guardia, 4f);
				yield return Wait(0.6f);
				bool vista = false;
				yield return Record(name, () =>
				{
					sV.next = FighterCommand.Press(MoveInput.Patada);
				}, () =>
				{
					if (V.State == FighterState.Ataque)
					{
						vista = true;
					}
					return vista && V.State == FighterState.Guardia && V.StateTime > 0.25f;
				}, 4f);
			}
			Place(m, 3f);
			yield return Until(() => V.State == FighterState.Guardia, 4f);
			yield return Wait(0.6f);
			bool first = false;
			bool second = false;
			bool secondSeen = false;
			yield return Record("patada_doble", () =>
			{
				sV.next = FighterCommand.Press(MoveInput.Patada);
			}, () =>
			{
				if (V.State == FighterState.Ataque)
				{
					if (second)
					{
						secondSeen = true;
					}
					else
					{
						first = true;
					}
				}
				if (first && !second && V.CanAct && V.StateTime > 0.02f && V.State == FighterState.Guardia)
				{
					second = true;
					sV.next = FighterCommand.Press(MoveInput.Patada);
					return false;
				}
				return secondSeen && V.State == FighterState.Guardia && V.StateTime > 0.3f;
			}, 6f);
			SuperData super = R.data.super;
			Place(m, Mathf.Clamp(super.golpe.AlcanceContra(V.data) - 0.25f, 1.05f, 3f));
			R.RestoreHealth();
			V.RestoreHealth();
			yield return Until(() => R.CanAct && V.State == FighterState.Guardia, 4f);
			yield return Wait(0.6f);
			R.FillSuper();
			bool started = false;
			yield return Record("super_remache", () =>
			{
				sR.next = FighterCommand.Press(MoveInput.Super);
			}, () =>
			{
				if (d.SuperSequenceActive)
				{
					started = true;
				}
				return started && !d.SuperSequenceActive && V.State == FighterState.Guardia && V.StateTime > 0.4f;
			}, 14f);
			File.WriteAllText(Path.Combine(dir, "geometria.csv"), csv.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			Debug.Log("[AnimCap] " + frame + " fotogramas en " + dir);
			Time.timeScale = 1f;
			Application.Quit();
		}

		private static void Place(MatchSetup m, float gap)
		{
			Vector3 vector = Quaternion.Euler(0f, m.giro, 0f) * Vector3.right;
			m.Director.Place(m.centro - vector * gap * 0.5f, m.centro + vector * gap * 0.5f);
		}

		private IEnumerator Record(string name, Action start, Func<bool> done, float maxSeconds)
		{
			tag = name;
			int local = 0;
			Time.timeScale = 0.25f;
			Time.captureFramerate = 30;
			start();
			float lastFixed = -1f;
			float end = Time.realtimeSinceStartup + maxSeconds * 4f;
			while (Time.realtimeSinceStartup < end)
			{
				yield return new WaitForEndOfFrame();
				if (Time.fixedTime != lastFixed)
				{
					lastFixed = Time.fixedTime;
					Aim();
					yield return null;
					yield return new WaitForEndOfFrame();
					Texture2D texture2D = ScreenCapture.CaptureScreenshotAsTexture();
					File.WriteAllBytes(Path.Combine(dir, $"{name}_{local:000}.jpg"), texture2D.EncodeToJPG(85));
					UnityEngine.Object.Destroy(texture2D);
					Log(local);
					local++;
					frame++;
					bool flag;
					try
					{
						flag = done();
					}
					catch
					{
						flag = false;
					}
					if (flag)
					{
						break;
					}
				}
			}
			Time.captureFramerate = 0;
			Time.timeScale = 1f;
			yield return Wait(0.5f);
		}

		private void Aim()
		{
			Vector3 position = subject.Rig.pelvis.position;
			Vector3 vector = rival.Position - subject.Position;
			vector.y = 0f;
			vector.Normalize();
			Vector3 vector2 = Vector3.Cross(Vector3.up, vector);
			Vector3 vector3 = new Vector3(position.x, subject.Position.y + 1f, position.z);
			side.transform.position = vector3 + vector2 * 3.6f + Vector3.up * 0.15f;
			side.transform.LookAt(vector3);
			quarter.transform.position = vector3 + (-vector * 0.45f - vector2 * 0.9f).normalized * 3.6f + Vector3.up * 0.5f;
			quarter.transform.LookAt(vector3);
		}

		private void Log(int local)
		{
			RobotRig rig = subject.Rig;
			_ = Quaternion.Euler(0f, subject.Yaw, 0f) * Vector3.forward;
			Vector3 right = Quaternion.Euler(0f, subject.Yaw, 0f) * Vector3.right;
			(float, float) tuple = Leg(rig.musloL, rig.piernaL, rig.pieL);
			(float, float) tuple2 = Leg(rig.musloR, rig.piernaR, rig.pieR);
			float y = subject.Position.y;
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			csv.AppendLine(string.Join(";", tag, local.ToString(invariantCulture), subject.State.ToString(), subject.StateTime.ToString("0.000", invariantCulture), tuple.Item1.ToString("0.0", invariantCulture), tuple2.Item1.ToString("0.0", invariantCulture), tuple.Item2.ToString("0.0", invariantCulture), tuple2.Item2.ToString("0.0", invariantCulture), (rig.pieL.position.y - y).ToString("0.000", invariantCulture), (rig.pieR.position.y - y).ToString("0.000", invariantCulture), (rig.pelvis.position.y - y).ToString("0.000", invariantCulture), (subject.Poser.MaxRigidOffsetError() * 1000f).ToString("0.0", invariantCulture), (GeometriaQA.PuntoMasBajo(subject, y, out var pieza) * 100f).ToString("0.0", invariantCulture), pieza, Time.fixedTime.ToString("0.000", invariantCulture)));
			(float flex, float plane) Leg(Transform th, Transform sh, Transform ft)
			{
				Vector3 vector = sh.position - th.position;
				Vector3 to = ft.position - sh.position;
				return (flex: Vector3.Angle(vector, to), plane: TwoBoneIK.KneeTwist(th.position, sh.position, ft.position, right));
			}
		}
	}
}
