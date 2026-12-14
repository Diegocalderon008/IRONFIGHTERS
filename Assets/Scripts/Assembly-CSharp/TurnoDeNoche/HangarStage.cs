using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	[DefaultExecutionOrder(-10)]
	public sealed class HangarStage : MonoBehaviour
	{
		public enum Plano
		{
			Principal = 0,
			Seleccion = 1,
			Arena = 2,
			Ajustes = 3
		}

		private sealed class Figura
		{
			public RobotData data;

			public GameObject go;

			public RobotPoser poser;

			public RobotRig rig;

			public Transform pedestal;

			public string prefijo;

			public string paso;

			public string superClip;

			public string[] showClips;

			public MoveData[] showMoves;

			public int showIndex;

			public float actionEnd = -1f;

			public bool inSuper;

			public float superStart;

			public int soundCue;

			public int fxCue;

			public float nextSuper;

			public float lockUntil;

			public float whooshAt = -1f;

			public string whoosh;

			public float light = 0.5f;

			public float lightTarget = 0.5f;

			public float baseFoco = -1f;

			public Color ringBase;

			public bool hasRing;

			public float bootAt;

			public bool booted;

			public float ojos = 1f;

			public float halfWidth = 0.6f;

			public AudioHub.LoopHandle motor;

			public Action<bool, float, Vector3> onStep;

			public MenuPose pose;
		}

		[Header("Robots (índice = índice del catálogo)")]
		public Transform[] pedestales = new Transform[2];

		[Tooltip("Foco principal de cada pedestal: sube con la selección.")]
		public Light[] focos = Array.Empty<Light>();

		[Tooltip("Anillo emisivo de cada pedestal.")]
		public Renderer[] anillos = Array.Empty<Renderer>();

		[Header("Cámara")]
		public Camera camara;

		public Transform camPrincipal;

		public Transform camSeleccion;

		public Transform camArena;

		public Transform camAjustes;

		[Range(0f, 0.4f)]
		public float derivaMetros = 0.1f;

		[Tooltip("Segundos aproximados de cada transición entre anclas.")]
		[Range(0.1f, 2f)]
		public float suavizado = 0.55f;

		[Header("Ambiente")]
		public string ambiente = "Amb_Taller";

		[Range(0f, 1f)]
		public float volumenAmbiente = 0.3f;

		[Tooltip("Cada cuántos segundos (aprox.) se repite la demostración del súper en la selección.")]
		public float periodoSuper = 4f;

		private Figura[] figuras = Array.Empty<Figura>();

		private Dictionary<int, Figura>[] pool = Array.Empty<Dictionary<int, Figura>>();

		private int prewarmPed;

		private int prewarmIdx;

		private float nextPrewarm;

		private MaterialPropertyBlock mpb;

		private Plano plano;

		private Vector3 camPos;

		private Vector3 camVel;

		private Vector3 fallbackPos;

		private Quaternion camRot;

		private Quaternion fallbackRot;

		private bool camInit;

		private bool selecting;

		private int focusA = -1;

		private int focusB = -1;

		private int featured;

		private float nextFeature;

		private float pendingShowcase = -1f;

		private bool fxCuesBroken;

		private AudioHub.LoopHandle ambience;

		private bool started;

		private const float RefAspect = 1.7777778f;

		private const float IntroSeconds = 3.2f;

		private float introStart = -100f;

		[Tooltip("Retroceso máximo de la cámara (m) para encuadrar los robots entre las fichas de la selección; el resto se consigue abriendo el campo.")]
		[Range(0f, 3f)]
		public float retrocesoMax = 1.2f;

		private float baseFov = -1f;

		private float fovNow;

		private float dollyNow;

		public static HangarStage Current { get; private set; }

		public int Count => figuras.Length;

		public Plano Shown => plano;

		public float SafeMargin { get; set; }

		private void Awake()
		{
			Current = this;
		}

		public void Setup(Transform j1, Transform j2, Camera cam)
		{
			pedestales = new Transform[2] { j1, j2 };
			camara = cam;
		}

		private void Start()
		{
			started = true;
			mpb = new MaterialPropertyBlock();
			if (camara == null)
			{
				camara = Camera.main;
			}
			if (camara != null)
			{
				fallbackPos = camara.transform.position;
				fallbackRot = camara.transform.rotation;
				GraphicsProfiles.ApplyToCamera(camara);
			}
			SettingsStore.Changed += OnSettingsChanged;
			GameCatalog i = GameCatalog.I;
			int num = ((i != null && pedestales != null) ? Mathf.Min(i.robots.Length, pedestales.Length) : 0);
			figuras = new Figura[num];
			pool = new Dictionary<int, Figura>[num];
			float time = Time.time;
			for (int j = 0; j < num; j++)
			{
				pool[j] = new Dictionary<int, Figura>();
				figuras[j] = Spawn(i.robots[j], pedestales[j], j, time);
				pool[j][j] = figuras[j];
			}
			nextPrewarm = time + 6f;
			if (!string.IsNullOrEmpty(ambiente))
			{
				ambience = AudioHub.I.StartLoop(ambiente, base.transform, volumenAmbiente, 1f, SoundCat.Ambiente, 0f);
			}
			featured = 0;
			nextFeature = time + 11f;
			pendingShowcase = time + 4.8f;
			introStart = Time.unscaledTime;
			UpdateCamera(0f);
		}

		private void OnDestroy()
		{
			if (Current == this)
			{
				Current = null;
			}
			SettingsStore.Changed -= OnSettingsChanged;
			List<Figura> array = new List<Figura>();
			foreach (Dictionary<int, Figura> d in pool)
			{
				if (d != null)
				{
					array.AddRange(d.Values);
				}
			}
			foreach (Figura figura in array)
			{
				if (figura != null)
				{
					if (figura.poser != null && figura.onStep != null)
					{
						figura.poser.Footstep -= figura.onStep;
					}
					if (AudioHub.Exists && figura.motor != null)
					{
						AudioHub.I.StopLoop(figura.motor);
					}
				}
			}
			if (AudioHub.Exists && ambience != null)
			{
				AudioHub.I.StopLoop(ambience);
			}
		}

		private void OnSettingsChanged()
		{
			if (camara != null)
			{
				GraphicsProfiles.ApplyToCamera(camara);
			}
		}

		private Figura Spawn(RobotData rd, Transform ped, int index, float now)
		{
			Figura f = new Figura
			{
				data = rd,
				pedestal = ped
			};
			if (rd == null || rd.prefab == null || ped == null)
			{
				return f;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(rd.prefab, ped.position, Quaternion.Euler(0f, ped.eulerAngles.y, 0f));
			gameObject.name = "Hangar_" + rd.nombre;
			Fighter component = gameObject.GetComponent<Fighter>();
			if (component != null)
			{
				component.enabled = false;
			}
			f.go = gameObject;
			f.rig = gameObject.GetComponent<RobotRig>();
			f.poser = gameObject.GetComponent<RobotPoser>();
			f.ojos = ((rd.id == "vertice") ? 0.45f : 0.75f);
			f.prefijo = (string.IsNullOrEmpty(rd.prefijoSonido) ? "Remache" : rd.prefijoSonido);
			f.paso = f.prefijo + "_Paso";
			if (f.rig != null)
			{
				f.rig.Bone("Pelvis");
			}
			if (f.poser != null)
			{
				f.pose = MenuPose.Create(f.rig, gameObject.transform, rd.id, (float)index * 2.3f);
			}
			if (f.poser != null)
			{
				f.poser.Init(rd);
				RobotAnimator anim = f.poser.Anim;
				anim.PlayLocomotion(0f);
				anim.SetLocomotion(Vector2.zero, 1f, 0f);
				f.poser.TickPose(0.37f + (float)index * 0.81f);
				f.poser.ResetPose();
				f.poser.EyeOverride = 0f;
				f.onStep = (bool left, float k, Vector3 pos) =>
				{
					OnStep(f, k, pos);
				};
				f.poser.Footstep += f.onStep;
			}
			BuildShowcase(f);
			f.halfWidth = MeasureHalfWidth(gameObject, rd);
			if (f.pose != null)
			{
				f.halfWidth = Mathf.Max(f.halfWidth, f.pose.HalfWidth);
			}
			f.bootAt = now + 0.45f + (float)index * 0.6f;
			f.nextSuper = now + 0.8f;
			return f;
		}

		private void BuildShowcase(Figura f)
		{
			RobotData data = f.data;
			string text = ((data.super != null && data.super.golpe != null) ? data.super.golpe.clip : null);
			f.superClip = (Has(f, text) ? text : null);
			string[] clips = new string[6];
			MoveData[] moves = new MoveData[6];
			int c = 0;
			AddMove(data.ligero);
			AddMove(data.pesado);
			if (f.superClip != null)
			{
				clips[c] = f.superClip;
				moves[c] = null;
				c++;
			}
			AddMove(data.patada);
			AddMove(data.tecnica);
			if (Has(f, "Intro"))
			{
				clips[c] = "Intro";
				moves[c] = null;
				c++;
			}
			f.showClips = new string[c];
			f.showMoves = new MoveData[c];
			Array.Copy(clips, f.showClips, c);
			Array.Copy(moves, f.showMoves, c);
			void AddMove(MoveData m)
			{
				if (!(m == null) && !m.IsDodge && Has(f, m.clip))
				{
					clips[c] = m.clip;
					moves[c] = m;
					c++;
				}
			}
		}

		private static bool Has(Figura f, string clip)
		{
			if (!string.IsNullOrEmpty(clip) && f.data != null)
			{
				return f.data.Clip(clip) != null;
			}
			return false;
		}

		private static float Length(Figura f, string clip)
		{
			AnimationClip animationClip = ((f.data != null) ? f.data.Clip(clip) : null);
			if (!(animationClip != null))
			{
				return 0f;
			}
			return animationClip.length;
		}

		public void SetPlano(Plano p)
		{
			plano = p;
		}

		public void Showcase()
		{
			if (selecting)
			{
				selecting = false;
				focusA = (focusB = -1);
				float time = Time.time;
				nextFeature = time + 5f;
				if (pendingShowcase < 0f)
				{
					pendingShowcase = time + 1.6f;
				}
			}
		}

		public void Select(int a, int b)
		{
			float time = Time.time;
			if (a >= 0)
			{
				Show(0, a);
			}
			if (b >= 0)
			{
				Show(1, b);
			}
			int fa = (a >= 0) ? 0 : (-1);
			int fb = (b >= 0 && figuras.Length > 1) ? 1 : (-1);
			for (int i = 0; i < figuras.Length; i++)
			{
				bool flag = selecting && (i == focusA || i == focusB);
				if ((i == fa || i == fb) && !flag && figuras[i] != null)
				{
					figuras[i].nextSuper = Mathf.Max(time + 0.55f, figuras[i].lockUntil);
				}
			}
			selecting = true;
			focusA = fa;
			focusB = fb;
			pendingShowcase = -1f;
		}

		/// <summary>Robot que se ve en el pedestal (0 = jugador 1, 1 = jugador 2 / IA).</summary>
		public RobotData DataAt(int ped)
		{
			if (ped < 0 || ped >= figuras.Length || figuras[ped] == null)
			{
				return null;
			}
			return figuras[ped].data;
		}

		/// <summary>Pone en el pedestal 'ped' el robot 'index' del catálogo con su presentación.</summary>
		public void Show(int ped, int index)
		{
			GameCatalog cat = GameCatalog.I;
			if (cat == null || ped < 0 || ped >= figuras.Length || index < 0 || index >= cat.robots.Length || cat.robots[index] == null)
			{
				return;
			}
			Figura cur = figuras[ped];
			if (cur != null && cur.data == cat.robots[index])
			{
				return;
			}
			float now = Time.time;
			if (cur != null && cur.go != null)
			{
				EndSuper(cur);
				if (cur.motor != null && AudioHub.Exists)
				{
					AudioHub.I.StopLoop(cur.motor);
					cur.motor = null;
				}
				cur.go.SetActive(false);
			}
			if (!pool[ped].TryGetValue(index, out Figura f) || f == null || f.go == null)
			{
				f = Spawn(cat.robots[index], pedestales[ped], ped, now);
				pool[ped][index] = f;
			}
			figuras[ped] = f;
			if (f.go == null)
			{
				return;
			}
			f.go.SetActive(true);
			f.go.transform.SetPositionAndRotation(pedestales[ped].position, Quaternion.Euler(0f, pedestales[ped].eulerAngles.y, 0f));
			f.actionEnd = -1f;
			f.inSuper = false;
			f.whooshAt = -1f;
			f.booted = false;
			f.bootAt = now + 0.05f;
			f.light = 1.3f;
			float intro = Length(f, "Intro");
			if (f.poser != null && intro > 0f)
			{
				f.poser.Anim.Play("Intro", 0.1f);
				f.actionEnd = now + Mathf.Max(0.4f, intro - 0.2f);
			}
			f.lockUntil = now + Mathf.Max(0.5f, intro);
			f.nextSuper = f.lockUntil + 0.6f;
			if (pedestales[ped] != null)
			{
				Fx.I.Steam(pedestales[ped].position + Vector3.up * 0.05f, Vector3.up, 0.55f);
			}
		}

		private void Prewarm(float now)
		{
			GameCatalog cat = GameCatalog.I;
			if (cat == null || now < nextPrewarm || pool.Length == 0)
			{
				return;
			}
			nextPrewarm = now + 0.35f;
			for (int guard = 0; guard < 32; guard++)
			{
				if (prewarmPed >= pool.Length)
				{
					return;
				}
				if (prewarmIdx >= cat.robots.Length)
				{
					prewarmPed++;
					prewarmIdx = 0;
					continue;
				}
				int idx = prewarmIdx++;
				if (cat.robots[idx] == null || pool[prewarmPed].ContainsKey(idx))
				{
					continue;
				}
				Figura f = Spawn(cat.robots[idx], pedestales[prewarmPed], prewarmPed, now);
				pool[prewarmPed][idx] = f;
				if (f.go != null)
				{
					f.go.SetActive(false);
				}
				return;
			}
		}

		public void Celebrate(int i)
		{
			if (i < 0 || i >= figuras.Length)
			{
				return;
			}
			Figura figura = figuras[i];
			if (!(figura.poser == null))
			{
				float time = Time.time;
				EndSuper(figura);
				float num = Length(figura, "Victoria");
				if (num > 0f)
				{
					figura.poser.Anim.Play("Victoria", 0.15f);
					figura.actionEnd = time + Mathf.Max(0.4f, num - 0.25f);
				}
				figura.whooshAt = -1f;
				figura.lockUntil = time + Mathf.Max(0.8f, num + 0.2f);
				figura.nextSuper = figura.lockUntil + 1.2f;
				figura.light = 1.4f;
				Vector3 pos = ((figura.rig != null) ? figura.rig.Center : (figura.go.transform.position + Vector3.up));
				AudioHub.I.Play(figura.prefijo + "_Victoria", pos, 0.6f, 1f, SoundCat.Efectos, 0.5f, 90);
				if (figura.rig != null && figura.rig.salidaVapor != null)
				{
					Fx.I.Steam(figura.rig.salidaVapor.position, figura.rig.salidaVapor.forward, 0.5f);
				}
				else if (figura.pedestal != null)
				{
					Fx.I.Steam(figura.pedestal.position + Vector3.up * 0.05f, Vector3.up, 0.4f);
				}
			}
		}

		public bool TagPoint(int i, float canvasScale, out Vector2 canvas)
		{
			canvas = default;
			if (camara == null || i < 0 || i >= figuras.Length || figuras[i].go == null)
			{
				return false;
			}
			Figura figura = figuras[i];
			Vector3 vector = ((figura.rig != null) ? figura.rig.HeadPos : (figura.go.transform.position + Vector3.up * figura.data.altura));
			Vector3 vector2 = camara.WorldToScreenPoint(vector + Vector3.up * 0.38f);
			if (vector2.z < 0.2f)
			{
				return false;
			}
			float num = 1f / Mathf.Max(0.01f, canvasScale);
			canvas = new Vector2(vector2.x * num, vector2.y * num);
			return true;
		}

		public bool PlatePoint(int i, float canvasScale, out Vector2 canvas)
		{
			canvas = default;
			if (camara == null || i < 0 || i >= figuras.Length || figuras[i].go == null || figuras[i].pedestal == null)
			{
				return false;
			}
			Vector3 vector = camara.WorldToScreenPoint(figuras[i].pedestal.position + new Vector3(0f, -0.27f, 0f));
			if (vector.z < 0.2f)
			{
				return false;
			}
			float num = float.MaxValue;
			for (int j = 0; j < figuras.Length; j++)
			{
				if (!(figuras[j].pedestal == null))
				{
					Vector3 vector2 = camara.WorldToScreenPoint(figuras[j].pedestal.position + new Vector3(0f, -0.27f, -1.02f));
					if (vector2.z >= 0.2f)
					{
						num = Mathf.Min(num, vector2.y);
					}
				}
			}
			if (num == float.MaxValue)
			{
				return false;
			}
			float num2 = 1f / Mathf.Max(0.01f, canvasScale);
			canvas = new Vector2(vector.x * num2, num * num2);
			return true;
		}

		public bool ScreenRect(int i, out Rect r)
		{
			r = default;
			if (camara == null || i < 0 || i >= figuras.Length || figuras[i].go == null)
			{
				return false;
			}
			Figura figura = figuras[i];
			Vector3 position = figura.go.transform.position;
			Vector3 position2 = position + Vector3.up * ((figura.data != null) ? (figura.data.altura + 0.15f) : 2.3f);
			Vector3 vector = camara.WorldToScreenPoint(position);
			Vector3 vector2 = camara.WorldToScreenPoint(position2);
			if (vector.z < 0.2f || vector2.z < 0.2f)
			{
				return false;
			}
			float num = Mathf.Abs(vector2.y - vector.y);
			float num2 = num * 0.62f;
			r = new Rect((vector.x + vector2.x) * 0.5f - num2 * 0.5f, Mathf.Min(vector.y, vector2.y), num2, num);
			return true;
		}

		private void LateUpdate()
		{
			if (started)
			{
				float dt = Mathf.Min(Time.deltaTime, 0.05f);
				float time = Time.time;
				Direct(time);
				for (int i = 0; i < figuras.Length; i++)
				{
					if (figuras[i] != null)
					{
						Tick(figuras[i], i, time, dt);
					}
				}
				Prewarm(time);
				UpdateCamera(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
			}
		}

		private void Direct(float now)
		{
			int num = figuras.Length;
			if (num == 0)
			{
				return;
			}
			if (!selecting)
			{
				if (now >= nextFeature)
				{
					featured = (featured + 1) % num;
					nextFeature = now + 6.5f;
					pendingShowcase = now + 0.7f;
				}
				if (pendingShowcase >= 0f && now >= pendingShowcase)
				{
					pendingShowcase = -1f;
					PlayShowcase(figuras[featured], now);
				}
				for (int i = 0; i < num; i++)
				{
					figuras[i].lightTarget = ((i == featured) ? 1f : 0.55f);
				}
				return;
			}
			for (int j = 0; j < num; j++)
			{
				Figura figura = figuras[j];
				bool flag = j == focusA || j == focusB;
				figura.lightTarget = (flag ? 1f : 0.38f);
				if (figura.poser == null)
				{
					continue;
				}
				if (!flag)
				{
					if (figura.actionEnd >= 0f && now >= figura.lockUntil)
					{
						ReturnToGuard(figura, 0.25f);
					}
				}
				else if (figura.actionEnd < 0f && now >= figura.nextSuper && now >= figura.lockUntil)
				{
					StartSuper(figura, now);
					figura.nextSuper = now + Mathf.Max(periodoSuper, Length(figura, figura.superClip) + 1.5f);
				}
			}
		}

		private void PlayShowcase(Figura f, float now)
		{
			if (f.poser == null || f.showClips == null || f.showClips.Length == 0 || f.actionEnd >= 0f || now < f.lockUntil)
			{
				return;
			}
			int num = f.showIndex++ % f.showClips.Length;
			string text = f.showClips[num];
			if (text == f.superClip)
			{
				StartSuper(f, now);
				return;
			}
			float num2 = Length(f, text);
			f.poser.Anim.Play(text, 0.12f);
			f.actionEnd = now + Mathf.Max(0.35f, num2 - 0.22f);
			MoveData moveData = f.showMoves[num];
			if (moveData != null)
			{
				f.whooshAt = now + ((moveData.clipAnticipacion > 0f) ? moveData.clipAnticipacion : moveData.anticipacion);
				f.whoosh = (moveData.pesado ? "Aire_Pesado" : "Aire_Ligero");
				Vector3 pos = ((f.rig != null) ? f.rig.Center : (f.go.transform.position + Vector3.up));
				AudioHub.I.Play(f.prefijo + "_Brazo", pos, moveData.pesado ? 0.45f : 0.3f, moveData.pesado ? 0.92f : 1.05f, SoundCat.Efectos, 0.6f, 140);
			}
			else
			{
				f.whooshAt = -1f;
			}
		}

		private void StartSuper(Figura f, float now)
		{
			if (f.poser == null)
			{
				return;
			}
			if (f.superClip == null)
			{
				if (f.showClips != null && f.showClips.Length != 0)
				{
					f.showIndex = 0;
					PlayShowcase(f, now);
				}
				return;
			}
			float num = Length(f, f.superClip);
			f.poser.Anim.Play(f.superClip, 0.12f);
			f.actionEnd = now + Mathf.Max(0.4f, num - 0.2f);
			f.inSuper = true;
			f.superStart = now;
			f.soundCue = 0;
			f.fxCue = 0;
			f.whooshAt = -1f;
		}

		private void EndSuper(Figura f)
		{
			if (f.inSuper)
			{
				f.inSuper = false;
				if (f.poser != null)
				{
					f.poser.ResetSuperVisuals();
				}
			}
		}

		private void ReturnToGuard(Figura f, float blend)
		{
			f.actionEnd = -1f;
			f.whooshAt = -1f;
			EndSuper(f);
			if (f.poser != null)
			{
				f.poser.Anim.PlayLocomotion(blend);
			}
		}

		private void Tick(Figura f, int i, float now, float dt)
		{
			if (f.poser == null || f.go == null)
			{
				return;
			}
			if (!f.booted && now >= f.bootAt)
			{
				Boot(f, now);
			}
			if (f.booted && f.poser.EyeOverride < f.ojos)
			{
				float num = Mathf.Clamp01((now - f.bootAt) / 0.6f);
				float num2 = ((num < 1f && Mathf.PerlinNoise(now * 31f, (float)i * 7.3f) < 0.42f) ? 0.25f : 1f);
				f.poser.EyeOverride = ((num >= 1f) ? f.ojos : (f.ojos * num * num2));
			}
			if (f.whooshAt >= 0f && now >= f.whooshAt)
			{
				f.whooshAt = -1f;
				Vector3 pos = ((f.rig != null) ? f.rig.Center : (f.go.transform.position + Vector3.up));
				AudioHub.I.Play(f.whoosh, pos, 0.5f, 1f, SoundCat.Efectos, 0.6f, 120);
			}
			if (f.inSuper)
			{
				RunCues(f, now);
			}
			if (f.actionEnd >= 0f && now >= f.actionEnd)
			{
				ReturnToGuard(f, 0.3f);
			}
			f.poser.TickPose(dt);
			f.poser.Render(0f, 0f, dt);
			if (f.pose != null)
			{
				f.pose.Apply(f.actionEnd >= 0f, f.booted ? ((now - f.bootAt) / 0.9f) : 0f, now, dt);
			}
			f.light = Mathf.MoveTowards(f.light, f.lightTarget, dt * ((f.light > 1f) ? 1.6f : 2.2f));
			if (i < focos.Length && focos[i] != null)
			{
				if (f.baseFoco < 0f)
				{
					f.baseFoco = focos[i].intensity;
				}
				focos[i].intensity = f.baseFoco * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(f.light));
			}
			if (i < anillos.Length && anillos[i] != null)
			{
				Renderer renderer = anillos[i];
				if (!f.hasRing)
				{
					Material sharedMaterial = renderer.sharedMaterial;
					f.ringBase = ((sharedMaterial != null && sharedMaterial.HasProperty("_EmissiveColor")) ? sharedMaterial.GetColor("_EmissiveColor") : Color.white);
					f.hasRing = true;
				}
				float num3 = ((f.lightTarget >= 1f) ? (0.88f + 0.12f * Mathf.Sin(now * 3.1f + (float)i)) : 1f);
				float num4 = Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(f.light)) * num3 + Mathf.Max(0f, f.light - 1f) * 2f;
				renderer.GetPropertyBlock(mpb);
				mpb.SetColor("_EmissiveColor", f.ringBase * num4);
				renderer.SetPropertyBlock(mpb);
			}
		}

		private void Boot(Figura f, float now)
		{
			f.booted = true;
			Vector3 pos = ((f.rig != null) ? f.rig.Center : (f.go.transform.position + Vector3.up));
			AudioHub.I.Play(f.prefijo + "_Arranque", pos, 0.6f, 1f, SoundCat.Efectos, 0.5f, 100);
			f.motor = AudioHub.I.StartLoop(f.prefijo + "_Motor", f.go.transform, 0.1f, 1f, SoundCat.Efectos, 0.75f);
			if (f.pedestal != null)
			{
				Fx.I.Steam(f.pedestal.position + Vector3.up * 0.05f, Vector3.up, 0.45f);
			}
			f.poser.Kick(-f.go.transform.forward, 0.25f);
		}

		private void RunCues(Figura f, float now)
		{
			SuperData super = f.data.super;
			if (super == null)
			{
				f.inSuper = false;
				return;
			}
			float num = now - f.superStart;
			SuperCue[] sonidosArranque = super.sonidosArranque;
			while (sonidosArranque != null && f.soundCue < sonidosArranque.Length && sonidosArranque[f.soundCue].t <= num)
			{
				SuperCue superCue = sonidosArranque[f.soundCue++];
				Transform transform = CueAnchor(f, superCue.hueso);
				float volume = 0.75f * ((superCue.intensidad > 0f) ? superCue.intensidad : 1f);
				AudioSource s = AudioHub.I.Play(superCue.nombre, transform.position, volume, 1f, SoundCat.Efectos, 0.6f, 60);
				AudioHub.I.Follow(s, transform);
			}
			SuperCue[] efectosArranque = super.efectosArranque;
			while (efectosArranque != null && f.fxCue < efectosArranque.Length && efectosArranque[f.fxCue].t <= num)
			{
				SuperCue cue = efectosArranque[f.fxCue++];
				if (!fxCuesBroken)
				{
					Transform transform2 = CueAnchor(f, cue.hueso);
					try
					{
						Fx.I.PlayCue(new SuperCueEvent
						{
							super = super,
							cue = cue,
							sound = false,
							owner = null,
							anchor = transform2,
							position = transform2.position,
							forward = f.go.transform.forward
						});
					}
					catch (Exception ex)
					{
						fxCuesBroken = true;
						Debug.LogWarning("Hangar: los efectos del súper no están disponibles fuera del combate (" + ex.Message + ").");
					}
				}
			}
		}

		private static Transform CueAnchor(Figura f, string bone)
		{
			Transform transform = ((f.rig != null) ? f.rig.Bone(bone) : null);
			if (transform == null && f.rig != null && bone == "SalidaVapor")
			{
				transform = f.rig.salidaVapor;
			}
			if (!(transform != null))
			{
				return f.go.transform;
			}
			return transform;
		}

		private void OnStep(Figura f, float intensity, Vector3 pos)
		{
			if (!(intensity <= 0.05f) && !(f.go == null))
			{
				AudioHub.I.Play(f.paso, pos, 0.2f + 0.35f * Mathf.Clamp01(intensity), 1f, SoundCat.Efectos, 0.6f, 150);
			}
		}

		private Transform Anchor(Plano p)
		{
			switch (p)
			{
			case Plano.Seleccion:
				if (!(camSeleccion != null))
				{
					return camPrincipal;
				}
				return camSeleccion;
			case Plano.Arena:
				if (!(camArena != null))
				{
					return camPrincipal;
				}
				return camArena;
			case Plano.Ajustes:
				if (!(camAjustes != null))
				{
					return camPrincipal;
				}
				return camAjustes;
			default:
				return camPrincipal;
			}
		}

		private void UpdateCamera(float dt)
		{
			if (!(camara == null))
			{
				Transform transform = Anchor(plano);
				Vector3 vector = ((transform != null) ? transform.position : fallbackPos);
				Quaternion quaternion = ((transform != null) ? transform.rotation : fallbackRot);
				if (baseFov < 0f)
				{
					baseFov = camara.fieldOfView;
				}
				float num = Mathf.Max(0.5f, camara.aspect);
				float tanV = Mathf.Tan(baseFov * 0.5f * (MathF.PI / 180f));
				if (num < 1.7777778f)
				{
					tanV *= 1.7777778f / num;
				}
				float dolly = 0f;
				if (plano == Plano.Seleccion && SafeMargin > 0.01f)
				{
					FitCentral(vector, quaternion, num, ref tanV, out dolly);
				}
				float b = Mathf.Clamp(2f * Mathf.Atan(tanV) * 57.29578f, 10f, 100f);
				if (!camInit || dt <= 0f)
				{
					camPos = vector;
					camRot = quaternion;
					camVel = Vector3.zero;
					fovNow = b;
					dollyNow = dolly;
					camInit = true;
				}
				else
				{
					float t = 1f - Mathf.Exp((0f - dt) * 2.2f / Mathf.Max(0.05f, suavizado));
					camPos = Vector3.SmoothDamp(camPos, vector, ref camVel, suavizado, 30f, dt);
					camRot = Quaternion.Slerp(camRot, quaternion, t);
					fovNow = Mathf.Lerp(fovNow, b, t);
					dollyNow = Mathf.Lerp(dollyNow, dolly, t);
				}
				if (Mathf.Abs(camara.fieldOfView - fovNow) > 0.001f)
				{
					camara.fieldOfView = fovNow;
				}
				float unscaledTime = Time.unscaledTime;
				Vector3 vector2 = new Vector3(Mathf.Sin(unscaledTime * 0.13f) * derivaMetros, Mathf.Sin(unscaledTime * 0.09f + 1.3f) * derivaMetros * 0.35f, Mathf.Sin(unscaledTime * 0.07f + 0.4f) * derivaMetros * 0.5f);
				Quaternion quaternion2 = Quaternion.Euler(Mathf.Sin(unscaledTime * 0.11f + 2f) * 0.3f, Mathf.Sin(unscaledTime * 0.08f) * 0.5f, 0f);
				float num2 = 1f - Mathf.Clamp01((unscaledTime - introStart) / 3.2f);
				Vector3 vector3 = camRot * Vector3.back * (dollyNow + num2 * num2 * num2 * 1.1f);
				camara.transform.SetPositionAndRotation(camPos + vector3 + camRot * vector2, camRot * quaternion2);
			}
		}

		private void FitCentral(Vector3 pos, Quaternion rot, float aspect, ref float tanV, out float dolly)
		{
			dolly = 0f;
			float num = Mathf.Clamp(1f - 2f * SafeMargin, 0.3f, 1f);
			float num2 = tanV * aspect;
			Quaternion quaternion = Quaternion.Inverse(rot);
			float num3 = 0f;
			int num4 = 0;
			for (int i = 0; i < figuras.Length; i++)
			{
				Figura figura = figuras[i];
				if (figura == null || figura.go == null)
				{
					continue;
				}
				float num5 = ((figura.data != null && figura.data.altura > 0.1f) ? figura.data.altura : 2.2f);
				for (int j = 0; j < 3; j++)
				{
					Vector3 vector = quaternion * (Base(figura) + Vector3.up * (num5 * 0.55f * (float)j) - pos);
					if (!(vector.z < 0.3f))
					{
						float num6 = Mathf.Abs(vector.x) + figura.halfWidth;
						num3 = Mathf.Max(num3, num6 / (num * num2) - vector.z);
						num4++;
					}
				}
			}
			if (num4 == 0)
			{
				return;
			}
			dolly = Mathf.Clamp(num3, 0f, retrocesoMax);
			float num7 = num2;
			for (int k = 0; k < figuras.Length; k++)
			{
				Figura figura2 = figuras[k];
				if (figura2 == null || figura2.go == null)
				{
					continue;
				}
				float num8 = ((figura2.data != null && figura2.data.altura > 0.1f) ? figura2.data.altura : 2.2f);
				for (int l = 0; l < 3; l++)
				{
					Vector3 vector2 = quaternion * (Base(figura2) + Vector3.up * (num8 * 0.55f * (float)l) - pos);
					if (!(vector2.z < 0.3f))
					{
						num7 = Mathf.Max(num7, (Mathf.Abs(vector2.x) + figura2.halfWidth) / ((vector2.z + dolly) * num));
					}
				}
			}
			tanV = Mathf.Max(tanV, num7 / aspect);
		}

		private static Vector3 Base(Figura f)
		{
			if (f.pedestal == null)
			{
				return f.go.transform.position;
			}
			Vector3 position = f.pedestal.position;
			position.y = f.go.transform.position.y;
			return position;
		}

		private static float MeasureHalfWidth(GameObject go, RobotData rd)
		{
			float num = ((rd != null && rd.altura > 0.1f) ? rd.altura : 2.2f);
			Vector3 position = go.transform.position;
			float num2 = 0f;
			bool flag = false;
			Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				if (!(renderer == null) && renderer.enabled && !(renderer is ParticleSystemRenderer) && !(renderer is TrailRenderer) && !(renderer is LineRenderer))
				{
					Bounds bounds = renderer.bounds;
					num2 = Mathf.Max(num2, Mathf.Abs(bounds.min.x - position.x), Mathf.Abs(bounds.max.x - position.x), Mathf.Abs(bounds.min.z - position.z), Mathf.Abs(bounds.max.z - position.z));
					flag = true;
				}
			}
			return Mathf.Clamp(flag ? num2 : (num * 0.3f), num * 0.15f, num * 0.45f);
		}
	}
}
