using System;
using UnityEngine;

namespace TurnoDeNoche
{
	public struct Spring1
	{
		public float value;

		public float velocity;

		public void Step(float target, float frequency, float damping, float dt)
		{
			if (!(dt <= 0f))
			{
				float num = MathF.PI * 2f * Mathf.Max(0.01f, frequency);
				int num2 = Mathf.CeilToInt(dt / 0.008f);
				float num3 = dt / (float)num2;
				for (int i = 0; i < num2; i++)
				{
					float num4 = num * num * (target - value) - 2f * damping * num * velocity;
					velocity += num4 * num3;
					value += velocity * num3;
				}
			}
		}
	}
}
