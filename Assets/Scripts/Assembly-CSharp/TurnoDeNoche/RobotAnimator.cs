using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	[RequireComponent(typeof(Animator))]
	public sealed class RobotAnimator : MonoBehaviour
	{
		private struct Slot
		{
			public AnimationClipPlayable playable;

			public AnimationClip clip;

			public string name;

			public float time;

			public float prevTime;

			public float speed;

			public float weight;

			public float prevWeight;

			public float from;

			public float target;

			public int stamp;

			public bool loop;

			public bool manual;

			public bool valid;
		}

		public static readonly string[] LocoClips = new string[9] { "Guardia", "Avance", "Retroceso", "LateralIzq", "LateralDer", "AvanceIzq", "AvanceDer", "RetrocesoIzq", "RetrocesoDer" };

		private const int SlotCount = 4;

		private static readonly int[] LocoAnillo = new int[8] { 1, 6, 4, 8, 2, 7, 3, 5 };

		private static readonly float Sin45 = Mathf.Sin(MathF.PI / 4f);

		public const float InicioVueloIzq = 0f;

		public const float InicioVueloDer = 0.5f;

		public const float DuracionVuelo = 0.4f;

		private const float AmountPlant = 0.08f;

		private const float AmountFloor = 0.15f;

		private const float CadenciaCierre = 2.2f;

		private const float SaltoTeletransporte = 0.6f;

		public const float ArranqueT0 = 0.02f;

		public const float ArranqueRitmo = 2.6667f;

		public const float ArranqueFase0 = 0.5f;

		public const float MezclaManualMax = 0.035f;

		[Tooltip("Usa el desplazamiento real de la raíz entre ticks para la fase de la marcha (si es falso, la velocidad que se pasa a SetLocomotion).")]
		public bool seguirRaiz = true;

		private RobotData data;

		private PlayableGraph graph;

		private AnimationMixerPlayable root;

		private AnimationMixerPlayable loco;

		private readonly AnimationClipPlayable[] locoPlayables = new AnimationClipPlayable[LocoClips.Length];

		private readonly AnimationClip[] locoClips = new AnimationClip[LocoClips.Length];

		private readonly float[] locoStride = new float[LocoClips.Length];

		private readonly float[] locoDir = new float[LocoClips.Length];

		private readonly float[] prevLocoDir = new float[LocoClips.Length];

		private bool locoDiagonales;

		private readonly Slot[] slots = new Slot[4];

		private int active = -1;

		private float locoWeight = 1f;

		private float prevLocoWeight = 1f;

		private float locoFrom = 1f;

		private float locoTarget = 1f;

		private float blendTime;

		private float blendDuration = 0.0001f;

		private float idleTime;

		private float prevIdleTime;

		private float locoPhase;

		private float prevLocoPhase;

		private float locoAmount;

		private Vector2 smoothDir = new Vector2(0f, 1f);

		private float lastTickDt = 1f / 60f;

		private int tickCounter;

		private bool locoUpdated;

		private Vector3 lastRootPos;

		private bool rootTracked;

		public string Current { get; private set; } = "Guardia";

		public bool IsLocomotion => active < 0;

		public float ActionTime
		{
			get
			{
				if (active < 0)
				{
					return 0f;
				}
				return slots[active].time;
			}
		}

		public float ActionLength
		{
			get
			{
				if (active < 0 || !(slots[active].clip != null))
				{
					return 0f;
				}
				return slots[active].clip.length;
			}
		}

		public float LocoPhase => locoPhase;

		public bool Ready => graph.IsValid();

		public float LocoAmount => locoAmount;

		public float LocoBlend
		{
			get
			{
				float num = locoWeight;
				for (int i = 0; i < 4; i++)
				{
					if (slots[i].valid)
					{
						num += slots[i].weight;
					}
				}
				if (!(num > 0.0001f))
				{
					return 1f;
				}
				return locoWeight / num;
			}
		}

		public bool ActionManual
		{
			get
			{
				if (active >= 0)
				{
					return slots[active].manual;
				}
				return false;
			}
		}

		public float TickDt => lastTickDt;

		public void Init(RobotData robot)
		{
			data = robot;
			Animator component = GetComponent<Animator>();
			component.runtimeAnimatorController = null;
			component.applyRootMotion = false;
			component.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			if (graph.IsValid())
			{
				graph.Destroy();
			}
			graph = PlayableGraph.Create(base.name + "_Animacion");
			graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
			AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Pose", component);
			root = AnimationMixerPlayable.Create(graph, 5);
			output.SetSourcePlayable(root);
			loco = AnimationMixerPlayable.Create(graph, LocoClips.Length);
			AnimationClip animationClip = ((data != null) ? data.Clip("Guardia") : null);
			float num = ((data != null) ? Mathf.Max(0.2f, data.zancadaCiclo) : 1f);
			locoDiagonales = true;
			for (int i = 0; i < LocoClips.Length; i++)
			{
				AnimationClip animationClip2 = ((data != null) ? data.Clip(LocoClips[i]) : null);
				bool flag = animationClip2 == null;
				if (flag && i >= 5)
				{
					locoDiagonales = false;
				}
				locoClips[i] = (flag ? animationClip : animationClip2);
				locoStride[i] = ((((i == 0) | flag) || locoClips[i] == null) ? num : Mathf.Clamp(locoClips[i].length, 0.2f, 3f));
				locoPlayables[i] = AnimationClipPlayable.Create(graph, locoClips[i]);
				locoPlayables[i].SetApplyFootIK(value: false);
				locoPlayables[i].SetApplyPlayableIK(value: false);
				graph.Connect(locoPlayables[i], 0, loco, i);
			}
			graph.Connect(loco, 0, root, 0);
			for (int j = 0; j < 4; j++)
			{
				slots[j] = default;
			}
			active = -1;
			locoWeight = (prevLocoWeight = (locoFrom = (locoTarget = 1f)));
			blendTime = 0f;
			blendDuration = 0.0001f;
			root.SetInputWeight(0, 1f);
			Current = "Guardia";
			ResetLocomotion();
			graph.Play();
			Evaluate(0f, 0f);
		}

		private void OnDestroy()
		{
			if (graph.IsValid())
			{
				graph.Destroy();
			}
		}

		public bool Has(string clipName)
		{
			if (data != null)
			{
				return data.Clip(clipName) != null;
			}
			return false;
		}

		public void Play(string clipName, float blend = -1f, float startTime = 0f, float speed = 1f, bool loop = false, bool manual = false)
		{
			if (!graph.IsValid() || data == null)
			{
				return;
			}
			AnimationClip animationClip = data.Clip(clipName);
			if (animationClip == null)
			{
				Debug.LogWarning("[" + base.name + "] Falta el clip '" + clipName + "'. Se usa Guardia.");
				animationClip = data.Clip("Guardia");
				if (animationClip == null)
				{
					return;
				}
			}
			if (blend < 0f)
			{
				blend = data.BlendTime(Current, clipName);
			}
			if (manual && startTime <= 0f && blend > 0.035f)
			{
				blend = 0.035f;
			}
			if (active >= 0)
			{
				slots[active].manual = false;
			}
			int num = 0;
			float num2 = float.MaxValue;
			for (int i = 0; i < 4; i++)
			{
				if (i != active)
				{
					float num3 = (slots[i].valid ? slots[i].weight : (-1f));
					if (num3 < num2)
					{
						num2 = num3;
						num = i;
					}
				}
			}
			ref Slot reference = ref slots[num];
			int num4 = num + 1;
			if (!reference.valid || !(reference.clip == animationClip) || !reference.playable.IsValid())
			{
				if (reference.valid)
				{
					graph.Disconnect(root, num4);
					if (reference.playable.IsValid())
					{
						reference.playable.Destroy();
					}
				}
				reference.playable = AnimationClipPlayable.Create(graph, animationClip);
				reference.playable.SetApplyFootIK(value: false);
				reference.playable.SetApplyPlayableIK(value: false);
				graph.Connect(reference.playable, 0, root, num4);
			}
			reference.clip = animationClip;
			reference.name = clipName;
			reference.time = (reference.prevTime = startTime);
			reference.stamp = tickCounter;
			reference.speed = speed;
			reference.loop = loop;
			reference.manual = manual;
			reference.valid = true;
			reference.weight = (reference.prevWeight = 0f);
			BeginBlend(blend, num);
			Current = clipName;
		}

		public void PlaySnap(string clipName, float startTime = 0f, bool manual = false)
		{
			Play(clipName, 0.0001f, startTime, 1f, loop: false, manual);
			SnapBlend();
		}

		public void SnapBlend()
		{
			blendTime = blendDuration;
			locoWeight = (prevLocoWeight = (locoFrom = locoTarget));
			for (int i = 0; i < 4; i++)
			{
				if (slots[i].valid)
				{
					slots[i].weight = (slots[i].prevWeight = (slots[i].from = slots[i].target));
				}
			}
		}

		public void PlayLocomotion(float blend = -1f)
		{
			if (!graph.IsValid() || (active < 0 && locoTarget >= 1f))
			{
				return;
			}
			if (blend < 0f)
			{
				blend = ((data != null) ? data.BlendTime(Current, "Guardia") : 0.12f);
			}
			if (active >= 0)
			{
				if (slots[active].name == "Arranque")
				{
					locoPhase = (prevLocoPhase = ArranquePhase(slots[active].time));
					if (locoAmount < 0.6f)
					{
						locoAmount = 0.6f;
					}
				}
				slots[active].manual = false;
			}
			BeginBlend(blend, -1);
			Current = "Guardia";
		}

		public static float ArranquePhase(float t)
		{
			return Mathf.Repeat(0.5f + (t - 0.02f) * 2.6667f, 1f);
		}

		private void BeginBlend(float duration, int target)
		{
			active = target;
			blendDuration = Mathf.Max(0.0001f, duration);
			blendTime = 0f;
			locoFrom = locoWeight;
			locoTarget = ((target < 0) ? 1f : 0f);
			for (int i = 0; i < 4; i++)
			{
				slots[i].from = slots[i].weight;
				slots[i].target = ((i == target) ? 1f : 0f);
			}
		}

		public void SetActionTime(float time)
		{
			if (active >= 0)
			{
				ref Slot reference = ref slots[active];
				if (reference.stamp != tickCounter)
				{
					reference.prevTime = reference.time;
					reference.stamp = tickCounter;
				}
				reference.time = time;
			}
		}

		public void SetActionSpeed(float speed)
		{
			if (active >= 0)
			{
				slots[active].speed = speed;
			}
		}

		public void SetLocoPhase(float phase)
		{
			locoPhase = (prevLocoPhase = Mathf.Repeat(phase, 1f));
		}

		public void ResetLocomotion()
		{
			locoAmount = 0f;
			locoPhase = (prevLocoPhase = 0.95f);
			smoothDir = new Vector2(0f, 1f);
			rootTracked = false;
			for (int i = 0; i < locoDir.Length; i++)
			{
				locoDir[i] = (prevLocoDir[i] = ((i == 0) ? 1f : 0f));
			}
		}

		public void SetLocomotion(Vector2 localVel, float referenceSpeed, float distance)
		{
			float num = ((lastTickDt > 0.0001f) ? lastTickDt : Time.fixedDeltaTime);
			if (num <= 0.0001f)
			{
				num = 1f / 60f;
			}
			if (!locoUpdated)
			{
				prevLocoPhase = locoPhase;
				for (int i = 0; i < locoDir.Length; i++)
				{
					prevLocoDir[i] = locoDir[i];
				}
				locoUpdated = true;
			}
			Vector2 vector3;
			if (seguirRaiz && rootTracked)
			{
				Vector3 vector = base.transform.position - lastRootPos;
				vector.y = 0f;
				if (vector.sqrMagnitude > 0.36f)
				{
					vector = Vector3.zero;
				}
				Vector3 vector2 = Quaternion.Inverse(base.transform.rotation) * vector;
				vector3 = new Vector2(vector2.x, vector2.z);
			}
			else
			{
				vector3 = localVel * num;
				float magnitude = vector3.magnitude;
				if (distance > 0f && magnitude > 1E-05f)
				{
					vector3 *= distance / magnitude;
				}
			}
			float magnitude2 = vector3.magnitude;
			float num2 = magnitude2 / num;
			if (magnitude2 > 1E-05f)
			{
				Vector2 vector4 = vector3 / magnitude2;
				float num3 = 1f - Mathf.Exp((0f - num) / 0.035f);
				Vector2 vector5 = Vector2.Lerp(smoothDir, vector4, (locoAmount < 0.05f) ? 1f : num3);
				smoothDir = ((vector5.sqrMagnitude > 1E-06f) ? vector5.normalized : vector4);
			}
			float num4 = Mathf.Abs(smoothDir.x);
			float num5 = Mathf.Abs(smoothDir.y);
			float num7;
			if (data != null)
			{
				float num6 = ((smoothDir.y >= 0f) ? data.velocidadAvance : data.velocidadRetroceso);
				num7 = (num4 * data.velocidadLateral + num5 * num6) / Mathf.Max(0.0001f, num4 + num5);
			}
			else
			{
				num7 = Mathf.Max(0.05f, referenceSpeed) * 2f;
			}
			float num8 = Mathf.Max(0.2f, num7 * 0.5f);
			float num9 = Mathf.Clamp01(num2 / num8);
			if (locoAmount < 0.05f && num9 > 0.05f && !InSwing(locoPhase))
			{
				bool flag = smoothDir.y - smoothDir.x >= 0f;
				locoPhase = (prevLocoPhase = (flag ? 0.985f : 0.485f));
			}
			float b = 0f;
			if (num9 >= locoAmount)
			{
				locoAmount = Mathf.MoveTowards(locoAmount, num9, num / 0.06f);
			}
			else if (InSwing(locoPhase) && locoAmount > 0.08f)
			{
				locoAmount = Mathf.MoveTowards(locoAmount, Mathf.Max(num9, 0.3f), num / 0.3f);
				b = 2.2f * num;
			}
			else
			{
				locoAmount = Mathf.MoveTowards(locoAmount, num9, num / 0.09f);
			}
			for (int j = 1; j < locoDir.Length; j++)
			{
				locoDir[j] = 0f;
			}
			int num14;
			int num15;
			float num16;
			float num17;
			if (locoDiagonales)
			{
				float num10 = Mathf.Atan2(smoothDir.x, smoothDir.y) * 57.29578f;
				if (num10 < 0f)
				{
					num10 += 360f;
				}
				float num11 = num10 / 45f;
				int num12 = Mathf.FloorToInt(num11);
				float num13 = Mathf.Clamp01(num11 - (float)num12);
				num14 = LocoAnillo[num12 & 7];
				num15 = LocoAnillo[(num12 + 1) & 7];
				num16 = Mathf.Sin((1f - num13) * 45f * (MathF.PI / 180f)) / Sin45 / locoStride[num14];
				num17 = Mathf.Sin(num13 * 45f * (MathF.PI / 180f)) / Sin45 / locoStride[num15];
			}
			else
			{
				num14 = ((smoothDir.y >= 0f) ? 1 : 2);
				num15 = ((smoothDir.x < 0f) ? 3 : 4);
				num16 = num5 / locoStride[num14];
				num17 = num4 / locoStride[num15];
			}
			float num18 = num16 + num17;
			if (num18 < 1E-05f)
			{
				num14 = (num15 = 1);
				num16 = 1f / locoStride[1];
				num17 = 0f;
				num18 = num16;
			}
			float a = magnitude2 * num18 / Mathf.Max(locoAmount, 0.15f);
			a = Mathf.Min(Mathf.Max(a, b), 0.2f);
			locoPhase = Mathf.Repeat(locoPhase + a, 1f);
			locoDir[num14] += num16 / num18 * locoAmount;
			locoDir[num15] += num17 / num18 * locoAmount;
			locoDir[0] = 1f - locoAmount;
		}

		public static bool InSwing(float phase, bool left)
		{
			float num = Mathf.Repeat(phase - (left ? 0f : 0.5f), 1f);
			if (num > 0.004f)
			{
				return num < 0.4f;
			}
			return false;
		}

		private static bool InSwing(float phase)
		{
			if (!InSwing(phase, left: true))
			{
				return InSwing(phase, left: false);
			}
			return true;
		}

		public float LocoPlant(bool left)
		{
			if (locoAmount < 0.08f)
			{
				return 1f;
			}
			if (!InSwing(locoPhase, left))
			{
				return 1f;
			}
			return 0f;
		}

		public void Tick(float dt)
		{
			if (!graph.IsValid())
			{
				return;
			}
			if (dt > 0f)
			{
				lastTickDt = dt;
			}
			if (!locoUpdated)
			{
				prevLocoPhase = locoPhase;
				for (int i = 0; i < locoDir.Length; i++)
				{
					prevLocoDir[i] = locoDir[i];
				}
			}
			locoUpdated = false;
			prevIdleTime = idleTime;
			idleTime += dt;
			blendTime += dt;
			float num = ((blendDuration <= 0.0002f) ? 1f : Mathf.Clamp01(blendTime / blendDuration));
			num = 1f - (1f - num) * (1f - num);
			prevLocoWeight = locoWeight;
			locoWeight = Mathf.Lerp(locoFrom, locoTarget, num);
			for (int j = 0; j < 4; j++)
			{
				ref Slot reference = ref slots[j];
				if (reference.valid)
				{
					reference.prevWeight = reference.weight;
					reference.weight = Mathf.Lerp(reference.from, reference.target, num);
					if (!reference.manual)
					{
						reference.prevTime = reference.time;
						reference.time += dt * reference.speed;
					}
					else if (reference.stamp != tickCounter)
					{
						reference.prevTime = reference.time;
					}
				}
			}
			if (locoTarget <= 0f && locoWeight < 0.02f)
			{
				locoAmount = 0f;
			}
			if (active >= 0 && slots[active].name == "Arranque")
			{
				locoPhase = ArranquePhase(slots[active].time);
			}
			lastRootPos = base.transform.position;
			rootTracked = true;
			if (dt > 0f)
			{
				tickCounter++;
			}
		}

		public void Evaluate(float extraTime, float extraPhase)
		{
			if (!graph.IsValid())
			{
				return;
			}
			bool flag = extraTime > 0f;
			float num = (flag ? Mathf.Clamp01(extraTime / Mathf.Max(0.0001f, lastTickDt)) : 1f);
			float num2 = (flag ? Mathf.Lerp(prevLocoWeight, locoWeight, num) : locoWeight);
			float num3 = num2;
			for (int i = 0; i < 4; i++)
			{
				if (slots[i].valid)
				{
					num3 += (flag ? Mathf.Lerp(slots[i].prevWeight, slots[i].weight, num) : slots[i].weight);
				}
			}
			if (num3 < 0.0001f)
			{
				num3 = 1f;
				num2 = 1f;
				locoWeight = 1f;
			}
			root.SetInputWeight(0, num2 / num3);
			for (int j = 0; j < 4; j++)
			{
				ref Slot reference = ref slots[j];
				if (!reference.valid)
				{
					root.SetInputWeight(j + 1, 0f);
					continue;
				}
				float num4 = Mathf.Max(0.0001f, (reference.clip != null) ? reference.clip.length : 1f);
				float num5 = (flag ? Mathf.Lerp(reference.prevTime, reference.time, num) : reference.time);
				num5 = (reference.loop ? Mathf.Repeat(num5, num4) : Mathf.Clamp(num5, 0f, num4));
				reference.playable.SetTime(num5);
				float num6 = (flag ? Mathf.Lerp(reference.prevWeight, reference.weight, num) : reference.weight);
				root.SetInputWeight(j + 1, num6 / num3);
			}
			float num8;
			if (flag)
			{
				float num7 = Mathf.Repeat(locoPhase - prevLocoPhase + 0.5f, 1f) - 0.5f;
				num8 = Mathf.Repeat(prevLocoPhase + num7 * num, 1f);
				if (!seguirRaiz)
				{
					num8 = Mathf.Repeat(locoPhase + extraPhase, 1f);
				}
			}
			else
			{
				num8 = Mathf.Repeat(locoPhase + (seguirRaiz ? 0f : extraPhase), 1f);
			}
			float t = (flag ? Mathf.Lerp(prevIdleTime, idleTime, num) : idleTime);
			for (int k = 0; k < LocoClips.Length; k++)
			{
				float num9 = Mathf.Max(0.0001f, (locoClips[k] != null) ? locoClips[k].length : 1f);
				float num10 = ((k == 0) ? Mathf.Repeat(t, num9) : (num8 * num9));
				locoPlayables[k].SetTime(num10);
				loco.SetInputWeight(k, flag ? Mathf.Lerp(prevLocoDir[k], locoDir[k], num) : locoDir[k]);
			}
			graph.Evaluate(0f);
		}

		public static float WarpMoveTime(MoveData m, float t, float extraRecovery, float clipAnticipation, float clipActive, float clipLength)
		{
			float num = ((clipAnticipation > 0f) ? clipAnticipation : m.anticipacion);
			float num2 = ((clipActive > 0f) ? clipActive : m.activo);
			float num3 = Mathf.Max(0.01f, clipLength - num - num2);
			if (t < m.anticipacion)
			{
				return t / m.anticipacion * num;
			}
			if (t < m.ActiveEnd)
			{
				return num + (t - m.anticipacion) / m.activo * num2;
			}
			float num4 = Mathf.Max(0.01f, m.recuperacion + extraRecovery);
			return num + num2 + Mathf.Clamp01((t - m.ActiveEnd) / num4) * num3;
		}
	}
}
