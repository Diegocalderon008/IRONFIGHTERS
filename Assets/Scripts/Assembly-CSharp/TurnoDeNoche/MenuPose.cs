using UnityEngine;

namespace TurnoDeNoche
{
	public sealed class MenuPose
	{
		private struct Def
		{
			public Vector3 pelvis;

			public Vector3 hip;

			public Vector3 waist;

			public Vector3 chest;

			public Vector3 head;

			public Vector3 handR;

			public Vector3 elbowR;

			public Vector3 wristR;

			public Vector3 handL;

			public Vector3 elbowL;

			public Vector3 wristL;

			public Vector3 footL;

			public Vector3 footR;

			public float yawL;

			public float yawR;
		}

		private static readonly Def Remache = new Def
		{
			pelvis = new Vector3(0f, -0.07f, 0f),
			chest = new Vector3(-4f, 0f, 0f),
			head = new Vector3(4f, 0f, 0f),
			handR = new Vector3(0.98f, 1.84f, 0.12f),
			elbowR = new Vector3(1.2f, 1.2f, -0.05f),
			handL = new Vector3(-0.8f, 1.08f, 0.3f),
			elbowL = new Vector3(-1.2f, 1.4f, -0.3f),
			footL = new Vector3(-0.36f, 0.15f, 0.08f),
			footR = new Vector3(0.36f, 0.15f, -0.06f),
			yawL = -14f,
			yawR = 14f
		};

		private static readonly Def Vertice = new Def
		{
			pelvis = new Vector3(0.04f, -0.05f, 0f),
			hip = new Vector3(0f, -6f, 3f),
			waist = new Vector3(0f, -3f, -2f),
			chest = new Vector3(-4f, -2f, -1f),
			head = new Vector3(6f, -4f, 0f),
			handR = new Vector3(0.5f, 1.8f, 0.36f),
			elbowR = new Vector3(0.8f, 1.35f, -0.05f),
			handL = new Vector3(-0.56f, 1.3f, 0.08f),
			elbowL = new Vector3(-0.8f, 1.6f, -0.3f),
			footL = new Vector3(-0.22f, 0.13f, 0.14f),
			footR = new Vector3(0.22f, 0.13f, -0.06f),
			yawL = -12f,
			yawR = 14f
		};

		private readonly Def def;

		private readonly RobotRig rig;

		private readonly Transform root;

		private readonly float phase;

		private readonly Vector3 pelvisBind;

		private readonly Vector3 torsoBind;

		private readonly Transform[] upper;

		private readonly Quaternion[] bind;

		private readonly Quaternion[] saved;

		private float weight = 1f;

		private const int Hip = 0;

		private const int Waist = 1;

		private const int Chest = 2;

		private const int Neck = 3;

		private const int Head = 4;

		private const int ShoulderL = 5;

		private const int ArmL = 6;

		private const int ForeL = 7;

		private const int HandL = 8;

		private const int ShoulderR = 9;

		private const int ArmR = 10;

		private const int ForeR = 11;

		private const int HandR = 12;

		public float HalfWidth
		{
			get
			{
				if (!(def.handR.x > 0.8f))
				{
					return 0.72f;
				}
				return 1.06f;
			}
		}

		private MenuPose(RobotRig rig, Transform root, Def def, float phase)
		{
			this.rig = rig;
			this.root = root;
			this.def = def;
			this.phase = phase;
			upper = new Transform[13]
			{
				rig.pelvis, rig.cintura, rig.torso, rig.cuello, rig.cabeza, rig.hombroL, rig.brazoL, rig.antebrazoL, rig.manoL, rig.hombroR,
				rig.brazoR, rig.antebrazoR, rig.manoR
			};
			bind = new Quaternion[upper.Length + 4];
			saved = new Quaternion[upper.Length];
			for (int i = 0; i < upper.Length; i++)
			{
				bind[i] = ((upper[i] != null) ? upper[i].localRotation : Quaternion.identity);
			}
			Transform[] array = new Transform[4] { rig.musloL, rig.piernaL, rig.musloR, rig.piernaR };
			for (int j = 0; j < 4; j++)
			{
				bind[upper.Length + j] = ((array[j] != null) ? array[j].localRotation : Quaternion.identity);
			}
			pelvisBind = rig.pelvis.localPosition;
			torsoBind = root.InverseTransformPoint(rig.torso.position);
		}

		public static MenuPose Create(RobotRig rig, Transform root, string id, float phase)
		{
			if (rig == null || root == null || rig.pelvis == null || rig.torso == null)
			{
				return null;
			}
			if (id == "remache")
			{
				return new MenuPose(rig, root, Remache, phase);
			}
			if (id == "vertice")
			{
				return new MenuPose(rig, root, Vertice, phase);
			}
			return null;
		}

		public void Apply(bool busy, float boot, float now, float dt)
		{
			weight = Mathf.MoveTowards(weight, busy ? 0f : 1f, dt / (busy ? 0.14f : 0.6f));
			if (weight <= 0.001f)
			{
				return;
			}
			float num = weight * weight * (3f - 2f * weight);
			float num2 = now + phase;
			float num3 = Mathf.Sin(num2 * 1.5f);
			float num4 = Mathf.Sin(num2 * 0.37f);
			float num5 = 1f - Mathf.Clamp01(boot);
			num5 = num5 * num5 * (3f - 2f * num5);
			for (int i = 0; i < upper.Length; i++)
			{
				if (upper[i] != null)
				{
					saved[i] = upper[i].localRotation;
				}
			}
			Vector3 vector = Vector3.zero;
			Vector3 vector2 = Vector3.zero;
			Quaternion fromRot = Quaternion.identity;
			Quaternion fromRot2 = Quaternion.identity;
			if (rig.pieL != null)
			{
				vector = rig.pieL.position;
				fromRot = rig.pieL.rotation;
			}
			if (rig.pieR != null)
			{
				vector2 = rig.pieR.position;
				fromRot2 = rig.pieR.rotation;
			}
			Vector3 localPosition = rig.pelvis.localPosition;
			Vector3 b = pelvisBind + def.pelvis + new Vector3(0f, num3 * 0.006f - num5 * 0.06f, 0f);
			rig.pelvis.localPosition = Vector3.Lerp(localPosition, b, num);
			Set(0, def.hip);
			Set(1, def.waist);
			Set(2, def.chest + new Vector3(num3 * 1.2f + num5 * 11f, num4 * 1.5f, 0f));
			Set(3, Vector3.zero);
			Set(4, Vector3.zero);
			if (rig.cabeza != null)
			{
				rig.cabeza.rotation = root.rotation * Quaternion.Euler(def.head + new Vector3(num5 * 24f, num4 * 7f * (1f - num5), 0f));
			}
			Vector3 vector3 = new Vector3(0f, num3 * 0.009f, 0f);
			Arm(5, def.handL + vector3, def.elbowL, def.wristL);
			Arm(9, def.handR + vector3, def.elbowR, def.wristR);
			if (num < 0.999f)
			{
				for (int j = 0; j < upper.Length; j++)
				{
					if (upper[j] != null)
					{
						upper[j].localRotation = Quaternion.Slerp(saved[j], upper[j].localRotation, num);
					}
				}
			}
			Leg(rig.musloL, rig.piernaL, rig.pieL, upper.Length, left: true, vector, fromRot, def.footL, def.yawL, num);
			Leg(rig.musloR, rig.piernaR, rig.pieR, upper.Length + 2, left: false, vector2, fromRot2, def.footR, def.yawR, num);
		}

		private void Set(int i, Vector3 euler)
		{
			if (upper[i] != null)
			{
				upper[i].localRotation = bind[i] * Quaternion.Euler(euler);
			}
		}

		private void Arm(int s, Vector3 hand, Vector3 elbow, Vector3 wrist)
		{
			Set(s, Vector3.zero);
			Transform transform = upper[s + 1];
			Transform transform2 = upper[s + 2];
			Transform transform3 = upper[s + 3];
			if (!(transform == null) && !(transform2 == null) && !(transform3 == null))
			{
				transform.localRotation = bind[s + 1];
				transform2.localRotation = bind[s + 2] * Quaternion.Euler(-30f, 0f, 0f);
				Transform torso = rig.torso;
				TwoBoneIK.Solve(transform, transform2, transform3, torso.TransformPoint(hand - torsoBind), torso.TransformPoint(elbow - torsoBind), 1f);
				transform3.localRotation = bind[s + 3] * Quaternion.Euler(wrist);
			}
		}

		private void Leg(Transform thigh, Transform shin, Transform foot, int b, bool left, Vector3 from, Quaternion fromRot, Vector3 to, float yaw, float w)
		{
			if (!(thigh == null) && !(shin == null) && !(foot == null))
			{
				Vector3 target = Vector3.Lerp(from, root.TransformPoint(to), w);
				thigh.localRotation = bind[b];
				shin.localRotation = bind[b + 1] * Quaternion.Euler(25f, 0f, 0f);
				TwoBoneIK.Solve(thigh, shin, foot, target, TwoBoneIK.KneePole(thigh, target, left, root.rotation), 1f);
				foot.rotation = Quaternion.Slerp(fromRot, root.rotation * Quaternion.Euler(0f, yaw, 0f), w);
			}
		}
	}
}
