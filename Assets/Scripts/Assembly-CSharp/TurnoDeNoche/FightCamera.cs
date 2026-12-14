using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	[DefaultExecutionOrder(300)]
	[RequireComponent(typeof(Camera))]
	public sealed class FightCamera : MonoBehaviour
	{
		public enum Shot
		{
			Combate = 0,
			IntroA = 1,
			IntroB = 2,
			KO = 3
		}

		[Header("Encuadre")]
		public float fov = 36f;

		public float distanciaMin = 4.6f;

		public float distanciaMax = 11.5f;

		[Tooltip("(Heredado) altura base; el encuadre usa 'elevacion' y centra los cuerpos.")]
		public float alturaCamara = 1.55f;

		[Tooltip("(Heredado) altura de mirada sin esqueleto.")]
		public float alturaMirada = 1.12f;

		[Tooltip("Ángulo de tres cuartos respecto a la perpendicular de la línea entre luchadores (a media distancia).")]
		public float tresCuartos = 24f;

		[Tooltip("(Heredado) margen lateral; el encuadre usa 'margenCuerpo'.")]
		public float margenLateral = 1.1f;

		[Tooltip("Altura de referencia de los cuerpos si falta el esqueleto.")]
		public float alturaCuerpos = 2.75f;

		[Header("Suavizado")]
		public float suavizadoCentro = 0.14f;

		public float suavizadoDistancia = 0.3f;

		public float suavizadoGiro = 0.42f;

		public float giroMaximo = 70f;

		[Header("Obstáculos")]
		[Tooltip("Capas de escenario que tapan. Además se comprueba cualquier colisionador que no sea de un luchador.")]
		public LayerMask capasEscenario = 512;

		public float radioColision = 0.35f;

		[Header("Sacudida")]
		public float sacudidaMaxima = 0.16f;

		public float rollMaximo = 1.6f;

		[Header("Lado, encuadre y volumen")]
		[Tooltip("Grados que debe girar la línea entre luchadores respecto al lado de la cámara para cambiar de lado.")]
		public float histeresisLado = 110f;

		[Tooltip("Velocidad máxima de giro de la cámara alrededor de los luchadores (grados/s).")]
		public float giroLadoMaximo = 60f;

		[Tooltip("Ángulo de tres cuartos cuando están muy cerca (deja ver el contacto entre los dos).")]
		public float tresCuartosCerca = 14f;

		[Tooltip("Margen alrededor de cada robot (cabeza, manos, pies) que siempre queda dentro del cuadro.")]
		public float margenCuerpo = 0.4f;

		[Tooltip("Fracción del cuadro que ocupa el encuadre cómodo (el margen duro es el cuadro completo).")]
		[Range(0.6f, 1f)]
		public float encuadreComodo = 0.9f;

		[Tooltip("Elevación de la cámara sobre el punto de mira (grados).")]
		public float elevacion = 7f;

		[Tooltip("Elevación añadida cuando un obstáculo obliga a acercarse (grados).")]
		public float elevacionObstaculo = 14f;

		[Tooltip("Apertura vertical máxima cuando hay que abrir el plano para no cortar a nadie.")]
		public float fovMaximo = 68f;

		[Tooltip("Metros alrededor del ring por los que puede moverse la cámara.")]
		public float margenVolumen = 6f;

		public float sueloVolumen = 0.25f;

		public float techoVolumen = 7.5f;

		[Tooltip("Margen interior respecto al borde del suelo modelado de la arena (objeto \"Suelo\"): la cámara no sale de él.")]
		public float margenSuelo = 0.8f;

		[Tooltip("Golpe de cámara máximo (grados) en impactos fuertes; nunca acerca el zum.")]
		public float patadaMaxima = 1.5f;

		[Tooltip("Escala de la sacudida dentro de los planos de súper.")]
		public float sacudidaCine = 0.7f;

		private Fighter a;

		private Fighter b;

		private Camera cam;

		private CombatDirector dir;

		private RoundPhase lastPhase;

		private Vector3 mid;

		private Vector3 midVel;

		private float dist;

		private float distVel;

		private float sideYaw;

		private float sideVel;

		private float targetSideYaw;

		private float sideSign = 1f;

		private float tq;

		private float allowed = 999f;

		private float raise;

		private float fovOpen;

		private bool initialized;

		private bool snapNext;

		private bool snapP1Left = true;

		private Vector3 lastPa;

		private Vector3 lastPb;

		private bool havePrev;

		private float trauma;

		private float kick;

		private float kickYaw;

		private float seed;

		private Shot shot;

		private float shotTime;

		private Fighter shotTarget;

		private float shotSide = 1f;

		private float shotAllowed = 999f;

		private bool shotFresh;

		private float blendT = 1f;

		private float blendDur = 0.55f;

		private Vector3 blendPos;

		private Quaternion blendRot = Quaternion.identity;

		private float blendFov;

		private Vector3 lastPos;

		private Quaternion lastRot = Quaternion.identity;

		private float lastFov;

		private bool superMode;

		private SuperShot[] superShots;

		private int superShot = -1;

		private int superPrev = -1;

		private bool superFlip;

		private bool superPrevFlip;

		private float superAllowed = 999f;

		private bool superFresh;

		private float preSuperSideYaw;

		private float superPull;

		private float superShiftX;

		private float superShiftY;

		private MeshRenderer[] superBodyA;

		private MeshRenderer[] superBodyB;

		private Vector3[] superPoints = new Vector3[0];

		private int superPointCount;

		private const float SuperFranjas = 0.16f;

		private const float SuperAncho = 0.94f;

		private const float SuperAlto = 0.81000006f;

		private const float SuperGiroMezcla = 70f;

		private Vector3 inputFwd = Vector3.forward;

		private Vector3 inputRight = Vector3.right;

		private static readonly RaycastHit[] hits = new RaycastHit[16];

		private readonly Vector3[] corners = new Vector3[16];

		private int cornerCount;

		private float cornersMinY;

		private float cornersMaxY;

		private int fighterMask;

		private bool floorKnown;

		private float floorMinX;

		private float floorMaxX;

		private float floorMinZ;

		private float floorMaxZ;

		public static FightCamera Current { get; private set; }

		public Vector3 FlatForward
		{
			get
			{
				Vector3 vector = lastRot * Vector3.forward;
				vector.y = 0f;
				if (!(vector.sqrMagnitude > 0.0001f))
				{
					return Vector3.forward;
				}
				return vector.normalized;
			}
		}

		public Vector3 FlatRight
		{
			get
			{
				Vector3 vector = lastRot * Vector3.right;
				vector.y = 0f;
				if (!(vector.sqrMagnitude > 0.0001f))
				{
					return Vector3.right;
				}
				return vector.normalized;
			}
		}

		public Vector3 InputForward
		{
			get
			{
				RefreshInput();
				return inputFwd;
			}
		}

		public Vector3 InputRight
		{
			get
			{
				RefreshInput();
				return inputRight;
			}
		}

		public bool InCinematic
		{
			get
			{
				if (!superMode)
				{
					return shot != Shot.Combate;
				}
				return true;
			}
		}

		private int OccluderMask => (capasEscenario.value | ~fighterMask) & ~fighterMask;

		private void Awake()
		{
			Current = this;
			cam = GetComponent<Camera>();
			cam.fieldOfView = fov;
			cam.nearClipPlane = 0.1f;
			cam.farClipPlane = 400f;
			seed = UnityEngine.Random.value * 100f;
			lastPos = base.transform.position;
			lastRot = base.transform.rotation;
			lastFov = fov;
		}

		private void Start()
		{
			GraphicsProfiles.ApplyToCamera(cam);
			if ((object)dir == null && CombatDirector.Instance != null)
			{
				Bind(CombatDirector.Instance);
			}
		}

		private void OnDestroy()
		{
			Unbind();
			if (Current == this)
			{
				Current = null;
			}
		}

		public void SetTargets(Fighter first, Fighter second)
		{
			a = first;
			b = second;
			initialized = false;
			havePrev = false;
			superMode = false;
			superShots = null;
			sideSign = 1f;
			fighterMask = 4;
			if (a != null && a.gameObject.layer != 0)
			{
				fighterMask |= 1 << a.gameObject.layer;
			}
			if (b != null && b.gameObject.layer != 0)
			{
				fighterMask |= 1 << b.gameObject.layer;
			}
			FindFloor();
			Bind(CombatDirector.Instance);
		}

		private void FindFloor()
		{
			floorKnown = false;
			if (a == null || b == null)
			{
				return;
			}
			Scene scene = base.gameObject.scene;
			if (!scene.IsValid() || !scene.isLoaded)
			{
				return;
			}
			float num = 0f;
			Bounds bounds = default;
			GameObject[] rootGameObjects = scene.GetRootGameObjects();
			for (int i = 0; i < rootGameObjects.Length; i++)
			{
				MeshRenderer[] componentsInChildren = rootGameObjects[i].GetComponentsInChildren<MeshRenderer>(includeInactive: true);
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					if (!(componentsInChildren[j].gameObject.name != "Suelo"))
					{
						Bounds bounds2 = componentsInChildren[j].bounds;
						float num2 = bounds2.size.x * bounds2.size.z;
						if (num2 > num)
						{
							num = num2;
							bounds = bounds2;
						}
					}
				}
			}
			if (!(num < 60f))
			{
				float num3 = Mathf.Max(0f, margenSuelo);
				floorMinX = bounds.min.x + num3;
				floorMaxX = bounds.max.x - num3;
				floorMinZ = bounds.min.z + num3;
				floorMaxZ = bounds.max.z - num3;
				Vector3 p = ((CombatDirector.Instance != null) ? CombatDirector.Instance.Bounds.centro : ((a.transform.position + b.transform.position) * 0.5f));
				floorKnown = floorMaxX - floorMinX > 4f && floorMaxZ - floorMinZ > 4f && Inside(p, 3f);
			}
		}

		private bool Inside(Vector3 p, float clearance)
		{
			if (p.x > floorMinX + clearance && p.x < floorMaxX - clearance && p.z > floorMinZ + clearance)
			{
				return p.z < floorMaxZ - clearance;
			}
			return false;
		}

		public void AddTrauma(float amount)
		{
			float sacudida = SettingsStore.Data.sacudida;
			trauma = Mathf.Clamp01(trauma + amount * sacudida);
		}

		public void Kick(float fovDegrees)
		{
			float num = Mathf.Min(Mathf.Abs(fovDegrees), patadaMaxima) * SettingsStore.Data.sacudida;
			if (num > kick)
			{
				kick = num;
				kickYaw = UnityEngine.Random.Range(-0.5f, 0.5f);
			}
		}

		public void PlayShot(Shot s, Fighter target)
		{
			if (s != Shot.KO || shot != Shot.KO || !(target == shotTarget))
			{
				StartShot(s, target, 0.55f);
			}
		}

		public void ReturnToCombat()
		{
			if (shot != Shot.Combate || superMode)
			{
				ReturnToCombat(0.55f);
			}
		}

		public void ReturnToCombat(float blendSeconds)
		{
			bool inCinematic = InCinematic;
			superMode = false;
			superShots = null;
			shot = Shot.Combate;
			shotTarget = null;
			if (inCinematic)
			{
				BeginBlend(blendSeconds);
			}
		}

		public void CutToCombat()
		{
			superMode = false;
			superShots = null;
			shot = Shot.Combate;
			shotTarget = null;
			blendT = 1f;
			snapNext = true;
			snapP1Left = true;
		}

		private void Bind(CombatDirector d)
		{
			if ((object)dir != d)
			{
				Unbind();
				if (!(d == null))
				{
					dir = d;
					dir.SuperSequenceStarted += OnSuperSequenceStarted;
					dir.SuperSequenceEnded += OnSuperSequenceEnded;
					dir.PhaseChanged += OnPhase;
				}
			}
		}

		private void Unbind()
		{
			if ((object)dir != null)
			{
				dir.SuperSequenceStarted -= OnSuperSequenceStarted;
				dir.SuperSequenceEnded -= OnSuperSequenceEnded;
				dir.PhaseChanged -= OnPhase;
				dir = null;
			}
		}

		private void OnPhase(RoundPhase p)
		{
			if (p == RoundPhase.Intro || p == RoundPhase.Preparados || (p == RoundPhase.Combate && lastPhase != RoundPhase.Preparados))
			{
				snapNext = true;
				snapP1Left = true;
				if (superMode)
				{
					superMode = false;
					superShots = null;
				}
			}
			lastPhase = p;
		}

		private void OnSuperSequenceStarted(Fighter atk, Fighter vic, SuperData sd)
		{
			if (!(sd == null))
			{
				if (!superMode)
				{
					preSuperSideYaw = sideYaw;
				}
				superMode = true;
				superShots = ((sd.planos != null && sd.planos.Length != 0) ? sd.planos : ((sd.id == "vertice_vectorial") ? SuperTimeline.VerticePlanos() : SuperTimeline.RemachePlanos()));
				superShot = -1;
				superPrev = -1;
				superFresh = true;
				superBodyA = ((atk != null) ? atk.GetComponentsInChildren<MeshRenderer>(includeInactive: true) : null);
				superBodyB = ((vic != null) ? vic.GetComponentsInChildren<MeshRenderer>(includeInactive: true) : null);
				shot = Shot.Combate;
				shotTarget = null;
				blendT = 1f;
			}
		}

		private void OnSuperSequenceEnded(Fighter atk, Fighter vic, SuperData sd, bool ko)
		{
			if (!superMode)
			{
				return;
			}
			float num = ((sd != null && sd.vueltaCamara > 0.01f) ? sd.vueltaCamara : 0.35f);
			superMode = false;
			superShots = null;
			if (ko && vic != null)
			{
				StartShot(Shot.KO, vic, num);
				return;
			}
			sideYaw = preSuperSideYaw;
			snapNext = true;
			snapP1Left = false;
			if (CrossesFighters(atk, vic))
			{
				blendT = 1f;
			}
			else
			{
				BeginBlend(num);
			}
		}

		private bool CrossesFighters(Fighter atk, Fighter vic)
		{
			if (atk == null || vic == null)
			{
				return false;
			}
			Vector3 position = atk.transform.position;
			Vector3 position2 = vic.transform.position;
			Vector3 vector = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(position2 - position, Vector3.up));
			if (Vector3.Dot(vector, YawDir(preSuperSideYaw)) < 0f)
			{
				vector = -vector;
			}
			return Vector3.Dot(lastPos - (position + position2) * 0.5f, vector) < 0f;
		}

		private void StartShot(Shot s, Fighter target, float blend)
		{
			superMode = false;
			superShots = null;
			if (initialized)
			{
				BeginBlend(blend);
			}
			else
			{
				blendT = 1f;
			}
			shot = s;
			shotTime = 0f;
			shotTarget = target;
			shotFresh = true;
			if (s == Shot.KO && target != null)
			{
				shotSide = ChooseKOSide(target);
			}
		}

		private void BeginBlend(float seconds)
		{
			if (seconds <= 0.001f)
			{
				blendT = 1f;
				return;
			}
			blendPos = lastPos;
			blendRot = lastRot;
			blendFov = lastFov;
			blendDur = seconds;
			blendT = 0f;
		}

		private void LateUpdate()
		{
			if (a == null || b == null)
			{
				return;
			}
			if ((object)dir == null && CombatDirector.Instance != null)
			{
				Bind(CombatDirector.Instance);
			}
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			if (superMode && (dir == null || !dir.SuperSequenceActive))
			{
				superMode = false;
				superShots = null;
				snapNext = true;
				snapP1Left = false;
				sideYaw = preSuperSideYaw;
				blendT = 1f;
			}
			Vector3 position = a.transform.position;
			Vector3 position2 = b.transform.position;
			if (havePrev && !superMode && ((position - lastPa).sqrMagnitude > 1f || (position2 - lastPb).sqrMagnitude > 1f))
			{
				snapNext = true;
				snapP1Left = true;
			}
			lastPa = position;
			lastPb = position2;
			havePrev = true;
			Vector3 pos;
			Quaternion rot;
			float fovOut;
			if (superMode)
			{
				SuperPose(out pos, out rot, out fovOut);
			}
			else
			{
				UpdateCombat(position, position2, unscaledDeltaTime, out pos, out rot, out fovOut);
				if (shot != Shot.Combate)
				{
					if (shotTarget == null)
					{
						ReturnToCombat(0.3f);
					}
					else
					{
						shotTime += Time.deltaTime;
						ShotPose(unscaledDeltaTime, out pos, out rot, out fovOut);
					}
				}
			}
			if (blendT < 1f)
			{
				blendT = Mathf.Min(1f, blendT + unscaledDeltaTime / Mathf.Max(0.01f, blendDur));
				float t = blendT * blendT * (3f - 2f * blendT);
				pos = Vector3.Lerp(blendPos, pos, t);
				rot = Quaternion.Slerp(blendRot, rot, t);
				fovOut = Mathf.Lerp(blendFov, fovOut, t);
			}
			lastPos = pos;
			lastRot = rot;
			lastFov = fovOut;
			trauma = Mathf.Max(0f, trauma - unscaledDeltaTime * 1.7f);
			float num = trauma * trauma * (superMode ? sacudidaCine : 1f);
			if (num > 0.0001f)
			{
				float num2 = Time.unscaledTime * 24f + seed;
				Vector3 vector = new Vector3(Mathf.PerlinNoise(num2, 0f) - 0.5f, Mathf.PerlinNoise(0f, num2) - 0.5f, 0f) * (2f * sacudidaMaxima * num);
				pos += rot * vector;
				rot *= Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(num2, num2) - 0.5f) * 2f * rollMaximo * num);
			}
			if (kick > 0.001f)
			{
				rot *= Quaternion.Euler(0f - kick, kick * kickYaw, 0f);
				kick = Mathf.MoveTowards(kick, 0f, unscaledDeltaTime * (4f + kick * 9f));
			}
			cam.fieldOfView = fovOut;
			base.transform.SetPositionAndRotation(pos, rot);
		}

		private static Vector3 YawDir(float yawDeg)
		{
			float f = yawDeg * (MathF.PI / 180f);
			return new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
		}

		private static float YawOf(Vector3 v)
		{
			return Mathf.Atan2(v.x, v.z) * 57.29578f;
		}

		private static float Damp(float from, float to, float tau, float dt)
		{
			if (!(tau <= 0.0001f))
			{
				return Mathf.Lerp(from, to, 1f - Mathf.Exp((0f - dt) / tau));
			}
			return to;
		}

		private void UpdateCombat(Vector3 pa, Vector3 pb, float dt, out Vector3 pos, out Quaternion rot, out float fovOut)
		{
			Vector3 vector = pb - pa;
			vector.y = 0f;
			float magnitude = vector.magnitude;
			Vector3 vector2 = ((magnitude > 0.01f) ? (vector / magnitude) : Vector3.right);
			Vector3 vector3 = new Vector3(vector2.z, 0f, 0f - vector2.x);
			BuildCorners(a, b);
			Vector3 target = (pa + pb) * 0.5f;
			target.y = ((cornerCount > 0) ? ((cornersMinY + cornersMaxY) * 0.5f) : alturaMirada);
			if (!initialized)
			{
				initialized = true;
				snapNext = true;
				snapP1Left = true;
			}
			bool flag = snapNext;
			snapNext = false;
			if (flag)
			{
				if (snapP1Left)
				{
					sideSign = 1f;
				}
				else
				{
					sideSign = ((Vector3.Dot(vector3, YawDir(sideYaw)) >= 0f) ? 1f : (-1f));
				}
				targetSideYaw = YawOf(vector3 * sideSign);
			}
			else if (magnitude > 0.25f)
			{
				if (Vector3.Dot(vector3 * sideSign, YawDir(sideYaw)) < Mathf.Cos(histeresisLado * (MathF.PI / 180f)))
				{
					sideSign = 0f - sideSign;
				}
				targetSideYaw = YawOf(vector3 * sideSign);
			}
			float target2 = Mathf.Lerp(tresCuartosCerca, tresCuartos, Mathf.InverseLerp(1.6f, 4.5f, magnitude));
			if (flag)
			{
				mid = target;
				midVel = Vector3.zero;
				sideYaw = targetSideYaw;
				sideVel = 0f;
				tq = target2;
			}
			else
			{
				mid = Vector3.SmoothDamp(mid, target, ref midVel, suavizadoCentro, float.PositiveInfinity, dt);
				sideYaw = Mathf.SmoothDampAngle(sideYaw, targetSideYaw, ref sideVel, suavizadoGiro, Mathf.Min(giroMaximo, giroLadoMaximo), dt);
				tq = Mathf.MoveTowards(tq, target2, 10f * dt);
			}
			Vector3 vector4 = YawDir(sideYaw + tq);
			float f = elevacion * (MathF.PI / 180f);
			float f2 = (elevacion + raise * elevacionObstaculo) * (MathF.PI / 180f);
			Vector3 vector5 = vector4 * Mathf.Cos(f) + Vector3.up * Mathf.Sin(f);
			Vector3 vector6 = vector4 * Mathf.Cos(f2) + Vector3.up * Mathf.Sin(f2);
			Vector3 vector7 = -vector6;
			Vector3 normalized = Vector3.Cross(Vector3.up, vector7).normalized;
			Vector3 up = Vector3.Cross(vector7, normalized);
			Vector3 vector8 = mid;
			float num = ((cam.aspect > 0.1f) ? cam.aspect : 1.7777778f);
			float num2 = Mathf.Tan(fov * 0.5f * (MathF.PI / 180f));
			float tanH = num2 * num;
			float value = RequiredDistance(vector8, normalized, up, vector7, tanH, num2, encuadreComodo);
			float num3 = RequiredDistance(vector8, normalized, up, vector7, tanH, num2, 1f);
			float target3 = Mathf.Clamp(value, distanciaMin, distanciaMax);
			float num4 = distanciaMax * 1.6f;
			if (flag)
			{
				dist = Mathf.Max(target3, Mathf.Min(num3, num4));
				distVel = 0f;
			}
			else
			{
				dist = Mathf.SmoothDamp(dist, target3, ref distVel, suavizadoDistancia, float.PositiveInfinity, dt);
				if (dist < num3)
				{
					dist = Mathf.Min(num3, num4);
					if (distVel < 0f)
					{
						distVel = 0f;
					}
				}
			}
			float num5 = ObstacleLimit(vector8, vector5, dist, radioColision);
			num5 = Mathf.Min(num5, ObstacleLimit(vector8, vector6, dist, radioColision * 0.7f));
			Vector3 camPos = vector8 + vector5 * dist;
			num5 = Mathf.Min(num5, ChestLimit(a, camPos, dist), ChestLimit(b, camPos, dist));
			num5 = Mathf.Min(num5, VolumeExit(vector8, vector6) - 0.2f);
			float num6 = Mathf.Min(num5, dist + 0.5f);
			if (flag)
			{
				allowed = num6;
			}
			else
			{
				allowed = ((num6 < allowed) ? Damp(allowed, num6, 0.09f, dt) : Damp(allowed, num6, 0.45f, dt));
			}
			float num7 = Mathf.Max(1.2f, Mathf.Min(dist, allowed));
			float num8 = Mathf.Clamp01((dist - num7) / Mathf.Max(0.5f, dist * 0.45f));
			raise = (flag ? num8 : Damp(raise, num8, 0.35f, dt));
			float f3 = FovTanNeeded(vector8, normalized, up, vector7, num7, num, 1f);
			float num9 = Mathf.Clamp(2f * Mathf.Atan(f3) * 57.29578f, fov, fovMaximo) - fov;
			fovOpen = ((flag || num9 > fovOpen) ? num9 : Damp(fovOpen, num9, 0.4f, dt));
			pos = vector8 + vector6 * num7;
			rot = Quaternion.LookRotation(vector7, Vector3.up);
			fovOut = fov + fovOpen;
		}

		private void BuildCorners(Fighter f1, Fighter f2)
		{
			cornerCount = 0;
			cornersMinY = float.MaxValue;
			cornersMaxY = float.MinValue;
			if (f1 != null)
			{
				AddBox(f1);
			}
			if (f2 != null)
			{
				AddBox(f2);
			}
			if (cornerCount == 0)
			{
				cornersMinY = 0f;
				cornersMaxY = alturaCuerpos;
			}
		}

		private void AddBox(Fighter f)
		{
			Vector3 position = f.transform.position;
			float num = ((f.data != null) ? f.data.altura : (alturaCuerpos - margenCuerpo));
			float num2 = ((f.data != null) ? Mathf.Max(0.3f, f.data.radioCuerpo) : 0.5f);
			Vector3 min = new Vector3(position.x - num2, position.y, position.z - num2);
			Vector3 max = new Vector3(position.x + num2, position.y + num, position.z + num2);
			RobotRig rig = f.Rig;
			if (rig != null)
			{
				Grow(rig.cabeza, ref min, ref max);
				Grow(rig.manoL, ref min, ref max);
				Grow(rig.manoR, ref min, ref max);
				Grow(rig.pieL, ref min, ref max);
				Grow(rig.pieR, ref min, ref max);
				Grow(rig.puntaL, ref min, ref max);
				Grow(rig.puntaR, ref min, ref max);
				Grow(rig.pelvis, ref min, ref max);
				if (rig.cabeza != null)
				{
					max.y = Mathf.Max(max.y, rig.cabeza.position.y + 0.28f);
				}
			}
			float num3 = margenCuerpo;
			min.x -= num3;
			min.z -= num3;
			min.y = Mathf.Min(min.y, position.y) - 0.15f;
			max.x += num3;
			max.z += num3;
			max.y += num3;
			if (min.y < cornersMinY)
			{
				cornersMinY = min.y;
			}
			if (max.y > cornersMaxY)
			{
				cornersMaxY = max.y;
			}
			for (int i = 0; i < 8; i++)
			{
				if (cornerCount >= corners.Length)
				{
					break;
				}
				corners[cornerCount++] = new Vector3(((i & 1) == 0) ? min.x : max.x, ((i & 2) == 0) ? min.y : max.y, ((i & 4) == 0) ? min.z : max.z);
			}
		}

		private static void Grow(Transform t, ref Vector3 min, ref Vector3 max)
		{
			if (!(t == null))
			{
				Vector3 position = t.position;
				min = Vector3.Min(min, position);
				max = Vector3.Max(max, position);
			}
		}

		private float RequiredDistance(Vector3 look, Vector3 right, Vector3 up, Vector3 fwd, float tanH, float tanV, float k)
		{
			float num = 0f;
			float num2 = 1f / Mathf.Max(0.0001f, tanH * k);
			float num3 = 1f / Mathf.Max(0.0001f, tanV * k);
			for (int i = 0; i < cornerCount; i++)
			{
				Vector3 lhs = corners[i] - look;
				float f = Vector3.Dot(lhs, right);
				float f2 = Vector3.Dot(lhs, up);
				float num4 = Vector3.Dot(lhs, fwd);
				float num5 = Mathf.Max(Mathf.Abs(f) * num2, Mathf.Abs(f2) * num3) - num4;
				if (num5 > num)
				{
					num = num5;
				}
			}
			return num;
		}

		private float FovTanNeeded(Vector3 look, Vector3 right, Vector3 up, Vector3 fwd, float d, float aspect, float k)
		{
			float num = 0f;
			for (int i = 0; i < cornerCount; i++)
			{
				Vector3 lhs = corners[i] - look;
				float f = Vector3.Dot(lhs, right);
				float f2 = Vector3.Dot(lhs, up);
				float num2 = Vector3.Dot(lhs, fwd);
				float num3 = Mathf.Max(0.3f, num2 + d);
				float num4 = Mathf.Max(Mathf.Abs(f2), Mathf.Abs(f) / aspect) / (num3 * k);
				if (num4 > num)
				{
					num = num4;
				}
			}
			return num;
		}

		private float ObstacleLimit(Vector3 from, Vector3 dirN, float maxDist, float radius)
		{
			float num = CastDistance(from, dirN, maxDist + 0.4f, radius);
			if (!(num < float.PositiveInfinity))
			{
				return float.PositiveInfinity;
			}
			return Mathf.Max(0.5f, num - 0.25f);
		}

		private float CastDistance(Vector3 from, Vector3 dirN, float maxDist, float radius)
		{
			if (maxDist <= 0.01f)
			{
				return float.PositiveInfinity;
			}
			int num = Physics.SphereCastNonAlloc(from, radius, dirN, hits, maxDist, OccluderMask, QueryTriggerInteraction.Ignore);
			float num2 = float.PositiveInfinity;
			for (int i = 0; i < num; i++)
			{
				RaycastHit raycastHit = hits[i];
				if (!(raycastHit.distance <= 0f) && !(raycastHit.normal.y > 0.75f) && raycastHit.distance < num2)
				{
					num2 = raycastHit.distance;
				}
			}
			return num2;
		}

		private float ChestLimit(Fighter f, Vector3 camPos, float camDist)
		{
			if (f == null)
			{
				return float.PositiveInfinity;
			}
			Vector3 vector = f.transform.position + Vector3.up * ((f.data != null) ? (f.data.altura * 0.55f) : 1.2f);
			Vector3 vector2 = camPos - vector;
			float magnitude = vector2.magnitude;
			if (magnitude < 0.5f)
			{
				return float.PositiveInfinity;
			}
			float num = CastDistance(vector, vector2 / magnitude, magnitude, radioColision * 0.5f);
			if (num == float.PositiveInfinity)
			{
				return float.PositiveInfinity;
			}
			return Mathf.Max(0.5f, camDist * (num / magnitude) - 0.3f);
		}

		private float VolumeExit(Vector3 from, Vector3 dirN)
		{
			float num = float.PositiveInfinity;
			bool flag = false;
			if (dir != null)
			{
				ArenaBounds bounds = dir.Bounds;
				if (bounds.mitad.x > 0.01f && bounds.mitad.y > 0.01f)
				{
					Vector3 vector = bounds.ToLocal(from);
					Vector3 vector2 = Quaternion.Inverse(Quaternion.Euler(0f, bounds.giro, 0f)) * dirN;
					float num2 = bounds.mitad.x + margenVolumen;
					float num3 = bounds.mitad.y + margenVolumen;
					float num4 = sueloVolumen;
					float num5 = techoVolumen;
					vector.y = from.y;
					if (Mathf.Abs(vector.x) <= num2 && Mathf.Abs(vector.z) <= num3 && vector.y >= num4 - 0.5f && vector.y <= num5)
					{
						flag = true;
						if (vector2.x > 0.0001f)
						{
							num = Mathf.Min(num, (num2 - vector.x) / vector2.x);
						}
						else if (vector2.x < -0.0001f)
						{
							num = Mathf.Min(num, (0f - num2 - vector.x) / vector2.x);
						}
						if (vector2.z > 0.0001f)
						{
							num = Mathf.Min(num, (num3 - vector.z) / vector2.z);
						}
						else if (vector2.z < -0.0001f)
						{
							num = Mathf.Min(num, (0f - num3 - vector.z) / vector2.z);
						}
						if (vector2.y > 0.0001f)
						{
							num = Mathf.Min(num, (num5 - vector.y) / vector2.y);
						}
						else if (vector2.y < -0.0001f)
						{
							num = Mathf.Min(num, (num4 - vector.y) / vector2.y);
						}
					}
				}
			}
			if (floorKnown && from.x > floorMinX && from.x < floorMaxX && from.z > floorMinZ && from.z < floorMaxZ)
			{
				flag = true;
				if (dirN.x > 0.0001f)
				{
					num = Mathf.Min(num, (floorMaxX - from.x) / dirN.x);
				}
				else if (dirN.x < -0.0001f)
				{
					num = Mathf.Min(num, (floorMinX - from.x) / dirN.x);
				}
				if (dirN.z > 0.0001f)
				{
					num = Mathf.Min(num, (floorMaxZ - from.z) / dirN.z);
				}
				else if (dirN.z < -0.0001f)
				{
					num = Mathf.Min(num, (floorMinZ - from.z) / dirN.z);
				}
			}
			if (!flag)
			{
				return float.PositiveInfinity;
			}
			return Mathf.Max(0f, num);
		}

		private float ShotFreeFraction(Vector3 look, Vector3 pos, Vector3 subject)
		{
			Vector3 vector = pos - look;
			float magnitude = vector.magnitude;
			if (magnitude < 0.05f)
			{
				return 1f;
			}
			Vector3 dirN = vector / magnitude;
			float num = Mathf.Min(VolumeExit(look, dirN), CastDistance(look, dirN, magnitude, 0.2f));
			Vector3 vector2 = pos - subject;
			float magnitude2 = vector2.magnitude;
			if (magnitude2 > 0.3f)
			{
				float num2 = CastDistance(subject, vector2 / magnitude2, magnitude2, 0.12f);
				if (num2 < magnitude2)
				{
					num = Mathf.Min(num, magnitude * (num2 / magnitude2));
				}
			}
			return num / magnitude;
		}

		private Vector3 ClampShot(Vector3 look, Vector3 pos, ref float smoothed, ref bool fresh, float dt)
		{
			Vector3 vector = pos - look;
			float magnitude = vector.magnitude;
			if (magnitude < 0.05f)
			{
				return pos;
			}
			Vector3 vector2 = vector / magnitude;
			float num = Mathf.Min(VolumeExit(look, vector2) - 0.15f, CastDistance(look, vector2, magnitude + 0.3f, 0.22f) - 0.3f);
			num = Mathf.Min(num, magnitude + 0.5f);
			if (fresh)
			{
				smoothed = num;
				fresh = false;
			}
			else
			{
				smoothed = ((num < smoothed) ? Damp(smoothed, num, 0.08f, dt) : Damp(smoothed, num, 0.4f, dt));
			}
			float num2 = Mathf.Clamp(Mathf.Min(magnitude, smoothed), Mathf.Min(0.8f, magnitude), magnitude);
			return look + vector2 * num2;
		}

		private void ShotPose(float dt, out Vector3 pos, out Quaternion rot, out float fovOut)
		{
			Transform transform = shotTarget.transform;
			float num = ((shotTarget.data != null) ? shotTarget.data.altura : 2.2f);
			fovOut = fov;
			Shot shot = this.shot;
			Vector3 look;
			if ((uint)(shot - 1) <= 1u)
			{
				float t = Mathf.Clamp01(shotTime / 2.1f);
				Vector3 vector = transform.position + Vector3.up * (num * 0.62f);
				float y = Mathf.Lerp(-38f, 22f, t);
				Vector3 vector2 = Quaternion.Euler(0f, y, 0f) * transform.forward;
				float num2 = Mathf.Lerp(3.4f, 2.9f, t);
				pos = vector + vector2 * num2 + Vector3.up * Mathf.Lerp(-0.55f, 0.15f, t);
				look = vector + Vector3.up * 0.1f;
				pos = ClampShot(look, pos, ref shotAllowed, ref shotFresh, dt);
			}
			else
			{
				float k = Mathf.Clamp01(shotTime / 1.8f);
				KOPoseRaw(shotTarget, shotSide, k, out pos, out look, out var other);
				BuildCorners(shotTarget, other);
				Vector3 normalized = (look - pos).normalized;
				Vector3 normalized2 = Vector3.Cross(Vector3.up, normalized).normalized;
				Vector3 up = Vector3.Cross(normalized, normalized2);
				float num3 = ((cam.aspect > 0.1f) ? cam.aspect : 1.7777778f);
				float num4 = fov + 2f;
				float num5 = Mathf.Tan(num4 * 0.5f * (MathF.PI / 180f));
				float num6 = RequiredDistance(look, normalized2, up, normalized, num5 * num3, num5, 0.95f);
				float num7 = Vector3.Distance(look, pos);
				if (num6 > num7)
				{
					pos = look - normalized * Mathf.Min(num6, num7 + 4f);
				}
				pos = ClampShot(look, pos, ref shotAllowed, ref shotFresh, dt);
				float d = Vector3.Distance(look, pos);
				float f = FovTanNeeded(look, normalized2, up, normalized, d, num3, 0.95f);
				fovOut = Mathf.Clamp(2f * Mathf.Atan(f) * 57.29578f, num4, fovMaximo);
			}
			Vector3 forward = look - pos;
			rot = ((forward.sqrMagnitude > 1E-06f) ? Quaternion.LookRotation(forward, Vector3.up) : lastRot);
		}

		private static void KOPoseRaw(Fighter loser, float side, float k, out Vector3 pos, out Vector3 look, out Fighter other)
		{
			Vector3 position = loser.transform.position;
			other = loser.Opponent;
			Vector3 vector = ((other != null) ? (other.transform.position - position) : loser.Forward);
			vector.y = 0f;
			float magnitude = vector.magnitude;
			vector = ((magnitude > 0.05f) ? (vector / magnitude) : loser.Forward);
			if (other != null && magnitude > 4.5f)
			{
				other = null;
			}
			Vector3 vector2 = new Vector3(vector.z, 0f, 0f - vector.x) * side;
			float t = k * k * (3f - 2f * k);
			look = position + Vector3.up * 0.75f + vector * (Mathf.Min(magnitude, 3.5f) * 0.3f);
			pos = position + vector2 * Mathf.Lerp(4.4f, 3.5f, t) - vector * Mathf.Lerp(1.3f, 0.8f, t) + Vector3.up * Mathf.Lerp(1.9f, 1.35f, t);
		}

		private float ChooseKOSide(Fighter loser)
		{
			Vector3 position = loser.transform.position;
			Fighter opponent = loser.Opponent;
			Vector3 vector = ((opponent != null) ? (opponent.transform.position - position) : loser.Forward);
			vector.y = 0f;
			vector = ((vector.sqrMagnitude > 0.0025f) ? vector.normalized : loser.Forward);
			float num = ((Vector3.Dot(new Vector3(vector.z, 0f, 0f - vector.x), lastPos - position) >= 0f) ? 1f : (-1f));
			Vector3 subject = position + Vector3.up * 0.8f;
			KOPoseRaw(loser, num, 1f, out var pos, out var look, out var other);
			float num2 = ShotFreeFraction(look, pos, subject);
			if (num2 >= 0.98f)
			{
				return num;
			}
			KOPoseRaw(loser, 0f - num, 1f, out var pos2, out var look2, out other);
			if (!(ShotFreeFraction(look2, pos2, subject) > num2 + 0.05f))
			{
				return num;
			}
			return 0f - num;
		}

		private int ShotIndexAt(float t)
		{
			int result = 0;
			for (int i = 0; i < superShots.Length; i++)
			{
				if (superShots[i].t <= t)
				{
					result = i;
				}
			}
			return result;
		}

		private void EvalShot(int i, bool flip, float t, out Vector3 pos, out Vector3 look, out float fovOut)
		{
			SuperShot superShot = superShots[i];
			float num = Mathf.Max(0f, t - superShot.t);
			Vector3 local = superShot.posicion + superShot.deriva * num;
			Vector3 local2 = superShot.mira + superShot.deriva * num;
			if (flip)
			{
				local.x = 2f * local2.x - local.x;
				local.z = 2f * local2.z - local.z;
			}
			pos = dir.AnchorToWorld(local);
			look = dir.AnchorToWorld(local2);
			fovOut = ((superShot.fov > 1f) ? superShot.fov : fov);
		}

		private Vector3 FightersCenter()
		{
			Vector3 obj = ((a.Rig != null) ? a.Rig.Center : (a.transform.position + Vector3.up));
			Vector3 vector = ((b.Rig != null) ? b.Rig.Center : (b.transform.position + Vector3.up));
			return (obj + vector) * 0.5f + Vector3.up * 0.2f;
		}

		private float SuperShotFree(int i, bool flip, Vector3 subject)
		{
			float t = superShots[i].t;
			float num = ((cam.aspect > 0.1f && cam.aspect < 1.65f) ? 1.25f : 1.05f);
			EvalShot(i, flip, t, out var pos, out var look, out var fovOut);
			EvalShot(i, flip, t + 0.35f, out var pos2, out var look2, out fovOut);
			return Mathf.Min(ShotFreeFraction(look, look + (pos - look) * num, subject), ShotFreeFraction(look2, look2 + (pos2 - look2) * num, subject));
		}

		private Vector3 ShotView(int i)
		{
			EvalShot(i, flip: false, superShots[i].t, out var pos, out var look, out var _);
			Vector3 vector = look - pos;
			vector.y = 0f;
			if (!(vector.sqrMagnitude > 1E-06f))
			{
				return Vector3.forward;
			}
			return vector.normalized;
		}

		private bool DecideFlip(int i, bool blends)
		{
			Vector3 vector = ShotView(i);
			Vector3 rhs = Quaternion.Euler(0f, dir.Bounds.giro, 0f) * Vector3.forward;
			float num = Vector3.Dot(vector, rhs);
			for (int j = i + 1; j < superShots.Length && !superShots[j].corte && superShots[j].mezcla > 0.001f; j++)
			{
				float num2 = Vector3.Dot(ShotView(j), rhs);
				if (Mathf.Abs(num2) > Mathf.Abs(num))
				{
					num = num2;
				}
			}
			bool flag = (blends ? superFlip : ((!(Mathf.Abs(num) > 0.25f)) ? (Vector3.Dot(Vector3.Cross(Vector3.up, vector), lastRot * Vector3.right) < 0f) : (num < 0f)));
			Vector3 subject = FightersCenter();
			float num3 = SuperShotFree(i, flag, subject);
			if (num3 >= 0.98f)
			{
				return flag;
			}
			if (!(SuperShotFree(i, !flag, subject) > num3 + 0.05f))
			{
				return flag;
			}
			return !flag;
		}

		private void AddBodyPoints(Fighter owner, MeshRenderer[] parts)
		{
			if (parts == null || owner == null)
			{
				return;
			}
			foreach (MeshRenderer meshRenderer in parts)
			{
				if (meshRenderer == null || !meshRenderer.enabled || !meshRenderer.gameObject.activeInHierarchy || !meshRenderer.transform.IsChildOf(owner.transform))
				{
					continue;
				}
				Bounds localBounds = meshRenderer.localBounds;
				Matrix4x4 localToWorldMatrix = meshRenderer.localToWorldMatrix;
				Vector3 min = localBounds.min;
				Vector3 max = localBounds.max;
				for (int j = 0; j < 8; j++)
				{
					if (superPointCount >= superPoints.Length)
					{
						break;
					}
					superPoints[superPointCount++] = localToWorldMatrix.MultiplyPoint3x4(new Vector3(((j & 1) == 0) ? min.x : max.x, ((j & 2) == 0) ? min.y : max.y, ((j & 4) == 0) ? min.z : max.z));
				}
			}
		}

		private void BuildSuperPoints()
		{
			int num = ((superBodyA != null) ? superBodyA.Length : 0);
			int num2 = ((superBodyB != null) ? superBodyB.Length : 0);
			int num3 = Mathf.Max(16, (num + num2) * 8);
			if (superPoints.Length < num3)
			{
				superPoints = new Vector3[num3];
			}
			superPointCount = 0;
			AddBodyPoints(dir.SuperAttacker, superBodyA);
			AddBodyPoints(dir.SuperVictim, superBodyB);
			if (superPointCount <= 0)
			{
				BuildCorners(a, b);
				for (int i = 0; i < cornerCount; i++)
				{
					superPoints[superPointCount++] = corners[i];
				}
			}
		}

		private static Vector4 FrameLimits(Vector3[] pts, int n, Vector3 look, Vector3 right, Vector3 up, Vector3 fwd, float tanH, float tanV)
		{
			Vector4 result = new Vector4(float.MinValue, float.MinValue, float.MinValue, float.MinValue);
			for (int i = 0; i < n; i++)
			{
				Vector3 lhs = pts[i] - look;
				float num = Vector3.Dot(lhs, right);
				float num2 = Vector3.Dot(lhs, up);
				float num3 = Vector3.Dot(lhs, fwd);
				result.x = Mathf.Max(result.x, num - tanH * num3);
				result.y = Mathf.Max(result.y, 0f - num - tanH * num3);
				result.z = Mathf.Max(result.z, num2 - tanV * num3);
				result.w = Mathf.Max(result.w, 0f - num2 - tanV * num3);
			}
			return result;
		}

		private static float FrameTan(Vector3[] pts, int n, Vector3 eye, Vector3 right, Vector3 up, Vector3 fwd, float aspect)
		{
			float result = 0f;
			for (int i = 0; i < n; i++)
			{
				Vector3 lhs = pts[i] - eye;
				float num = Mathf.Max(0.3f, Vector3.Dot(lhs, fwd));
				float num2 = Mathf.Abs(Vector3.Dot(lhs, right)) / (aspect * 0.94f);
				float num3 = Mathf.Abs(Vector3.Dot(lhs, up)) / 0.81000006f;
				result = Mathf.Max(result, Mathf.Max(num2, num3) / num);
			}
			return result;
		}

		private void FrameSuper(Vector3 look, ref Vector3 pos, ref float fovOut, float dt)
		{
			Vector3 vector = look - pos;
			float magnitude = vector.magnitude;
			if (!(magnitude < 0.05f))
			{
				Vector3 vector2 = vector / magnitude;
				Vector3 normalized = Vector3.Cross(Vector3.up, vector2).normalized;
				Vector3 vector3 = Vector3.Cross(vector2, normalized);
				float num = ((cam.aspect > 0.1f) ? cam.aspect : 1.7777778f);
				float num2 = Mathf.Tan(fovOut * 0.5f * (MathF.PI / 180f)) * 0.81000006f;
				float num3 = Mathf.Tan(fovOut * 0.5f * (MathF.PI / 180f)) * num * 0.94f;
				BuildSuperPoints();
				Vector4 vector4 = FrameLimits(superPoints, superPointCount, look, normalized, vector3, vector2, num3, num2);
				float num4 = Mathf.Max((vector4.x + vector4.y) / (2f * num3), (vector4.z + vector4.w) / (2f * num2));
				float num5 = Mathf.Max(0f, num4 - magnitude);
				superPull = (superFresh ? num5 : Mathf.Max(num5, Damp(superPull, num5, 0.3f, dt)));
				float num6 = magnitude + superPull;
				superShiftX = Mathf.Clamp(superFresh ? 0f : Damp(superShiftX, 0f, 0.3f, dt), vector4.x - num3 * num6, Mathf.Max(vector4.x - num3 * num6, num3 * num6 - vector4.y));
				superShiftY = Mathf.Clamp(superFresh ? 0f : Damp(superShiftY, 0f, 0.3f, dt), vector4.z - num2 * num6, Mathf.Max(vector4.z - num2 * num6, num2 * num6 - vector4.w));
				Vector3 vector5 = look + normalized * superShiftX + vector3 * superShiftY;
				Vector3 vector6 = -vector2;
				float num7 = Mathf.Min(VolumeExit(vector5, vector6) - 0.15f, CastDistance(vector5, vector6, num6 + 0.3f, 0.22f) - 0.3f);
				num7 = Mathf.Min(num7, num6 + 1f);
				superAllowed = ((superFresh || num7 < superAllowed) ? num7 : Damp(superAllowed, num7, 0.4f, dt));
				float num8 = Mathf.Clamp(Mathf.Min(num6, superAllowed), Mathf.Min(0.8f, num6), num6);
				pos = vector5 + vector6 * num8;
				pos.y = Mathf.Max(pos.y, sueloVolumen);
				superFresh = false;
				if (num8 < num6 - 0.01f)
				{
					float f = FrameTan(superPoints, superPointCount, pos, normalized, vector3, vector2, num);
					fovOut = Mathf.Clamp(2f * Mathf.Atan(f) * 57.29578f, fovOut, Mathf.Max(fovOut, fovMaximo));
				}
			}
		}

		private void SuperPose(out Vector3 pos, out Quaternion rot, out float fovOut)
		{
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			float superRenderTime = dir.SuperRenderTime;
			int num = ShotIndexAt(superRenderTime);
			if (num != this.superShot)
			{
				SuperShot superShot = superShots[num];
				bool flag = this.superShot < 0 || superShot.corte || superShot.mezcla <= 0.001f;
				int num2 = this.superShot;
				superPrevFlip = superFlip;
				superFlip = DecideFlip(num, !flag);
				this.superShot = num;
				if (!flag)
				{
					EvalShot(num2, superPrevFlip, superRenderTime, out var pos2, out var look, out var fovOut2);
					EvalShot(num, superFlip, superRenderTime, out var pos3, out var look2, out fovOut2);
					Vector3 vector = pos2 - look;
					Vector3 to = pos3 - look2;
					vector.y = 0f;
					to.y = 0f;
					flag = Vector3.Angle(vector, to) > 70f;
				}
				superPrev = (flag ? (-1) : num2);
				if (flag)
				{
					superFresh = true;
				}
			}
			EvalShot(this.superShot, superFlip, superRenderTime, out pos, out var look3, out fovOut);
			if (superPrev >= 0)
			{
				SuperShot superShot2 = superShots[this.superShot];
				float num3 = Mathf.Clamp01((superRenderTime - superShot2.t) / Mathf.Max(0.01f, superShot2.mezcla));
				if (num3 >= 1f)
				{
					superPrev = -1;
				}
				else
				{
					num3 = num3 * num3 * (3f - 2f * num3);
					EvalShot(superPrev, superPrevFlip, superRenderTime, out var pos4, out var look4, out var fovOut3);
					pos = Vector3.Lerp(pos4, pos, num3);
					look3 = Vector3.Lerp(look4, look3, num3);
					fovOut = Mathf.Lerp(fovOut3, fovOut, num3);
				}
			}
			Vector3 forward = look3 - pos;
			rot = ((forward.sqrMagnitude > 1E-06f) ? Quaternion.LookRotation(forward, Vector3.up) : lastRot);
			FrameSuper(look3, ref pos, ref fovOut, unscaledDeltaTime);
		}

		private void RefreshInput()
		{
			if (!InCinematic && initialized && !(a == null) && !(b == null))
			{
				Vector3 vector = b.Position - a.Position;
				vector.y = 0f;
				float magnitude = vector.magnitude;
				if (!(magnitude < 0.2f))
				{
					Vector3 vector2 = (inputRight = vector * (sideSign / magnitude));
					inputFwd = new Vector3(0f - vector2.z, 0f, vector2.x);
				}
			}
		}
	}
}
