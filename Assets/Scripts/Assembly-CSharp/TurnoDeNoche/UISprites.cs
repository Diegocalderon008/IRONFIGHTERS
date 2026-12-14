using System;
using UnityEngine;

namespace TurnoDeNoche
{
	public static class UISprites
	{
		private static Sprite solid;

		private static Sprite chamfer;

		private static Sprite chamferLine;

		private static Sprite stripes;

		private static Sprite nut;

		private static Sprite nutEmpty;

		private static Sprite bolt;

		private static Sprite gradient;

		private static Sprite glow;

		private static Sprite arrow;

		private static Sprite fadeRight;

		private static Sprite fadeUp;

		private static Sprite ring;

		public static Sprite FadeRight
		{
			get
			{
				if (!(fadeRight != null))
				{
					return fadeRight = Make("DegradadoLateral", 256, 4, (int x, int y) =>
					{
						float num = 1f - (float)x / 255f;
						return num * num * (3f - 2f * num);
					}, 0);
				}
				return fadeRight;
			}
		}

		public static Sprite FadeUp
		{
			get
			{
				if (!(fadeUp != null))
				{
					return fadeUp = Make("DegradadoVertical", 4, 128, (int x, int y) =>
					{
						float num = 1f - (float)y / 127f;
						return num * num;
					}, 0);
				}
				return fadeUp;
			}
		}

		public static Sprite Ring
		{
			get
			{
				if (!(ring != null))
				{
					return ring = Make("Anillo", 64, 64, (int x, int y) =>
					{
						float magnitude = new Vector2((float)x - 31.5f, (float)y - 31.5f).magnitude;
						return Mathf.Clamp01(1.5f - Mathf.Abs(magnitude - 27f));
					}, 0);
				}
				return ring;
			}
		}

		public static Sprite Solid
		{
			get
			{
				if (!(solid != null))
				{
					return solid = Make("Solido", 4, 4, (int x, int y) => 1f, 0);
				}
				return solid;
			}
		}

		public static Sprite Chamfer
		{
			get
			{
				if (!(chamfer != null))
				{
					return chamfer = Make("Bisel", 64, 64, (int x, int y) => ChamferAlpha(x, y, 64, 14f, lineOnly: false), 20);
				}
				return chamfer;
			}
		}

		public static Sprite ChamferLine
		{
			get
			{
				if (!(chamferLine != null))
				{
					return chamferLine = Make("BiselLinea", 64, 64, (int x, int y) => ChamferAlpha(x, y, 64, 14f, lineOnly: true), 20);
				}
				return chamferLine;
			}
		}

		public static Sprite Stripes
		{
			get
			{
				if (!(stripes != null))
				{
					return stripes = MakeStripes();
				}
				return stripes;
			}
		}

		public static Sprite Nut
		{
			get
			{
				if (!(nut != null))
				{
					return nut = Make("Tuerca", 64, 64, (int x, int y) => NutAlpha(x, y, empty: false), 0);
				}
				return nut;
			}
		}

		public static Sprite NutEmpty
		{
			get
			{
				if (!(nutEmpty != null))
				{
					return nutEmpty = Make("TuercaVacia", 64, 64, (int x, int y) => NutAlpha(x, y, empty: true), 0);
				}
				return nutEmpty;
			}
		}

		public static Sprite Bolt
		{
			get
			{
				if (!(bolt != null))
				{
					return bolt = Make("Rayo", 64, 64, BoltAlpha, 0);
				}
				return bolt;
			}
		}

		public static Sprite Gradient
		{
			get
			{
				if (!(gradient != null))
				{
					return gradient = Make("Degradado", 4, 64, (int x, int y) => 0.35f + 0.65f * ((float)y / 63f), 0);
				}
				return gradient;
			}
		}

		public static Sprite Glow
		{
			get
			{
				if (!(glow != null))
				{
					return glow = Make("Brillo", 64, 64, (int x, int y) =>
					{
						float num = new Vector2((float)x - 31.5f, (float)y - 31.5f).magnitude / 32f;
						return Mathf.Clamp01(1f - num) * Mathf.Clamp01(1f - num);
					}, 0);
				}
				return glow;
			}
		}

		public static Sprite Arrow
		{
			get
			{
				if (!(arrow != null))
				{
					return arrow = Make("Flecha", 64, 64, (int x, int y) =>
					{
						float num = (float)x / 63f;
						float num2 = Mathf.Abs((float)y - 31.5f) / 31.5f;
						return (!(num < 0.9f) || !(num2 < (0.9f - num) * 1.1f)) ? 0f : 1f;
					}, 0);
				}
				return arrow;
			}
		}

		private static Sprite Make(string name, int w, int h, Func<int, int, float> alpha, int border)
		{
			Texture2D texture2D = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
			{
				name = name,
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear
			};
			Color32[] array = new Color32[w * h];
			for (int i = 0; i < h; i++)
			{
				for (int j = 0; j < w; j++)
				{
					byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(j, i)) * 255f);
					array[i * w + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return Sprite.Create(border: new Vector4(border, border, border, border), texture: texture2D, rect: new Rect(0f, 0f, w, h), pivot: new Vector2(0.5f, 0.5f), pixelsPerUnit: 100f, extrude: 0u, meshType: SpriteMeshType.FullRect);
		}

		private static float ChamferAlpha(int x, int y, int size, float cut, bool lineOnly)
		{
			float num = (float)x + 0.5f;
			float num2 = (float)y + 0.5f;
			float a = num + ((float)size - num2) - cut;
			float b = (float)size - num + num2 - cut;
			float num3 = Mathf.Min(Mathf.Min(num, (float)size - num), Mathf.Min(num2, (float)size - num2));
			float num4 = Mathf.Clamp01(Mathf.Min(a, b) * 0.7f + 0.5f) * Mathf.Clamp01(num3);
			if (!lineOnly)
			{
				return num4;
			}
			float num5 = Mathf.Min(Mathf.Min(a, b) * 0.7f, num3) - 2.5f;
			return num4 * (1f - Mathf.Clamp01(num5 + 0.5f));
		}

		private static float NutAlpha(int x, int y, bool empty)
		{
			Vector2 lhs = new Vector2((float)x - 31.5f, (float)y - 31.5f);
			float num = 0f;
			for (int i = 0; i < 6; i++)
			{
				float f = (float)i * MathF.PI / 3f;
				num = Mathf.Max(num, Vector2.Dot(lhs, new Vector2(Mathf.Cos(f), Mathf.Sin(f))));
			}
			float num2 = Mathf.Clamp01(28f - num);
			float num3 = Mathf.Clamp01(lhs.magnitude - 9f);
			if (!empty)
			{
				return num2 * num3;
			}
			return num2 * Mathf.Clamp01(num - 22f);
		}

		private static float BoltAlpha(int x, int y)
		{
			Vector2 vector = new Vector2((float)x / 63f, (float)y / 63f);
			Vector2[] array = new Vector2[6]
			{
				new Vector2(0.58f, 0.98f),
				new Vector2(0.2f, 0.45f),
				new Vector2(0.47f, 0.45f),
				new Vector2(0.36f, 0.02f),
				new Vector2(0.8f, 0.58f),
				new Vector2(0.53f, 0.58f)
			};
			bool flag = false;
			int num = 0;
			int num2 = array.Length - 1;
			while (num < array.Length)
			{
				if (array[num].y > vector.y != array[num2].y > vector.y && vector.x < (array[num2].x - array[num].x) * (vector.y - array[num].y) / (array[num2].y - array[num].y) + array[num].x)
				{
					flag = !flag;
				}
				num2 = num++;
			}
			if (!flag)
			{
				return 0f;
			}
			return 1f;
		}

		private static Sprite MakeStripes()
		{
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
			{
				name = "Franjas",
				wrapMode = TextureWrapMode.Repeat,
				filterMode = FilterMode.Bilinear
			};
			Color32[] array = new Color32[4096];
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					byte b = (byte)((Mathf.Clamp01((Mathf.Abs(Mathf.Repeat((float)(j + i) / 32f, 1f) - 0.5f) - 0.25f) * 40f + 0.5f) > 0.5f) ? 255u : 30u);
					array[i * 64 + j] = new Color32(b, b, b, byte.MaxValue);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
		}
	}
}
