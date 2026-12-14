using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	internal sealed class HudBar : MaskableGraphic
	{
		private const int Rows = 6;

		private const int Cols = 4;

		private const float Feather = 0.7f;

		private static readonly float[] rowY = new float[6];

		private static readonly float[] colX = new float[4];

		private static readonly float[] BevelShade = new float[6] { 1.3f, 1.3f, 1.02f, 0.9f, 0.6f, 0.6f };

		private float fill = 1f;

		private float skew;

		private float gap;

		private float partialDim = 1f;

		private float alongFrom = 0.8f;

		private int segments = 1;

		private bool mirrored;

		private bool bevel;

		public float Amount
		{
			get
			{
				return fill;
			}
			set
			{
				float num = Mathf.Clamp01(value);
				if (num != fill && (!(Mathf.Abs(num - fill) < 0.0004f) || !(num > 0f) || !(num < 1f)))
				{
					fill = num;
					SetVerticesDirty();
				}
			}
		}

		public float Skew
		{
			set
			{
				if (!Mathf.Approximately(value, skew))
				{
					skew = value;
					SetVerticesDirty();
				}
			}
		}

		public float AlongFrom
		{
			set
			{
				if (!Mathf.Approximately(value, alongFrom))
				{
					alongFrom = value;
					SetVerticesDirty();
				}
			}
		}

		public static HudBar Create(Transform parent, string name, Color color, float skew, bool mirrored, bool bevel = true, int segments = 1, float gap = 0f, float partialDim = 1f)
		{
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
			obj.transform.SetParent(parent, worldPositionStays: false);
			HudBar hudBar = obj.AddComponent<HudBar>();
			hudBar.raycastTarget = false;
			hudBar.skew = skew;
			hudBar.mirrored = mirrored;
			hudBar.bevel = bevel;
			hudBar.segments = Mathf.Max(1, segments);
			hudBar.gap = gap;
			hudBar.partialDim = partialDim;
			hudBar.color = color;
			return hudBar;
		}

		public float HeadX(float amount)
		{
			float num = (base.rectTransform.rect.width - skew - gap * (float)(segments - 1)) / (float)segments;
			float num2 = Mathf.Clamp01(amount) * (float)segments;
			int num3 = Mathf.Min(segments - 1, (int)num2);
			return (float)num3 * (num + gap) + (num2 - (float)num3) * num;
		}

		protected override void OnPopulateMesh(VertexHelper vh)
		{
			vh.Clear();
			Rect rect = base.rectTransform.rect;
			float height = rect.height;
			float num = rect.width - skew;
			if (num <= 0f || height <= 0f || fill <= 0f)
			{
				return;
			}
			float num2 = (num - gap * (float)(segments - 1)) / (float)segments;
			for (int i = 0; i < segments; i++)
			{
				float num3 = Mathf.Clamp01(fill * (float)segments - (float)i);
				if (!(num3 <= 0f))
				{
					float num4 = (float)i * (num2 + gap);
					float num5 = num4 + num2 * num3;
					if (!(num5 - num4 < 0.05f))
					{
						Piece(vh, rect, num4, num5, num, (num3 >= 0.999f) ? 1f : partialDim);
						continue;
					}
					break;
				}
				break;
			}
		}

		private void Piece(VertexHelper vh, Rect r, float a, float b, float w, float dim)
		{
			float height = r.height;
			float num = Mathf.Min(0.7f, (b - a) * 0.5f);
			float num2 = Mathf.Min(0.7f, height * 0.2f);
			rowY[0] = 0f - num2;
			rowY[1] = num2;
			rowY[2] = height * 0.32f;
			rowY[3] = height * 0.56f;
			rowY[4] = height - num2;
			rowY[5] = height + num2;
			colX[0] = a - num;
			colX[1] = a + num;
			colX[2] = b - num;
			colX[3] = b + num;
			Color color = this.color;
			int currentVertCount = vh.currentVertCount;
			for (int i = 0; i < 6; i++)
			{
				float num3 = rowY[i] / height;
				float num4 = (bevel ? BevelShade[i] : 1f) * dim;
				for (int j = 0; j < 4; j++)
				{
					float num5 = colX[j] + skew * num3;
					float num6 = (bevel ? Mathf.Lerp(alongFrom, 1.06f, colX[j] / w) : 1f);
					float num7 = num4 * num6;
					Color color2;
					if (num7 <= 1f)
					{
						color2 = new Color(color.r * num7, color.g * num7, color.b * num7, color.a);
					}
					else
					{
						float t = Mathf.Min(1f, num7 - 1f);
						color2 = new Color(Mathf.Lerp(color.r, 1f, t), Mathf.Lerp(color.g, 1f, t), Mathf.Lerp(color.b, 1f, t), color.a);
					}
					if (i == 0 || i == 5 || j == 0 || j == 3)
					{
						color2.a = 0f;
					}
					float x = (mirrored ? (r.xMax - num5) : (r.xMin + num5));
					vh.AddVert(new Vector3(x, r.yMax - rowY[i], 0f), color2, Vector2.zero);
				}
			}
			for (int k = 0; k < 5; k++)
			{
				for (int l = 0; l < 3; l++)
				{
					int num8 = currentVertCount + k * 4 + l;
					vh.AddTriangle(num8, num8 + 1, num8 + 4 + 1);
					vh.AddTriangle(num8, num8 + 4 + 1, num8 + 4);
				}
			}
		}
	}
}
