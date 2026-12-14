using System;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public static class MenuArt
	{
		public static readonly Color Acero = new Color(0.62f, 0.69f, 0.78f, 1f);

		public static readonly Color Fondo = new Color(0.045f, 0.055f, 0.068f, 0.92f);

		private static Sprite plate;

		private static Sprite button;

		private static Sprite rivet;

		private static Sprite brushed;

		private static Sprite chip;

		private static Sprite versus;

		private static Sprite target;

		private static Sprite gear;

		private static Sprite power;

		public static Sprite Plate
		{
			get
			{
				if (!(plate != null))
				{
					return plate = Make("MenuPlaca", 96, 96, 30, TextureWrapMode.Clamp, PlatePixel);
				}
				return plate;
			}
		}

		public static Sprite Button
		{
			get
			{
				if (!(button != null))
				{
					return button = Make("MenuBoton", 64, 64, 20, TextureWrapMode.Clamp, ButtonPixel);
				}
				return button;
			}
		}

		public static Sprite Rivet
		{
			get
			{
				if (!(rivet != null))
				{
					return rivet = Make("MenuRemache", 32, 32, 0, TextureWrapMode.Clamp, RivetPixel);
				}
				return rivet;
			}
		}

		public static Sprite Brushed
		{
			get
			{
				if (!(brushed != null))
				{
					return brushed = Make("MenuCepillado", 256, 64, 0, TextureWrapMode.Repeat, BrushedPixel);
				}
				return brushed;
			}
		}

		public static Sprite IconChip
		{
			get
			{
				if (!(chip != null))
				{
					return chip = Icon("IconoIA", ChipShape);
				}
				return chip;
			}
		}

		public static Sprite IconVersus
		{
			get
			{
				if (!(versus != null))
				{
					return versus = Icon("IconoVersus", VersusShape);
				}
				return versus;
			}
		}

		public static Sprite IconTarget
		{
			get
			{
				if (!(target != null))
				{
					return target = Icon("IconoDiana", TargetShape);
				}
				return target;
			}
		}

		public static Sprite IconGear
		{
			get
			{
				if (!(gear != null))
				{
					return gear = Icon("IconoEngranaje", GearShape);
				}
				return gear;
			}
		}

		public static Sprite IconPower
		{
			get
			{
				if (!(power != null))
				{
					return power = Icon("IconoApagar", PowerShape);
				}
				return power;
			}
		}

		public static Image Fill(Transform parent, string name, Sprite sprite, Color color, float margin = 0f, Image.Type type = Image.Type.Sliced)
		{
			Image image = UIKit.Img(parent, name, color, sprite, type);
			RectTransform rectTransform = image.rectTransform;
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.offsetMin = new Vector2(margin, margin);
			rectTransform.offsetMax = new Vector2(0f - margin, 0f - margin);
			return image;
		}

		public static Image At(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Image.Type type = Image.Type.Simple)
		{
			Image image = UIKit.Img(parent, name, color, sprite, type);
			UIKit.Place(image.rectTransform, anchor, pivot, pos, size);
			return image;
		}

		public static void Rivets(Transform parent, float inset, float size)
		{
			for (int i = 0; i < 4; i++)
			{
				Vector2 anchor = new Vector2(i % 2, i / 2);
				Vector2 pos = new Vector2((anchor.x < 0.5f) ? inset : (0f - inset), (anchor.y < 0.5f) ? inset : (0f - inset));
				At(parent, "Remache" + i, Rivet, Color.white, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
			}
		}

		public static RectTransform Frame(RectTransform panel, Color accent, bool hazard = true, float header = 0f)
		{
			RectTransform rectTransform = UIKit.Stretch(panel, "Marco_Industrial");
			rectTransform.SetSiblingIndex(0);
			Fill(rectTransform, "Cepillado", Brushed, new Color(1f, 1f, 1f, 0.35f), 4f, Image.Type.Tiled);
			if (header > 0f)
			{
				RectTransform rectTransform2 = UIKit.Img(rectTransform, "PlacaTitulo", new Color(0.92f, 0.95f, 1f, 0.96f), Plate, Image.Type.Sliced).rectTransform;
				rectTransform2.anchorMin = new Vector2(0f, 1f);
				rectTransform2.anchorMax = new Vector2(1f, 1f);
				rectTransform2.pivot = new Vector2(0.5f, 1f);
				rectTransform2.offsetMin = new Vector2(6f, -6f - header);
				rectTransform2.offsetMax = new Vector2(-6f, -6f);
				Fill(rectTransform2, "Veta", Brushed, new Color(1f, 1f, 1f, 0.7f), 12f, Image.Type.Tiled);
			}
			Fill(rectTransform, "Filo", UISprites.ChamferLine, new Color(Acero.r, Acero.g, Acero.b, 0.34f));
			Rivets(rectTransform, 15f, 13f);
			if (hazard)
			{
				At(rectTransform, "Peligro", UISprites.Stripes, new Color(accent.r, accent.g, accent.b, 0.75f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -8f), new Vector2(128f, 9f), Image.Type.Tiled);
			}
			RectTransform rectTransform3 = At(rectTransform, "Liston", UISprites.Solid, new Color(accent.r, accent.g, accent.b, 0.55f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 0f), new Vector2(0f, 3f)).rectTransform;
			rectTransform3.anchorMax = new Vector2(1f, 0f);
			rectTransform3.sizeDelta = new Vector2(-60f, 3f);
			return rectTransform;
		}

		private static Sprite Make(string name, int w, int h, int border, TextureWrapMode wrap, Func<int, int, Color> pixel)
		{
			Texture2D texture2D = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
			{
				name = name,
				wrapMode = wrap,
				filterMode = FilterMode.Bilinear
			};
			Color32[] array = new Color32[w * h];
			for (int i = 0; i < h; i++)
			{
				for (int j = 0; j < w; j++)
				{
					array[i * w + j] = pixel(j, i);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return Sprite.Create(texture2D, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
		}

		private static Sprite Icon(string name, Func<Vector2, float> sdf)
		{
			return Make(name, 64, 64, 0, TextureWrapMode.Clamp, (int x, int y) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - sdf(new Vector2((float)x - 31.5f, (float)y - 31.5f)))));
		}

		private static float Chamfered(float fx, float fy, float size, float cut, out bool lightSide)
		{
			float num = size - fx;
			float num2 = size - fy;
			float num3 = (fx + num2 - cut) * 0.7071f;
			float b = (num + fy - cut) * 0.7071f;
			float a = Mathf.Min(Mathf.Min(fx, num), Mathf.Min(fy, num2));
			a = Mathf.Min(a, Mathf.Min(num3, b));
			lightSide = a == num2 || a == fx || a == num3;
			return a;
		}

		private static Color PlatePixel(int x, int y)
		{
			float num = Chamfered((float)x + 0.5f, (float)y + 0.5f, 96f, 24f, out var lightSide);
			float t = (float)y / 95f;
			Color color = Color.Lerp(new Color(0.085f, 0.095f, 0.115f), new Color(0.215f, 0.235f, 0.27f), t);
			if (num < 2.2f)
			{
				color = (lightSide ? new Color(0.66f, 0.71f, 0.78f) : new Color(0.03f, 0.035f, 0.045f));
			}
			else if (num < 6f)
			{
				color = (lightSide ? new Color(0.33f, 0.36f, 0.41f) : new Color(0.1f, 0.11f, 0.13f));
			}
			else if (num >= 9f && num < 11f)
			{
				color = new Color(0.035f, 0.04f, 0.05f);
			}
			else if (num >= 11f && num < 12.2f)
			{
				color = Color.Lerp(color, Color.white, 0.12f);
			}
			color.a = Mathf.Clamp01(num + 0.5f);
			return color;
		}

		private static Color ButtonPixel(int x, int y)
		{
			float num = Chamfered((float)x + 0.5f, (float)y + 0.5f, 64f, 14f, out var _);
			float num2 = Mathf.Lerp(0.62f, 0.94f, (float)y / 63f);
			if (y >= 61)
			{
				num2 = 1f;
			}
			else if (y >= 59)
			{
				num2 = 0.99f;
			}
			else if (y < 4)
			{
				num2 = 0.36f;
			}
			else if (num < 2f)
			{
				num2 *= 0.8f;
			}
			return new Color(num2, num2, num2, Mathf.Clamp01(num + 0.5f));
		}

		private static Color RivetPixel(int x, int y)
		{
			Vector2 vector = new Vector2((float)x - 15.5f, (float)y - 15.5f);
			float magnitude = vector.magnitude;
			float num = ((magnitude > 0.01f) ? Vector2.Dot(vector / magnitude, new Vector2(-0.6f, 0.8f)) : 0f);
			float num2 = 0.42f + num * Mathf.Clamp01(magnitude / 11f) * 0.4f;
			if (magnitude > 11.5f)
			{
				num2 = 0.05f;
			}
			return new Color(num2, num2 * 1.03f, num2 * 1.1f, Mathf.Clamp01(15f - magnitude));
		}

		private static Color BrushedPixel(int x, int y)
		{
			float num = Mathf.Repeat(Mathf.Sin((float)y * 91.17f) * 4375.85f, 1f);
			float num2 = MathF.PI * 2f * (float)x / 256f;
			float num3 = 0.5f + 0.5f * Mathf.Sin(num2 * 2f + num * 20f) * Mathf.Sin(num2 * 5f + (float)y * 1.7f);
			float num4 = (num - 0.5f) * (0.5f + num3);
			float num5 = ((num4 >= 0f) ? 1f : 0f);
			return new Color(num5, num5, num5, Mathf.Clamp01(Mathf.Abs(num4) * 0.12f));
		}

		private static float Box(Vector2 p, float hx, float hy)
		{
			float a = Mathf.Abs(p.x) - hx;
			float num = Mathf.Abs(p.y) - hy;
			return new Vector2(Mathf.Max(a, 0f), Mathf.Max(num, 0f)).magnitude + Mathf.Min(Mathf.Max(a, num), 0f);
		}

		private static float ChipShape(Vector2 p)
		{
			float a = Mathf.Abs(Box(p, 16f, 16f)) - 3f;
			float b = Box(p, 7f, 7f);
			float num = Mathf.Abs(p.x);
			float num2 = Mathf.Abs(p.y);
			float num3 = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(num - 10f));
			float num4 = Mathf.Min(Mathf.Abs(p.y), Mathf.Abs(num2 - 10f));
			float a2 = Mathf.Max(num3 - 2.2f, Mathf.Abs(num2 - 24f) - 5f);
			return Mathf.Min(b: Mathf.Min(a2, Mathf.Max(num4 - 2.2f, Mathf.Abs(num - 24f) - 5f)), a: Mathf.Min(a, b));
		}

		private static float VersusShape(Vector2 p)
		{
			float num = Mathf.Abs(p.x);
			float num2 = Mathf.Abs(p.y);
			float a = Mathf.Max(num - 28f, Mathf.Max(8f - num + num2 * 0.95f - 0f, num2 - 20f));
			float b = Box(p, 2f, 27f);
			return Mathf.Min(a, b);
		}

		private static float TargetShape(Vector2 p)
		{
			float magnitude = p.magnitude;
			float a = Mathf.Abs(magnitude - 20f) - 3.2f;
			float b = magnitude - 6f;
			float num = Mathf.Abs(p.x);
			float num2 = Mathf.Abs(p.y);
			float b2 = Mathf.Min(Mathf.Max(num - 2.5f, Mathf.Abs(num2 - 23f) - 7f), Mathf.Max(num2 - 2.5f, Mathf.Abs(num - 23f) - 7f));
			return Mathf.Min(Mathf.Min(a, b), b2);
		}

		private static float GearShape(Vector2 p)
		{
			float magnitude = p.magnitude;
			float num = Mathf.Clamp(Mathf.Cos(Mathf.Atan2(p.y, p.x) * 8f) * 3f, -1f, 1f);
			return Mathf.Max(magnitude - (22.5f + num * 4.5f), 9f - magnitude);
		}

		private static float PowerShape(Vector2 p)
		{
			float a = Mathf.Abs(p.magnitude - 20f) - 3.6f;
			if (p.y > 0f)
			{
				a = Mathf.Max(a, 10f - Mathf.Abs(p.x));
			}
			float b = Box(p - new Vector2(0f, 14f), 3.6f, 14f);
			return Mathf.Min(a, b);
		}
	}
}
