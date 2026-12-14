using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	public sealed class PressureVent : MonoBehaviour
	{
		public Transform salida;

		public Transform aguja;

		[Tooltip("Ángulo de la aguja (grados sobre X local) sin presión y a plena presión.")]
		public float anguloMin = -125f;

		[Tooltip("Ángulo de la aguja (grados sobre X local) sin presión y a plena presión.")]
		public float anguloMax = 125f;

		[Range(0f, 1f)]
		public float umbralSiseo = 0.55f;

		private const float RitmoDescarga = 2.5f;

		private PoseSignals signals;

		private Spring1 needle;

		private Quaternion needleRest = Quaternion.identity;

		private float lastPresion;

		private float hissTimer;

		private bool discharged;

		private void Awake()
		{
			signals = GetComponent<PoseSignals>();
			if (aguja != null)
			{
				needleRest = aguja.localRotation;
			}
		}

		private void LateUpdate()
		{
			if (signals == null)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			if (deltaTime <= 0f)
			{
				return;
			}
			float num = Mathf.Clamp01(signals.presion);
			needle.Step(num, 5f, 0.4f, deltaTime);
			if (aguja != null)
			{
				float num2 = ((num > 0.8f) ? (Mathf.Sin(Time.time * 47f) * 15f * (num - 0.8f)) : 0f);
				float t = Mathf.Clamp(needle.value, -0.1f, 1.1f);
				aguja.localRotation = needleRest * Quaternion.AngleAxis(Mathf.LerpUnclamped(anguloMin, anguloMax, t) + num2, Vector3.right);
			}
			if (salida != null)
			{
				if (num > umbralSiseo)
				{
					hissTimer -= deltaTime;
					if (hissTimer <= 0f)
					{
						float num3 = (num - umbralSiseo) / Mathf.Max(0.01f, 1f - umbralSiseo);
						Emit(0.1f + 0.25f * num3);
						hissTimer = Mathf.Lerp(0.16f, 0.06f, num3);
					}
				}
				else
				{
					hissTimer = 0f;
				}
				if (!discharged && lastPresion > 0.6f && lastPresion - num > Mathf.Max(0.02f, 2.5f * deltaTime))
				{
					Emit(0.9f);
					discharged = true;
				}
				if (num < 0.2f)
				{
					discharged = false;
				}
			}
			lastPresion = num;
		}

		private void Emit(float amount)
		{
			Fx i = Fx.I;
			if (i != null)
			{
				i.Steam(salida.position, salida.forward, amount);
			}
		}

		public void ResetGauge()
		{
			needle = default;
			lastPresion = 0f;
			hissTimer = 0f;
			discharged = false;
			if (aguja != null)
			{
				aguja.localRotation = needleRest * Quaternion.AngleAxis(anguloMin, Vector3.right);
			}
		}
	}
}
