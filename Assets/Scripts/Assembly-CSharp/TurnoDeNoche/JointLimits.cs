using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	public sealed class JointLimits : MonoBehaviour
	{
		public JointLimit[] limites = Array.Empty<JointLimit>();

		private Transform[] bones;

		public void Apply(RobotRig rig)
		{
			if (limites == null || limites.Length == 0 || rig == null)
			{
				return;
			}
			if (bones == null || bones.Length != limites.Length)
			{
				bones = new Transform[limites.Length];
				for (int i = 0; i < limites.Length; i++)
				{
					string text = limites[i].hueso ?? "";
					bool flag = text.StartsWith("Antebrazo", StringComparison.Ordinal) || text.StartsWith("Mano", StringComparison.Ordinal);
					bones[i] = (flag ? null : rig.Bone(text));
				}
			}
			for (int j = 0; j < limites.Length; j++)
			{
				Transform transform = bones[j];
				if (!(transform == null) && Clamp(transform.localRotation, limites[j].min, limites[j].max, out var result))
				{
					transform.localRotation = result;
				}
			}
		}

		public static Vector3 Decompose(Quaternion q, out Quaternion twist, out Quaternion swing)
		{
			if (q.w < 0f)
			{
				q = new Quaternion(0f - q.x, 0f - q.y, 0f - q.z, 0f - q.w);
			}
			float num = Mathf.Sqrt(q.x * q.x + q.w * q.w);
			twist = ((num > 1E-06f) ? new Quaternion(q.x / num, 0f, 0f, q.w / num) : Quaternion.identity);
			swing = q * Quaternion.Inverse(twist);
			float target = 2f * Mathf.Atan2(twist.x, twist.w) * 57.29578f;
			target = Mathf.DeltaAngle(0f, target);
			swing.ToAngleAxis(out var angle, out var axis);
			if (float.IsNaN(axis.x) || axis.sqrMagnitude < 1E-08f)
			{
				angle = 0f;
				axis = Vector3.up;
			}
			if (angle > 180f)
			{
				angle -= 360f;
			}
			return new Vector3(target, angle * axis.y, angle * axis.z);
		}

		public static Quaternion Compose(Vector3 angles)
		{
			Vector2 vector = new Vector2(angles.y, angles.z);
			float magnitude = vector.magnitude;
			return ((magnitude > 0.0001f) ? Quaternion.AngleAxis(magnitude, new Vector3(0f, vector.x / magnitude, vector.y / magnitude)) : Quaternion.identity) * Quaternion.AngleAxis(angles.x, Vector3.right);
		}

		public static bool Clamp(Quaternion q, Vector3 min, Vector3 max, out Quaternion result)
		{
			Vector3 vector = Decompose(q, out var _, out var _);
			Vector3 vector2 = new Vector3(Mathf.Clamp(vector.x, min.x, max.x), Mathf.Clamp(vector.y, min.y, max.y), Mathf.Clamp(vector.z, min.z, max.z));
			if ((vector2 - vector).sqrMagnitude < 0.01f)
			{
				result = q;
				return false;
			}
			result = Compose(vector2);
			return true;
		}
	}
}
