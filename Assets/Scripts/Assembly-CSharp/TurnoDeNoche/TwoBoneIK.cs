using UnityEngine;

namespace TurnoDeNoche
{
	public static class TwoBoneIK
	{
		public static Vector3 KneeDirection(Transform thigh, Vector3 target, bool left, Quaternion rootRotation)
		{
			Vector3 vector = rootRotation * Vector3.right;
			Vector3 vector2 = target - thigh.position;
			vector2 = ((vector2.sqrMagnitude > 1E-08f) ? vector2.normalized : (-(rootRotation * Vector3.up)));
			Vector3 vector3 = Vector3.Cross(vector2, vector);
			if (vector3.sqrMagnitude < 0.0001f)
			{
				vector3 = rootRotation * Vector3.forward;
			}
			vector3.Normalize();
			return (vector3 + (left ? (-vector) : vector) * 0.16f).normalized;
		}

		public static Vector3 KneePole(Transform thigh, Vector3 target, bool left, Quaternion rootRotation)
		{
			return thigh.position + KneeDirection(thigh, target, left, rootRotation) * 0.5f;
		}

		public static float KneeTwist(Vector3 hip, Vector3 knee, Vector3 ankle, Vector3 lateral)
		{
			if (Vector3.Angle(knee - hip, ankle - knee) < 12f)
			{
				return 0f;
			}
			Vector3 normalized = (ankle - hip).normalized;
			Vector3 vector = Vector3.ProjectOnPlane(knee - hip, normalized);
			Vector3 to = Vector3.Cross(normalized, lateral);
			if (vector.sqrMagnitude < 1E-06f || to.sqrMagnitude < 0.0001f)
			{
				return 0f;
			}
			return Vector3.Angle(vector, to);
		}

		public static void Solve(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole, float weight)
		{
			if (weight <= 0.0001f || upper == null || lower == null || end == null)
			{
				return;
			}
			Quaternion rotation = upper.rotation;
			Quaternion rotation2 = lower.rotation;
			Vector3 position = upper.position;
			Vector3 position2 = lower.position;
			Vector3 position3 = end.position;
			float magnitude = (position2 - position).magnitude;
			float magnitude2 = (position3 - position2).magnitude;
			if (!(magnitude < 0.0001f) && !(magnitude2 < 0.0001f))
			{
				float num = Mathf.Clamp((target - position).magnitude, Mathf.Abs(magnitude - magnitude2) + 0.001f, magnitude + magnitude2 - 0.001f);
				Vector3 vector = position - position2;
				Vector3 vector2 = position3 - position2;
				float num2 = Vector3.Angle(vector, vector2);
				float num3 = Mathf.Acos(Mathf.Clamp((magnitude * magnitude + magnitude2 * magnitude2 - num * num) / (2f * magnitude * magnitude2), -1f, 1f)) * 57.29578f;
				Vector3 axis = Vector3.Cross(vector, vector2);
				if (axis.sqrMagnitude < 1E-08f)
				{
					axis = Vector3.Cross(vector, pole - position2);
				}
				if (axis.sqrMagnitude < 1E-08f)
				{
					axis = upper.right;
				}
				axis.Normalize();
				lower.rotation = Quaternion.AngleAxis(num3 - num2, axis) * lower.rotation;
				position3 = end.position;
				Vector3 fromDirection = position3 - position;
				Vector3 toDirection = target - position;
				if (fromDirection.sqrMagnitude > 1E-08f && toDirection.sqrMagnitude > 1E-08f)
				{
					upper.rotation = Quaternion.FromToRotation(fromDirection, toDirection) * upper.rotation;
				}
				Vector3 normalized = toDirection.normalized;
				position2 = lower.position;
				Vector3 vector3 = Vector3.ProjectOnPlane(position2 - position, normalized);
				Vector3 to = Vector3.ProjectOnPlane(pole - position, normalized);
				if (vector3.sqrMagnitude > 1E-06f && to.sqrMagnitude > 1E-06f)
				{
					upper.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(vector3, to, normalized), normalized) * upper.rotation;
				}
				if (weight < 0.999f)
				{
					upper.rotation = Quaternion.Slerp(rotation, upper.rotation, weight);
					lower.rotation = Quaternion.Slerp(rotation2, lower.rotation, weight);
				}
			}
		}
	}
}
