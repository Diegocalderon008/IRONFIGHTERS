using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	[RequireComponent(typeof(RobotAnimator), typeof(RobotRig), typeof(PoseSignals))]
	public sealed class RobotPoser : MonoBehaviour
	{
		private struct KickLayer
		{
			public Transform bone;

			public int depth;

			public Spring3 spring;

			public bool used;
		}

		private struct ClampLayer
		{
			public Transform upper;

			public Transform lower;

			public Transform end;

			public int limb;

			public Vector3 offset;

			public Vector3 point;

			public float hold;

			public float time;

			public float weight;

			public bool active;

			public bool leg;
		}

		private const int MaxKicks = 10;

		private const int MaxClamps = 2;

		private const float KickFreq = 6f;

		private const float KickDamping = 0.5f;

		private const float KickPeak = 18f;

		private const float KickParent = 0.4f;

		private const float KickImpulseGain = 1.8304961f;

		private const float ReachFreq = 2.5f;

		private const float ReachLeanMax = 12f;

		private const float ReachPelvisMax = 0.06f;

		private const float ClampIn = 0.02f;

		private const float ClampOut = 0.08f;

		private KickLayer[] kicks;

		private int[] kickOrder;

		private int kickCount;

		private ClampLayer[] clamps;

		private Spring1 reachLean;

		private Vector3 reachAxis = Vector3.right;

		private Spring3 pelvisShove;

		private readonly Vector3[] effectorPrev = new Vector3[4];

		private readonly Vector3[] effectorCur = new Vector3[4];

		public RobotData data;

		[Tooltip("Vibración del motor en reposo (metros).")]
		public float vibracionMotor = 0.002f;

		public float frecuenciaMotor = 9f;

		[Tooltip("Frecuencia y amortiguación del contrapeso.")]
		public float frecuenciaContrapeso = 1.5f;

		public float amortiguacionContrapeso = 0.3f;

		public float inerciaContrapeso = 5f;

		private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");

		private JointLimits limits;

		private PressureVent vent;

		private CableRig cableRig;

		private Spring1 torsoYaw;

		private bool torsoInit;

		private float torsoLag;

		private float prevTorsoLag;

		private float lastTickYaw;

		private Spring3 lean;

		private Spring3 counterweight;

		private Quaternion counterweightBase = Quaternion.identity;

		private Vector3 pistonBase;

		private Transform[] rigidBones = Array.Empty<Transform>();

		private Vector3[] rigidBase = Array.Empty<Vector3>();

		private bool rigidBaseSet;

		private Vector3 lastCwPos;

		private Vector3 lastCwVel;

		private float lastRootYaw;

		private MaterialPropertyBlock mpb;

		private Color[] eyeBaseColors;

		private float eyeOverride = 1f;

		private float idleNoiseSeed;

		private Vector3 lastTickRoot;

		private bool tickRootInit;

		private Transform[] poseBones;

		private Quaternion[] cleanRot;

		private Vector3 cleanPelvis;

		[Header("Superataque")]
		[Tooltip("Apertura de los seguros del antebrazo (grados sobre su X local) con la señal a 1.")]
		public float aperturaSeguros = 65f;

		[Tooltip("Emisión de los anillos de articulación encendidos (color lineal ya multiplicado por la luminancia).")]
		[ColorUsage(false, true)]
		public Color emisionArticulacion = new Color(0.1f, 0.79f, 1f) * 110f;

		private static readonly int SvEmissiveId = Shader.PropertyToID("_EmissiveColor");

		private const float SvSegurosFrecuencia = 9f;

		private const float SvSegurosAmortiguacion = 0.38f;

		private const float SvSegurosTope = 1.1f;

		private const float SvSegurosRebote = 0.3f;

		private const float SvEstelaEnciende = 0.55f;

		private const float SvEstelaApaga = 0.45f;

		private const float SvSaltoEstela = 1f;

		private bool svReady;

		private Transform[] svSeguros;

		private Quaternion[] svSegurosBind;

		private Spring1[] svSegurosMuelle;

		private Renderer[] svLuces;

		private MaterialPropertyBlock svMpb;

		private float svLuzAplicada = -1f;

		private TrailRenderer[] svEstelas;

		private Vector3[] svEstelasPrev;

		private bool svEstelaOn;

		public RobotAnimator Anim { get; private set; }

		public RobotRig Rig { get; private set; }

		public PoseSignals Signals { get; private set; }

		public FootSystem Feet { get; private set; }

		public float EyeOverride
		{
			get
			{
				return eyeOverride;
			}
			set
			{
				eyeOverride = value;
			}
		}

		public event Action<bool, float, Vector3> Footstep;

		private void InitContactLayers()
		{
			if (kicks == null)
			{
				kicks = new KickLayer[10];
			}
			if (kickOrder == null)
			{
				kickOrder = new int[10];
			}
			if (clamps == null)
			{
				clamps = new ClampLayer[2];
			}
			ClearContactLayers();
			TrackEffectors();
			TrackEffectors();
		}

		public void PartKick(string bone, Vector3 worldDirection, float strength)
		{
			if (Rig == null || kicks == null || strength <= 0f)
			{
				return;
			}
			strength = Mathf.Min(strength, 1.5f);
			Vector3 vector = worldDirection;
			vector.y *= 0.5f;
			if (vector.sqrMagnitude < 1E-06f)
			{
				vector = -base.transform.forward;
			}
			vector.Normalize();
			float num = 18f * strength * (MathF.PI * 12f) * 1.8304961f;
			Transform transform = ((bone != null) ? Rig.Bone(bone) : null);
			if (transform == null)
			{
				transform = ((Rig.torso != null) ? Rig.torso : Rig.cintura);
			}
			if (transform == null)
			{
				return;
			}
			if (IsLegBone(bone, out var left))
			{
				Vector3 vector2 = base.transform.InverseTransformDirection(vector);
				vector2.y = 0f;
				float num2 = 42.698647f;
				pelvisShove.velocity += (vector2 * 0.045f + Vector3.down * 0.03f) * (strength * num2);
				if (Rig.cintura != null)
				{
					AddKick(Rig.cintura, KickAxis(Rig.cintura, vector) * (num * 0.5f));
				}
				if (Feet != null && !Feet.IsPlanted(left))
				{
					AddKick(transform, KickAxis(transform, vector) * num);
				}
				return;
			}
			if (transform == Rig.pelvis)
			{
				transform = ((Rig.cintura != null) ? Rig.cintura : transform);
				Vector3 vector3 = base.transform.InverseTransformDirection(vector);
				vector3.y = 0f;
				float num3 = 42.698647f;
				pelvisShove.velocity += vector3 * (0.03f * strength * num3);
			}
			Vector3 vector4 = KickAxis(transform, vector);
			AddKick(transform, vector4 * num);
			Transform transform2 = RigParent(transform);
			if (transform2 != null && transform2 != Rig.pelvis)
			{
				AddKick(transform2, vector4 * (num * 0.4f));
			}
		}

		public void ClampHand(string handBone, Vector3 worldPoint, float seconds)
		{
			if (Rig == null || clamps == null || !ResolveLimb(handBone, out var limb, out var upper, out var lower, out var end))
			{
				return;
			}
			HitSphere(handBone, end, out var offset, out var radius);
			Vector3 vector = effectorCur[limb] - effectorPrev[limb];
			if (vector.sqrMagnitude < 1E-06f)
			{
				Vector3 vector2 = ((Rig.torso != null) ? Rig.torso.position : (base.transform.position + Vector3.up));
				vector = worldPoint - vector2;
			}
			if (vector.sqrMagnitude < 1E-06f)
			{
				vector = base.transform.forward;
			}
			vector.Normalize();
			Vector3 vector3 = worldPoint - vector * (radius * 0.7f);
			Vector3 vector4 = end.TransformPoint(offset);
			Vector3 vector5 = vector3 - vector4;
			if (vector5.magnitude > 0.4f)
			{
				vector3 = vector4 + vector5.normalized * 0.4f;
			}
			int num = -1;
			for (int i = 0; i < clamps.Length; i++)
			{
				if (clamps[i].active && clamps[i].limb == limb)
				{
					num = i;
					break;
				}
			}
			if (num < 0)
			{
				for (int j = 0; j < clamps.Length; j++)
				{
					if (!clamps[j].active)
					{
						num = j;
						break;
					}
				}
			}
			if (num < 0)
			{
				num = 0;
				for (int k = 1; k < clamps.Length; k++)
				{
					if (clamps[k].time > clamps[num].time)
					{
						num = k;
					}
				}
			}
			ref ClampLayer reference = ref clamps[num];
			bool flag = reference.active && reference.limb == limb;
			reference.upper = upper;
			reference.lower = lower;
			reference.end = end;
			reference.limb = limb;
			reference.leg = limb >= 2;
			reference.offset = offset;
			reference.point = vector3;
			reference.hold = Mathf.Max(0.02f, seconds);
			reference.time = (flag ? Mathf.Min(reference.time, 0.02f) : 0f);
			if (!flag)
			{
				reference.weight = 0f;
			}
			reference.active = true;
		}

		public void Overreach(Vector3 worldDirection, float amount)
		{
			amount = Mathf.Clamp01(amount);
			if (!(amount <= 0f))
			{
				Vector3 vector = base.transform.InverseTransformDirection(worldDirection);
				vector.y = 0f;
				if (vector.sqrMagnitude < 1E-06f)
				{
					vector = Vector3.forward;
				}
				vector.Normalize();
				reachAxis = Vector3.Cross(Vector3.up, vector);
				if (reachAxis.sqrMagnitude < 1E-06f)
				{
					reachAxis = Vector3.right;
				}
				reachAxis.Normalize();
				float num = MathF.PI * 5f * 2.71828f;
				reachLean.velocity += 12f * amount * num;
				pelvisShove.velocity += vector * (0.06f * amount * num);
			}
		}

		public void SetFeetIK(bool on)
		{
			if (Feet != null)
			{
				Feet.Enabled = on;
			}
		}

		public void ClearContactLayers()
		{
			if (kicks != null)
			{
				for (int i = 0; i < kicks.Length; i++)
				{
					kicks[i] = default;
				}
			}
			kickCount = 0;
			if (clamps != null)
			{
				for (int j = 0; j < clamps.Length; j++)
				{
					clamps[j] = default;
				}
			}
			reachLean = default;
			pelvisShove = default;
			lean = default;
		}

		private void StepContactLayers(float dt)
		{
			if (kicks == null || dt <= 0f)
			{
				return;
			}
			bool flag = false;
			for (int i = 0; i < kicks.Length; i++)
			{
				ref KickLayer reference = ref kicks[i];
				if (reference.used)
				{
					reference.spring.Step(Vector3.zero, 6f, 0.5f, dt);
					if (reference.bone == null || (reference.spring.value.sqrMagnitude < 0.0004f && reference.spring.velocity.sqrMagnitude < 0.25f))
					{
						reference = default;
						flag = true;
					}
				}
			}
			if (flag)
			{
				RebuildKickOrder();
			}
			for (int j = 0; j < clamps.Length; j++)
			{
				ref ClampLayer reference2 = ref clamps[j];
				if (reference2.active)
				{
					reference2.time += dt;
					reference2.weight = ((reference2.time < reference2.hold) ? Mathf.Clamp01(reference2.time / 0.02f) : Mathf.Clamp01(1f - (reference2.time - reference2.hold) / 0.08f));
					if (reference2.time >= reference2.hold + 0.08f || reference2.end == null)
					{
						reference2 = default;
					}
				}
			}
			reachLean.Step(0f, 2.5f, 1f, dt);
			pelvisShove.Step(Vector3.zero, 2.5f, 1f, dt);
		}

		private void ApplyContactPreIK()
		{
			if (!(Rig == null) && !(Rig.pelvis == null))
			{
				Vector3 value = pelvisShove.value;
				if (!(value.sqrMagnitude < 1E-08f))
				{
					value = Vector3.ClampMagnitude(value, 0.12f);
					Rig.pelvis.position += base.transform.TransformDirection(value);
				}
			}
		}

		private void ApplyContactLayers(float dt)
		{
			if (kicks == null || Rig == null)
			{
				return;
			}
			for (int i = 0; i < kickCount; i++)
			{
				ref KickLayer reference = ref kicks[kickOrder[i]];
				if (reference.used && !(reference.bone == null))
				{
					Vector3 value = reference.spring.value;
					float magnitude = value.magnitude;
					if (!(magnitude < 0.01f))
					{
						Vector3 axis = base.transform.rotation * (value / magnitude);
						reference.bone.rotation = Quaternion.AngleAxis(Mathf.Min(magnitude, 26f), axis) * reference.bone.rotation;
					}
				}
			}
			float num = Mathf.Clamp(reachLean.value, -4f, 14.400001f);
			if (Mathf.Abs(num) > 0.01f)
			{
				Transform transform = ((Rig.cintura != null) ? Rig.cintura : Rig.torso);
				if (transform != null)
				{
					transform.rotation = Quaternion.AngleAxis(num, base.transform.rotation * reachAxis) * transform.rotation;
				}
			}
			for (int j = 0; j < clamps.Length; j++)
			{
				ref ClampLayer reference2 = ref clamps[j];
				if (reference2.active && !(reference2.weight <= 0.001f) && !(reference2.end == null) && !(reference2.upper == null) && !(reference2.lower == null))
				{
					Quaternion rotation = reference2.end.rotation;
					Vector3 target = reference2.point - reference2.end.TransformVector(reference2.offset);
					Vector3 vector = (reference2.upper.position + reference2.end.position) * 0.5f;
					Vector3 vector2 = reference2.lower.position - vector;
					if (vector2.sqrMagnitude < 0.0004f)
					{
						float num2 = (((reference2.limb & 1) == 0) ? (-1f) : 1f);
						vector2 = (reference2.leg ? base.transform.forward : (base.transform.right * (0.7f * num2) - base.transform.up * 0.5f - base.transform.forward * 0.3f));
					}
					Vector3 pole = reference2.lower.position + vector2.normalized * 0.4f;
					TwoBoneIK.Solve(reference2.upper, reference2.lower, reference2.end, target, pole, reference2.weight);
					reference2.end.rotation = rotation;
				}
			}
		}

		private void TrackEffectors()
		{
			if (!(Rig == null))
			{
				Track(0, Rig.manoL);
				Track(1, Rig.manoR);
				Track(2, Rig.pieL);
				Track(3, Rig.pieR);
			}
		}

		private void Track(int i, Transform t)
		{
			effectorPrev[i] = effectorCur[i];
			effectorCur[i] = ((t != null) ? t.position : base.transform.position);
		}

		private void AddKick(Transform bone, Vector3 impulse)
		{
			if (bone == null)
			{
				return;
			}
			for (int i = 0; i < kicks.Length; i++)
			{
				if (kicks[i].used && kicks[i].bone == bone)
				{
					kicks[i].spring.velocity += impulse;
					return;
				}
			}
			int num = -1;
			for (int j = 0; j < kicks.Length; j++)
			{
				if (!kicks[j].used)
				{
					num = j;
					break;
				}
			}
			if (num < 0)
			{
				float num2 = float.MaxValue;
				for (int k = 0; k < kicks.Length; k++)
				{
					float num3 = kicks[k].spring.value.sqrMagnitude + kicks[k].spring.velocity.sqrMagnitude * 0.0005f;
					if (num3 < num2)
					{
						num2 = num3;
						num = k;
					}
				}
			}
			kicks[num] = new KickLayer
			{
				bone = bone,
				depth = Depth(bone),
				used = true
			};
			kicks[num].spring.velocity = impulse;
			RebuildKickOrder();
		}

		private void RebuildKickOrder()
		{
			kickCount = 0;
			for (int i = 0; i < kicks.Length; i++)
			{
				if (kicks[i].used)
				{
					kickOrder[kickCount++] = i;
				}
			}
			for (int j = 1; j < kickCount; j++)
			{
				int num = kickOrder[j];
				int num2 = j - 1;
				while (num2 >= 0 && kicks[kickOrder[num2]].depth > kicks[num].depth)
				{
					kickOrder[num2 + 1] = kickOrder[num2];
					num2--;
				}
				kickOrder[num2 + 1] = num;
			}
		}

		private int Depth(Transform t)
		{
			int num = 0;
			while (t != null && t != base.transform)
			{
				t = t.parent;
				num++;
			}
			return num;
		}

		private Vector3 KickAxis(Transform b, Vector3 dirWorld)
		{
			Vector3 vector = Vector3.Cross(BoneExtent(b), dirWorld);
			if (vector.sqrMagnitude < 1E-05f)
			{
				vector = Vector3.Cross(Vector3.up, dirWorld);
			}
			if (vector.sqrMagnitude < 1E-06f)
			{
				vector = base.transform.right;
			}
			return base.transform.InverseTransformDirection(vector.normalized);
		}

		private Vector3 BoneExtent(Transform b)
		{
			RobotRig rig = Rig;
			Transform transform = null;
			if (b == rig.cabeza)
			{
				return Vector3.up;
			}
			if (b == rig.cuello)
			{
				transform = rig.cabeza;
			}
			else if (b == rig.torso)
			{
				transform = rig.cuello;
			}
			else if (b == rig.cintura)
			{
				transform = rig.torso;
			}
			else if (b == rig.hombroL)
			{
				transform = rig.brazoL;
			}
			else if (b == rig.hombroR)
			{
				transform = rig.brazoR;
			}
			else if (b == rig.brazoL)
			{
				transform = rig.antebrazoL;
			}
			else if (b == rig.brazoR)
			{
				transform = rig.antebrazoR;
			}
			else if (b == rig.antebrazoL)
			{
				transform = rig.manoL;
			}
			else if (b == rig.antebrazoR)
			{
				transform = rig.manoR;
			}
			else if (b == rig.musloL)
			{
				transform = rig.piernaL;
			}
			else if (b == rig.musloR)
			{
				transform = rig.piernaR;
			}
			else if (b == rig.piernaL)
			{
				transform = rig.pieL;
			}
			else if (b == rig.piernaR)
			{
				transform = rig.pieR;
			}
			else if (b == rig.pieL)
			{
				transform = rig.puntaL;
			}
			else if (b == rig.pieR)
			{
				transform = rig.puntaR;
			}
			if (transform != null)
			{
				Vector3 result = transform.position - b.position;
				if (result.sqrMagnitude > 1E-06f)
				{
					return result;
				}
			}
			if (b == rig.manoL || b == rig.manoR || b == rig.piston)
			{
				return -b.up;
			}
			return b.up;
		}

		private Transform RigParent(Transform b)
		{
			RobotRig rig = Rig;
			Transform parent = b.parent;
			while (parent != null && parent != base.transform)
			{
				if (parent == rig.pelvis || parent == rig.cintura || parent == rig.torso || parent == rig.cuello || parent == rig.cabeza || parent == rig.hombroL || parent == rig.hombroR || parent == rig.brazoL || parent == rig.brazoR || parent == rig.antebrazoL || parent == rig.antebrazoR || parent == rig.piston || parent == rig.musloL || parent == rig.musloR || parent == rig.piernaL || parent == rig.piernaR)
				{
					return parent;
				}
				parent = parent.parent;
			}
			return null;
		}

		private static bool IsLegBone(string bone, out bool left)
		{
			left = bone?.EndsWith(".L", StringComparison.Ordinal) ?? false;
			if (bone == null)
			{
				return false;
			}
			if (!bone.StartsWith("Muslo", StringComparison.Ordinal) && !bone.StartsWith("Pierna", StringComparison.Ordinal) && !bone.StartsWith("Pie", StringComparison.Ordinal))
			{
				return bone.StartsWith("Punta", StringComparison.Ordinal);
			}
			return true;
		}

		private bool ResolveLimb(string bone, out int limb, out Transform upper, out Transform lower, out Transform end)
		{
			limb = -1;
			upper = (lower = (end = null));
			if (bone == null)
			{
				return false;
			}
			RobotRig rig = Rig;
			bool flag = bone.EndsWith(".L", StringComparison.Ordinal);
			bool flag2 = bone.EndsWith(".R", StringComparison.Ordinal);
			switch (bone)
			{
			case "Piston":
			case "GuiaPiston":
			case "Aguja":
			case "Escape":
				flag2 = true;
				flag = false;
				limb = 1;
				break;
			default:
				if (bone.StartsWith("Mano", StringComparison.Ordinal) || bone.StartsWith("Antebrazo", StringComparison.Ordinal) || bone.StartsWith("Brazo", StringComparison.Ordinal) || bone.StartsWith("Hombro", StringComparison.Ordinal) || bone.StartsWith("Estela", StringComparison.Ordinal))
				{
					limb = ((!flag) ? (flag2 ? 1 : (-1)) : 0);
				}
				else if (bone.StartsWith("Pie", StringComparison.Ordinal) || bone.StartsWith("Punta", StringComparison.Ordinal) || bone.StartsWith("Pierna", StringComparison.Ordinal) || bone.StartsWith("Muslo", StringComparison.Ordinal))
				{
					limb = (flag ? 2 : (flag2 ? 3 : (-1)));
				}
				break;
			}
			switch (limb)
			{
			case 0:
				upper = rig.brazoL;
				lower = rig.antebrazoL;
				end = rig.manoL;
				break;
			case 1:
				upper = rig.brazoR;
				lower = rig.antebrazoR;
				end = rig.manoR;
				break;
			case 2:
				upper = rig.musloL;
				lower = rig.piernaL;
				end = rig.pieL;
				break;
			case 3:
				upper = rig.musloR;
				lower = rig.piernaR;
				end = rig.pieR;
				break;
			default:
				return false;
			}
			if (upper != null && lower != null)
			{
				return end != null;
			}
			return false;
		}

		private void HitSphere(string bone, Transform end, out Vector3 offset, out float radius)
		{
			string text = ((end != null) ? end.name : null);
			if (!(data != null) || (!TryMove(data.ligero, bone, text, out offset, out radius) && !TryMove(data.pesado, bone, text, out offset, out radius) && !TryMove(data.patada, bone, text, out offset, out radius) && !TryMove(data.tecnica, bone, text, out offset, out radius) && (!(data.super != null) || !TryMove(data.super.golpe, bone, text, out offset, out radius))))
			{
				bool flag = text?.StartsWith("Pie", StringComparison.Ordinal) ?? false;
				offset = (flag ? new Vector3(0f, -0.08f, 0.04f) : new Vector3(0f, -0.09f, 0.01f));
				radius = (flag ? 0.13f : 0.12f);
			}
		}

		private static bool TryMove(MoveData m, string bone, string endName, out Vector3 offset, out float radius)
		{
			offset = Vector3.zero;
			radius = 0f;
			if (m == null || string.IsNullOrEmpty(m.hueso))
			{
				return false;
			}
			if (m.hueso != bone && m.hueso != endName)
			{
				return false;
			}
			offset = m.offsetHueso;
			radius = m.radio;
			return true;
		}

		public void Init(RobotData robot)
		{
			data = robot;
			Anim = GetComponent<RobotAnimator>();
			Rig = GetComponent<RobotRig>();
			Signals = GetComponent<PoseSignals>();
			limits = GetComponent<JointLimits>();
			vent = GetComponent<PressureVent>();
			cableRig = GetComponent<CableRig>();
			Anim.Init(robot);
			Feet = new FootSystem();
			Feet.Init(Rig, robot, base.transform);
			Feet.Footstep += (bool left, float intensity, Vector3 pos) =>
			{
				Footstep?.Invoke(left, intensity, pos);
			};
			if (Rig.piston != null)
			{
				pistonBase = Rig.piston.localPosition;
			}
			if (Rig.contrapeso != null)
			{
				counterweightBase = Rig.contrapeso.localRotation;
			}
			if (!rigidBaseSet)
			{
				CaptureRigidBase();
			}
			idleNoiseSeed = UnityEngine.Random.value * 100f;
			torsoInit = false;
			tickRootInit = false;
			CacheEyes();
			InitContactLayers();
			EvaluarClip(0f, 0f);
			Feet.Reset(plantNow: true);
		}

		private void CacheEyes()
		{
			mpb = new MaterialPropertyBlock();
			Renderer[] lucesEmisivas = Rig.lucesEmisivas;
			eyeBaseColors = new Color[(lucesEmisivas != null) ? lucesEmisivas.Length : 0];
			for (int i = 0; i < eyeBaseColors.Length; i++)
			{
				Material material = ((lucesEmisivas[i] != null) ? lucesEmisivas[i].sharedMaterial : null);
				eyeBaseColors[i] = ((material != null && material.HasProperty(EmissiveColorId)) ? material.GetColor(EmissiveColorId) : Color.white);
			}
		}

		public void TickPose(float dt)
		{
			if (!(Anim == null) && Anim.Ready)
			{
				Vector3 position = base.transform.position;
				bool num = tickRootInit && (position - lastTickRoot).sqrMagnitude > 0.5625f;
				lastTickRoot = position;
				tickRootInit = true;
				if (num)
				{
					torsoInit = false;
					Anim.ResetLocomotion();
				}
				Anim.Tick(dt);
				EvaluarClip(0f, 0f);
				RestoreTorsoBase();
				StepTorso(dt);
				ApplyContactPreIK();
				if (num)
				{
					Feet.Reset(plantNow: true);
				}
				Feet.Tick(dt, Signals, Anim);
				Feet.Apply();
				if (limits != null)
				{
					limits.Apply(Rig);
				}
				ApplyTorsoLag(torsoLag);
				ApplyLean();
				TrackEffectors();
				ApplyContactLayers(0f);
			}
		}

		public void Render(float extraTime, float extraPhase, float dt)
		{
			if (!(Anim == null) && Anim.Ready)
			{
				EvaluarClip(extraTime, extraPhase);
				RestoreTorsoBase();
				StepContactLayers(dt);
				ApplyContactPreIK();
				Feet.Apply();
				if (limits != null)
				{
					limits.Apply(Rig);
				}
				float t = ((extraTime > 0f) ? Mathf.Clamp01(extraTime / Mathf.Max(0.0001f, Anim.TickDt)) : 1f);
				ApplyTorsoLag(Mathf.Lerp(prevTorsoLag, torsoLag, t));
				ApplyProcedural(dt);
			}
		}

		public void Kick(Vector3 worldDirection, float strength)
		{
			Vector3 vector = base.transform.InverseTransformDirection(worldDirection);
			lean.velocity += new Vector3(vector.z * strength * 450f, 0f, (0f - vector.x) * strength * 450f);
		}

		private void CaptureRigidBase()
		{
			RobotRig rig = Rig;
			List<Transform> list = new List<Transform>
			{
				rig.cintura, rig.torso, rig.cuello, rig.cabeza, rig.contrapeso, rig.hombroL, rig.brazoL, rig.antebrazoL, rig.manoL, rig.hombroR,
				rig.brazoR, rig.antebrazoR, rig.manoR, rig.musloL, rig.piernaL, rig.pieL, rig.puntaL, rig.musloR, rig.piernaR, rig.pieR,
				rig.puntaR
			};
			list.RemoveAll((Transform t) => t == null);
			rigidBones = list.ToArray();
			rigidBase = new Vector3[rigidBones.Length];
			for (int num = 0; num < rigidBones.Length; num++)
			{
				rigidBase[num] = rigidBones[num].localPosition;
			}
			rigidBaseSet = true;
		}

		public float MaxRigidOffsetError()
		{
			float num = 0f;
			for (int i = 0; i < rigidBones.Length; i++)
			{
				if (rigidBones[i] != null)
				{
					num = Mathf.Max(num, (rigidBones[i].localPosition - rigidBase[i]).magnitude);
				}
			}
			return num;
		}

		private void EvaluarClip(float extraTime, float extraPhase)
		{
			if (poseBones != null)
			{
				for (int i = 0; i < poseBones.Length; i++)
				{
					poseBones[i].localRotation = cleanRot[i];
				}
				if (Rig.pelvis != null)
				{
					Rig.pelvis.localPosition = cleanPelvis;
				}
			}
			Anim.Evaluate(extraTime, extraPhase);
			if (poseBones == null)
			{
				List<Transform> list = new List<Transform>
				{
					Rig.pelvis, Rig.cintura, Rig.torso, Rig.cuello, Rig.cabeza, Rig.contrapeso, Rig.hombroL, Rig.brazoL, Rig.antebrazoL, Rig.manoL,
					Rig.hombroR, Rig.brazoR, Rig.antebrazoR, Rig.manoR, Rig.musloL, Rig.piernaL, Rig.pieL, Rig.puntaL, Rig.musloR, Rig.piernaR,
					Rig.pieR, Rig.puntaR
				};
				list.RemoveAll((Transform b) => b == null);
				poseBones = list.ToArray();
				cleanRot = new Quaternion[poseBones.Length];
			}
			for (int num = 0; num < poseBones.Length; num++)
			{
				cleanRot[num] = poseBones[num].localRotation;
			}
			if (Rig.pelvis != null)
			{
				cleanPelvis = Rig.pelvis.localPosition;
			}
		}

		private void RestoreTorsoBase()
		{
			for (int i = 0; i < rigidBones.Length; i++)
			{
				if (rigidBones[i] != null)
				{
					rigidBones[i].localPosition = rigidBase[i];
				}
			}
		}

		public void ResetSprings()
		{
			torsoInit = false;
			torsoLag = (prevTorsoLag = 0f);
			lean = default;
			counterweight = default;
			lastCwPos = Vector3.zero;
			lastCwVel = Vector3.zero;
		}

		public void ResetPose()
		{
			RestoreTorsoBase();
			torsoInit = false;
			torsoLag = (prevTorsoLag = 0f);
			lean = default;
			counterweight = default;
			lastCwPos = Vector3.zero;
			lastCwVel = Vector3.zero;
			ClearContactLayers();
			if (Rig != null && Rig.contrapeso != null)
			{
				Rig.contrapeso.localRotation = counterweightBase;
			}
			if (vent != null)
			{
				vent.ResetGauge();
			}
			if (cableRig != null)
			{
				cableRig.ResetCables();
			}
			if (Anim != null && Anim.Ready)
			{
				Anim.ResetLocomotion();
				EvaluarClip(0f, 0f);
			}
			tickRootInit = false;
			Feet?.Reset(plantNow: true);
		}

		private void StepTorso(float dt)
		{
			float y = base.transform.eulerAngles.y;
			if (!torsoInit || Mathf.Abs(Mathf.DeltaAngle(lastTickYaw, y)) > 75f)
			{
				torsoYaw.value = y;
				torsoYaw.velocity = 0f;
				torsoLag = (prevTorsoLag = 0f);
				torsoInit = true;
			}
			lastTickYaw = y;
			prevTorsoLag = torsoLag;
			if (!(dt <= 0f))
			{
				bool actionManual = Anim.ActionManual;
				float frequency = ((data != null) ? Mathf.Max(data.frecuenciaTorso, 3.5f) : 3.5f);
				float damping = ((data != null) ? Mathf.Clamp(data.amortiguacionTorso, 0.55f, 1f) : 0.75f);
				if (actionManual)
				{
					frequency = 10f;
					damping = 0.9f;
				}
				float target = torsoYaw.value + Mathf.DeltaAngle(torsoYaw.value, y);
				torsoYaw.Step(target, frequency, damping, dt);
				float num = ((data != null) ? Mathf.Min(data.limiteCintura, 22f) : 20f);
				if (actionManual)
				{
					num = Mathf.Min(num, 8f);
				}
				float num2 = Mathf.DeltaAngle(y, torsoYaw.value);
				if (Mathf.Abs(num2) > num)
				{
					num2 = Mathf.Clamp(num2, 0f - num, num);
					torsoYaw.value = y + num2;
				}
				torsoLag = num2;
			}
		}

		private void ApplyTorsoLag(float lag)
		{
			if (Rig.cintura != null && Mathf.Abs(lag) > 0.01f)
			{
				Rig.cintura.rotation = Quaternion.AngleAxis(lag, Vector3.up) * Rig.cintura.rotation;
			}
		}

		private void ApplyLean()
		{
			if (!(Rig.torso == null) && !(lean.value.sqrMagnitude < 0.0001f))
			{
				Vector3 value = lean.value;
				value.x = Mathf.Clamp(value.x, -16f, 16f);
				value.z = Mathf.Clamp(value.z, -12f, 12f);
				Rig.torso.rotation = Quaternion.AngleAxis(value.x, base.transform.right) * Quaternion.AngleAxis(value.z, base.transform.forward) * Rig.torso.rotation;
				if (Rig.cabeza != null)
				{
					Rig.cabeza.rotation = Quaternion.AngleAxis(value.x * 0.5f, base.transform.right) * Rig.cabeza.rotation;
				}
			}
		}

		private void ApplyProcedural(float dt)
		{
			float y = base.transform.eulerAngles.y;
			if (Rig.contrapeso != null && lastCwPos == Vector3.zero)
			{
				lastCwPos = Rig.contrapeso.position;
			}
			lean.Step(Vector3.zero, 2.6f, 0.45f, dt);
			ApplyLean();
			if (vibracionMotor > 0f && Rig.torso != null)
			{
				float num = Time.time * frecuenciaMotor + idleNoiseSeed;
				Vector3 direction = new Vector3(Mathf.PerlinNoise(num, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, num) - 0.5f, 0f) * (2f * vibracionMotor);
				Rig.torso.position += base.transform.TransformDirection(direction);
			}
			if (Rig.contrapeso != null && dt > 0f)
			{
				Vector3 position = Rig.contrapeso.position;
				Vector3 vector = (position - lastCwPos) / dt;
				Vector3 vector2 = (vector - lastCwVel) / dt;
				if (vector.sqrMagnitude > 400f)
				{
					vector = Vector3.zero;
					vector2 = Vector3.zero;
				}
				lastCwPos = position;
				lastCwVel = vector;
				Vector3 vector3 = base.transform.InverseTransformDirection(Vector3.ClampMagnitude(vector2, 40f));
				float num2 = Mathf.DeltaAngle(lastRootYaw, y) / dt;
				Vector3 target = new Vector3(Mathf.Clamp(vector3.z * inerciaContrapeso, -25f, 25f), 0f, Mathf.Clamp((0f - vector3.x) * inerciaContrapeso + num2 * 0.02f, -20f, 20f));
				counterweight.Step(target, frecuenciaContrapeso, amortiguacionContrapeso, dt);
				float num3 = ((Rig.pelvis != null) ? Mathf.InverseLerp(0.4f, 0.85f, Vector3.Dot(Rig.pelvis.up, Vector3.up)) : 1f);
				Rig.contrapeso.localRotation = Rig.contrapeso.localRotation * Quaternion.Euler(counterweight.value.x * num3, 0f, counterweight.value.z * num3);
			}
			lastRootYaw = y;
			ApplyContactLayers(dt);
			if (Rig.piston != null)
			{
				Rig.piston.localPosition = pistonBase + Vector3.forward * (Mathf.Clamp01(Signals.piston) * Rig.recorridoPiston);
			}
			ApplyEyes();
			ApplySuperVisuals(dt);
		}

		private void ApplyEyes()
		{
			Renderer[] lucesEmisivas = Rig.lucesEmisivas;
			if (lucesEmisivas == null || mpb == null)
			{
				return;
			}
			float num = Mathf.Clamp01(Signals.ojos) * eyeOverride;
			int num2 = Mathf.Min(lucesEmisivas.Length, eyeBaseColors.Length);
			for (int i = 0; i < num2; i++)
			{
				if (!(lucesEmisivas[i] == null))
				{
					lucesEmisivas[i].GetPropertyBlock(mpb);
					mpb.SetColor(EmissiveColorId, eyeBaseColors[i] * num);
					lucesEmisivas[i].SetPropertyBlock(mpb);
				}
			}
		}

		public void ResetSuperVisuals()
		{
			SvEnsure();
			if (!svReady)
			{
				return;
			}
			for (int i = 0; i < svSeguros.Length; i++)
			{
				svSegurosMuelle[i] = default;
				if (svSeguros[i] != null)
				{
					svSeguros[i].localRotation = svSegurosBind[i];
				}
			}
			SvSetLuces(0f, force: true);
			svEstelaOn = false;
			for (int j = 0; j < svEstelas.Length; j++)
			{
				TrailRenderer trailRenderer = svEstelas[j];
				if (!(trailRenderer == null))
				{
					trailRenderer.emitting = false;
					trailRenderer.Clear();
					svEstelasPrev[j] = trailRenderer.transform.position;
				}
			}
		}

		private void ApplySuperVisuals(float dt)
		{
			SvEnsure();
			if (!svReady || Signals == null)
			{
				return;
			}
			if (svSeguros.Length != 0)
			{
				float num = Mathf.Max(0f, aperturaSeguros);
				float target = Mathf.Clamp01(Signals.seguros) * num;
				for (int i = 0; i < svSeguros.Length; i++)
				{
					Transform transform = svSeguros[i];
					if (transform == null)
					{
						continue;
					}
					Spring1 spring = svSegurosMuelle[i];
					spring.Step(target, 9f * ((i == 0) ? 1f : 0.86f), 0.38f, dt);
					float num2 = num * 1.1f;
					if (spring.value > num2)
					{
						spring.value = num2;
						if (spring.velocity > 0f)
						{
							spring.velocity = (0f - spring.velocity) * 0.3f;
						}
					}
					else if (spring.value < 0f)
					{
						spring.value = 0f;
						if (spring.velocity < 0f)
						{
							spring.velocity = (0f - spring.velocity) * 0.3f;
						}
					}
					svSegurosMuelle[i] = spring;
					transform.localRotation = svSegurosBind[i] * Quaternion.Euler(spring.value, 0f, 0f);
				}
			}
			if (svLuces.Length != 0)
			{
				SvSetLuces(Mathf.Clamp01(Signals.articulaciones), force: false);
			}
			if (svEstelas.Length == 0)
			{
				return;
			}
			float estela = Signals.estela;
			bool flag = (svEstelaOn ? (estela > 0.45f) : (estela > 0.55f));
			bool flag2 = flag != svEstelaOn;
			svEstelaOn = flag;
			for (int j = 0; j < svEstelas.Length; j++)
			{
				TrailRenderer trailRenderer = svEstelas[j];
				if (!(trailRenderer == null))
				{
					Vector3 position = trailRenderer.transform.position;
					if ((position - svEstelasPrev[j]).sqrMagnitude > 1f)
					{
						trailRenderer.Clear();
					}
					svEstelasPrev[j] = position;
					if (flag2 || trailRenderer.emitting != flag)
					{
						trailRenderer.emitting = flag;
					}
				}
			}
		}

		private void SvSetLuces(float k, bool force)
		{
			if (svLuces == null || svLuces.Length == 0 || svMpb == null)
			{
				return;
			}
			if (k <= 0.001f)
			{
				if (!force && svLuzAplicada == 0f)
				{
					return;
				}
				for (int i = 0; i < svLuces.Length; i++)
				{
					Renderer renderer = svLuces[i];
					if (!(renderer == null))
					{
						renderer.GetPropertyBlock(svMpb);
						svMpb.SetColor(SvEmissiveId, Color.black);
						renderer.SetPropertyBlock(svMpb);
					}
				}
				svLuzAplicada = 0f;
				return;
			}
			float time = Time.time;
			for (int j = 0; j < svLuces.Length; j++)
			{
				Renderer renderer2 = svLuces[j];
				if (!(renderer2 == null))
				{
					float num = Mathf.PerlinNoise(time * 31f + (float)j * 1.73f, (float)j * 0.61f);
					float num3;
					if (k < 0.98f)
					{
						float num2 = ((num > 0.62f) ? 1f : Mathf.Lerp(0.25f, 0.8f, num));
						num3 = k * k * num2;
					}
					else
					{
						float num4 = Mathf.PerlinNoise(time * 7f + (float)j * 0.9f, 3.1f);
						num3 = 0.9f + 0.1f * num4;
					}
					renderer2.GetPropertyBlock(svMpb);
					svMpb.SetColor(SvEmissiveId, emisionArticulacion * num3);
					renderer2.SetPropertyBlock(svMpb);
				}
			}
			svLuzAplicada = k;
		}

		private void SvEnsure()
		{
			if (svReady)
			{
				return;
			}
			RobotRig robotRig = ((Rig != null) ? Rig : GetComponent<RobotRig>());
			if (robotRig == null)
			{
				return;
			}
			Transform[] segurosAntebrazo = robotRig.segurosAntebrazo;
			int num = ((segurosAntebrazo != null) ? segurosAntebrazo.Length : 0);
			svSeguros = new Transform[num];
			svSegurosBind = new Quaternion[num];
			svSegurosMuelle = new Spring1[num];
			for (int i = 0; i < num; i++)
			{
				svSeguros[i] = segurosAntebrazo[i];
				svSegurosBind[i] = ((segurosAntebrazo[i] != null) ? segurosAntebrazo[i].localRotation : Quaternion.identity);
			}
			Renderer[] lucesArticulacion = robotRig.lucesArticulacion;
			svLuces = ((lucesArticulacion != null) ? ((Renderer[])lucesArticulacion.Clone()) : new Renderer[0]);
			svMpb = new MaterialPropertyBlock();
			svLuzAplicada = -1f;
			Transform[] anclasEstela = robotRig.anclasEstela;
			int num2 = ((anclasEstela != null) ? anclasEstela.Length : 0);
			svEstelas = new TrailRenderer[num2];
			svEstelasPrev = new Vector3[num2];
			for (int j = 0; j < num2; j++)
			{
				if (!(anclasEstela[j] == null))
				{
					svEstelas[j] = anclasEstela[j].GetComponent<TrailRenderer>();
					svEstelasPrev[j] = anclasEstela[j].position;
					if (svEstelas[j] != null)
					{
						svEstelas[j].emitting = false;
					}
				}
			}
			svEstelaOn = false;
			svReady = true;
		}
	}
}
