using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct ArenaBounds
	{
		public Vector3 centro;

		public Vector2 mitad;

		public float giro;

		private Quaternion Rot => Quaternion.Euler(0f, giro, 0f);

		public static ArenaBounds Default => new ArenaBounds(Vector3.zero, new Vector2(7f, 5f), 0f);

		public ArenaBounds(Vector3 center, Vector2 half, float yaw)
		{
			centro = center;
			mitad = half;
			giro = yaw;
		}

		public Vector3 ToLocal(Vector3 world)
		{
			return Quaternion.Inverse(Rot) * (world - centro);
		}

		public Vector3 ToWorld(Vector3 local)
		{
			return centro + Rot * local;
		}

		public Vector3 Clamp(Vector3 world, float radius)
		{
			Vector3 local = ToLocal(world);
			local.x = Mathf.Clamp(local.x, 0f - mitad.x + radius, mitad.x - radius);
			local.z = Mathf.Clamp(local.z, 0f - mitad.y + radius, mitad.y - radius);
			local.y = 0f;
			return ToWorld(local);
		}

		public float FreeDistance(Vector3 world, Vector3 direction, float radius)
		{
			Vector3 vector = ToLocal(world);
			Vector3 vector2 = Quaternion.Inverse(Rot) * direction;
			float num = float.MaxValue;
			if (vector2.x > 0.0001f)
			{
				num = Mathf.Min(num, (mitad.x - radius - vector.x) / vector2.x);
			}
			if (vector2.x < -0.0001f)
			{
				num = Mathf.Min(num, (0f - mitad.x + radius - vector.x) / vector2.x);
			}
			if (vector2.z > 0.0001f)
			{
				num = Mathf.Min(num, (mitad.y - radius - vector.z) / vector2.z);
			}
			if (vector2.z < -0.0001f)
			{
				num = Mathf.Min(num, (0f - mitad.y + radius - vector.z) / vector2.z);
			}
			return Mathf.Max(0f, num);
		}

		public float DistanceToEdge(Vector3 world, float radius)
		{
			Vector3 vector = ToLocal(world);
			float a = mitad.x - radius - Mathf.Abs(vector.x);
			float b = mitad.y - radius - Mathf.Abs(vector.z);
			return Mathf.Max(0f, Mathf.Min(a, b));
		}
	}
}
