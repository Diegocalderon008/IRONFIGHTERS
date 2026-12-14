using System;
using UnityEngine;

namespace TurnoDeNoche
{
	public sealed class FootSystem
	{
		private sealed class Foot
		{
			public Transform thigh;

			public Transform shin;

			public Transform foot;

			public bool left;

			public bool planted;

			public bool stepping;

			public bool releasing;

			public Vector3 plantPos;

			public Vector3 stepFrom;

			public Vector3 releaseFrom;

			public Vector3 lastFk;

			public Vector3 fkVel;

			public Quaternion plantRot;

			public Quaternion stepFromRot;

			public Quaternion releaseFromRot;

			public float stepT;

			public float releaseT;

			public float stepDur;

			public float prevSignal = 1f;
		}

		private const float GiroLibre = 22f;

		private const float GiroPaso = 50f;

		private const float PivoteGradosSeg = 420f;

		private readonly Foot[] feet = new Foot[2]
		{
			new Foot
			{
				left = true
			},
			new Foot
			{
				left = false
			}
		};

		private Transform root;

		private RobotData data;

		private float ankle = 0.12f;

		private float weight = 1f;

		private float weightTarget = 1f;

		private readonly Vector3[] fkPos = new Vector3[2];

		private readonly Quaternion[] fkRot = new Quaternion[2];

		public bool Enabled
		{
			get
			{
				return weightTarget > 0.5f;
			}
			set
			{
				weightTarget = (value ? 1f : 0f);
			}
		}

		public float Weight => weight;

		public event Action<bool, float, Vector3> Footstep;

		public void SnapWeight()
		{
			weight = weightTarget;
		}

		public void Init(RobotRig rig, RobotData robot, Transform rootTransform)
		{
			root = rootTransform;
			data = robot;
			ankle = rig.alturaTobillo;
			feet[0].thigh = rig.musloL;
			feet[0].shin = rig.piernaL;
			feet[0].foot = rig.pieL;
			feet[1].thigh = rig.musloR;
			feet[1].shin = rig.piernaR;
			feet[1].foot = rig.pieR;
		}

		public bool IsPlanted(bool left)
		{
			Foot foot = feet[(!left) ? 1u : 0u];
			if (weight > 0.5f)
			{
				return foot.planted;
			}
			return false;
		}

		public void Reset(bool plantNow)
		{
			for (int i = 0; i < 2; i++)
			{
				Foot foot = feet[i];
				if (!(foot.foot == null))
				{
					foot.stepping = false;
					foot.releasing = false;
					foot.planted = plantNow;
					foot.plantPos = Flat(foot.foot.position);
					foot.plantRot = FlatRot(foot.foot.rotation);
					foot.lastFk = foot.foot.position;
					foot.fkVel = Vector3.zero;
					foot.prevSignal = 1f;
				}
			}
		}

		private Vector3 Flat(Vector3 p)
		{
			return new Vector3(p.x, ankle, p.z);
		}

		private static Quaternion FlatRot(Quaternion q)
		{
			Vector3 vector = q * Vector3.forward;
			vector.y = 0f;
			if (vector.sqrMagnitude < 1E-05f)
			{
				vector = Vector3.forward;
			}
			return Quaternion.LookRotation(vector.normalized, Vector3.up);
		}

		private static float Yaw(Quaternion q)
		{
			Vector3 vector = q * Vector3.forward;
			return Mathf.Atan2(vector.x, vector.z) * 57.29578f;
		}

		public void Tick(float dt, PoseSignals signals)
		{
			Tick(dt, signals, null);
		}

		public void Tick(float dt, PoseSignals signals, RobotAnimator anim)
		{
			weight = Mathf.MoveTowards(weight, weightTarget, dt / 0.15f);
			float num = ((data != null) ? data.derivaMaximaPie : 0.28f);
			float stepDur = ((data != null) ? Mathf.Clamp(data.duracionPasoCorrectivo, 0.12f, 0.18f) : 0.16f);
			bool flag = anim != null && anim.LocoBlend > 0.5f;
			for (int i = 0; i < 2; i++)
			{
				Foot foot = feet[i];
				Foot foot2 = feet[1 - i];
				if (foot.foot == null)
				{
					continue;
				}
				Vector3 position = foot.foot.position;
				if (dt > 0f)
				{
					foot.fkVel = (position - foot.lastFk) / dt;
				}
				foot.lastFk = position;
				float num2 = (foot.left ? signals.apoyoL : signals.apoyoR);
				if (flag)
				{
					num2 = anim.LocoPlant(foot.left);
				}
				if (weightTarget < 0.5f)
				{
					foot.planted = false;
					foot.stepping = false;
					foot.releasing = false;
					foot.prevSignal = num2;
					continue;
				}
				if (foot.planted)
				{
					if (num2 < 0.5f)
					{
						foot.planted = false;
						foot.releasing = true;
						foot.releaseT = 0f;
						foot.releaseFrom = foot.plantPos;
						foot.releaseFromRot = foot.plantRot;
					}
					else
					{
						Vector3 vector = position - foot.plantPos;
						vector.y = 0f;
						float num3 = Mathf.DeltaAngle(Yaw(foot.plantRot), Yaw(foot.foot.rotation));
						bool flag2 = foot2.stepping && foot2.stepT < 0.55f;
						float magnitude = vector.magnitude;
						if ((magnitude > num || Mathf.Abs(num3) > 50f) && (!flag2 || magnitude > num * 1.8f))
						{
							foot.planted = false;
							foot.stepping = true;
							foot.stepT = 0f;
							foot.stepDur = stepDur;
							foot.stepFrom = foot.plantPos;
							foot.stepFromRot = foot.plantRot;
						}
						else if (Mathf.Abs(num3) > 22f && dt > 0f)
						{
							float angle = Mathf.Clamp(num3 - Mathf.Sign(num3) * 22f, -420f * dt, 420f * dt);
							foot.plantRot = Quaternion.AngleAxis(angle, Vector3.up) * foot.plantRot;
						}
					}
				}
				else if (foot.stepping)
				{
					foot.stepT += dt / Mathf.Max(0.05f, foot.stepDur);
					if (foot.stepT >= 1f)
					{
						foot.stepping = false;
						Plant(foot, position, 0.55f);
					}
				}
				else
				{
					if (foot.releasing)
					{
						foot.releaseT += dt / 0.08f;
						if (foot.releaseT >= 1f)
						{
							foot.releasing = false;
						}
					}
					if (num2 >= 0.5f)
					{
						bool flag3 = foot.prevSignal < 0.5f;
						if (position.y > ankle + 0.035f && foot.fkVel.y > -0.2f && dt > 0f)
						{
							foot.stepping = true;
							foot.stepT = 0f;
							foot.stepDur = 0.1f;
							foot.stepFrom = foot.foot.position;
							foot.stepFromRot = foot.foot.rotation;
							foot.releasing = false;
						}
						else if (flag3)
						{
							Plant(foot, position, Mathf.Clamp01(0.45f + Mathf.Max(0f, 0f - foot.fkVel.y) * 0.35f + foot.fkVel.magnitude * 0.12f));
						}
						else if (position.y < ankle + 0.03f)
						{
							Plant(foot, position, 0f);
						}
					}
				}
				foot.prevSignal = num2;
			}
		}

		private void Plant(Foot f, Vector3 fk, float intensity)
		{
			f.planted = true;
			f.releasing = false;
			f.plantPos = Flat(fk);
			f.plantRot = FlatRot(f.foot.rotation);
			if (intensity > 0f)
			{
				Footstep?.Invoke(f.left, intensity, f.plantPos);
			}
		}

		public void Apply()
		{
			if (weight <= 0.001f || root == null)
			{
				return;
			}
			float num = ((data != null) ? data.alturaPaso : 0.1f);
			for (int i = 0; i < 2; i++)
			{
				Foot foot = feet[i];
				if (foot.foot == null || foot.thigh == null || foot.shin == null)
				{
					continue;
				}
				fkPos[i] = foot.foot.position;
				fkRot[i] = foot.foot.rotation;
				Vector3 vector;
				Quaternion b;
				if (foot.planted)
				{
					vector = foot.plantPos;
					b = foot.plantRot;
				}
				else if (foot.stepping)
				{
					float num2 = Mathf.Clamp01(foot.stepT);
					float t = num2 * num2 * (3f - 2f * num2);
					Vector3 b2 = Flat(fkPos[i]);
					vector = Vector3.Lerp(foot.stepFrom, b2, t);
					float num3 = Mathf.Lerp(foot.stepFrom.y, ankle, t);
					vector.y = Mathf.Max(ankle, num3 + Mathf.Sin(num2 * MathF.PI) * num * ((foot.stepDur < 0.11f) ? 0.4f : 1f));
					b = Quaternion.Slerp(foot.stepFromRot, FlatRot(fkRot[i]), t);
				}
				else
				{
					vector = fkPos[i];
					b = fkRot[i];
					if (foot.releasing)
					{
						float t2 = Mathf.Clamp01(foot.releaseT);
						vector = Vector3.Lerp(foot.releaseFrom, vector, t2);
						b = Quaternion.Slerp(foot.releaseFromRot, b, t2);
					}
					vector.y = Mathf.Max(vector.y, ankle);
				}
				Vector3 pole = TwoBoneIK.KneePole(foot.thigh, vector, foot.left, root.rotation);
				TwoBoneIK.Solve(foot.thigh, foot.shin, foot.foot, vector, pole, weight);
				foot.foot.rotation = Quaternion.Slerp(fkRot[i], b, weight);
			}
		}
	}
}
