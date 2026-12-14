using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class MenuForgedText : BaseMeshEffect
	{
		public struct Band
		{
			public float from;

			public float to;

			public Color bottom;

			public Color top;
		}

		public float width;

		public Band[] bands;

		private static readonly List<UIVertex> input = new List<UIVertex>();

		private static readonly List<UIVertex> output = new List<UIVertex>();

		public override void ModifyMesh(VertexHelper vh)
		{
			if (!IsActive() || base.graphic == null)
			{
				return;
			}
			input.Clear();
			vh.GetUIVertexStream(input);
			int num = input.Count / 6;
			if (num == 0)
			{
				return;
			}
			float num2 = float.MaxValue;
			float num3 = float.MinValue;
			float num4 = float.MaxValue;
			float num5 = float.MinValue;
			for (int i = 0; i < input.Count; i++)
			{
				Vector3 position = input[i].position;
				num2 = Mathf.Min(num2, position.x);
				num3 = Mathf.Max(num3, position.x);
				num4 = Mathf.Min(num4, position.y);
				num5 = Mathf.Max(num5, position.y);
			}
			Rect rect = base.graphic.rectTransform.rect;
			float num6 = ((width > 0f && num > 1) ? ((width - (num3 - num2)) / (float)(num - 1)) : 0f);
			float num7 = rect.center.y - (num4 + num5) * 0.5f;
			float num8 = Mathf.Max(1f, num5 - num4);
			float num9 = num4 + num7;
			output.Clear();
			for (int j = 0; j < num; j++)
			{
				float num10 = rect.xMin - num2 + (float)j * num6;
				int num11 = j * 6;
				for (int k = 0; k < 6; k++)
				{
					UIVertex value = input[num11 + k];
					Vector3 position2 = value.position;
					position2.x += num10;
					position2.y += num7;
					value.position = position2;
					input[num11 + k] = value;
				}
				if (bands == null)
				{
					for (int l = 0; l < 6; l++)
					{
						output.Add(input[num11 + l]);
					}
					continue;
				}
				UIVertex high = input[num11];
				UIVertex high2 = input[num11 + 1];
				UIVertex low = input[num11 + 2];
				UIVertex low2 = input[num11 + 4];
				float y = high.position.y;
				float y2 = low2.position.y;
				float num12 = y - y2;
				if (num12 <= 0.001f)
				{
					continue;
				}
				for (int m = 0; m < bands.Length; m++)
				{
					Band band = bands[m];
					float num13 = num9 + band.from * num8;
					float num14 = num9 + band.to * num8;
					float num15 = Mathf.Max(y2, num13);
					float num16 = Mathf.Min(y, num14);
					if (!(num16 - num15 <= 0.001f))
					{
						float num17 = Mathf.Max(0.001f, num14 - num13);
						Color color = Color.Lerp(band.bottom, band.top, (num15 - num13) / num17);
						Color color2 = Color.Lerp(band.bottom, band.top, (num16 - num13) / num17);
						float t = (num15 - y2) / num12;
						float t2 = (num16 - y2) / num12;
						UIVertex item = Mix(low2, high, t2, color2);
						UIVertex item2 = Mix(low, high2, t2, color2);
						UIVertex item3 = Mix(low, high2, t, color);
						UIVertex item4 = Mix(low2, high, t, color);
						output.Add(item);
						output.Add(item2);
						output.Add(item3);
						output.Add(item3);
						output.Add(item4);
						output.Add(item);
					}
				}
			}
			vh.Clear();
			vh.AddUIVertexTriangleStream(output);
		}

		private static UIVertex Mix(UIVertex low, UIVertex high, float t, Color color)
		{
			UIVertex result = low;
			result.position = Vector3.LerpUnclamped(low.position, high.position, t);
			result.uv0 = Vector4.LerpUnclamped(low.uv0, high.uv0, t);
			color.a *= (float)(int)low.color.a / 255f;
			result.color = color;
			return result;
		}
	}
}
