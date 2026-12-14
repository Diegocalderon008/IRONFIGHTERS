using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	public sealed class AudioLimiter : MonoBehaviour
	{
		private const float Threshold = 0.708f;

		private const float Knee = 0.794f;

		private const float Ceiling = 0.944f;

		private const float AttackSec = 0.001f;

		private const float ReleaseSec = 0.15f;

		private float gain = 1f;

		private float attackCoef;

		private float releaseCoef;

		private volatile float reductionDb;

		public float GainReductionDb => reductionDb;

		private void Awake()
		{
			Coefs(AudioSettings.outputSampleRate);
		}

		private void Coefs(int sampleRate)
		{
			float num = Mathf.Max(8000, sampleRate);
			attackCoef = 1f - Mathf.Exp(-1f / (0.001f * num));
			releaseCoef = 1f - Mathf.Exp(-1f / (0.15f * num));
		}

		public void ResetState()
		{
			gain = 1f;
			Coefs(AudioSettings.outputSampleRate);
		}

		private void OnAudioFilterRead(float[] data, int channels)
		{
			if (channels <= 0)
			{
				return;
			}
			float num = gain;
			float num2 = 1f;
			float num3 = attackCoef;
			float num4 = releaseCoef;
			for (int i = 0; i < data.Length; i += channels)
			{
				float num5 = 0f;
				for (int j = 0; j < channels; j++)
				{
					float num6 = data[i + j];
					if (!(num6 < 1000000f) || !(num6 > -1000000f))
					{
						data[i + j] = 0f;
						num6 = 0f;
					}
					if (num6 < 0f)
					{
						num6 = 0f - num6;
					}
					if (num6 > num5)
					{
						num5 = num6;
					}
				}
				float num7 = ((num5 > 0.708f) ? (0.708f / num5) : 1f);
				num += (num7 - num) * ((num7 < num) ? num3 : num4);
				if (num < num2)
				{
					num2 = num;
				}
				for (int k = 0; k < channels; k++)
				{
					float num8 = data[i + k] * num;
					float num9 = ((num8 < 0f) ? (0f - num8) : num8);
					if (num9 > 0.794f)
					{
						float num10 = 0.14999998f;
						float num11 = (num9 - 0.794f) / num10;
						float num12 = 0.794f + num10 * (1f - Mathf.Exp(0f - num11));
						num8 = ((num8 < 0f) ? (0f - num12) : num12);
					}
					data[i + k] = num8;
				}
			}
			gain = num;
			reductionDb = ((num2 < 0.9999f) ? (20f * Mathf.Log10(num2)) : 0f);
		}
	}
}
