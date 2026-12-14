using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct Spring3
	{
		public Vector3 value;

		public Vector3 velocity;

		public void Step(Vector3 target, float frequency, float damping, float dt)
		{
			if (!(dt <= 0f))
			{
				float num = MathF.PI * 2f * Mathf.Max(0.01f, frequency);
				int num2 = Mathf.CeilToInt(dt / 0.008f);
				float num3 = dt / (float)num2;
				for (int i = 0; i < num2; i++)
				{
					Vector3 vector = num * num * (target - value) - 2f * damping * num * velocity;
					velocity += vector * num3;
					value += velocity * num3;
				}
			}
		}
	}
}
