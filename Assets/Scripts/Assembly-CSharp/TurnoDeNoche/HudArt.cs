using System;
using UnityEngine;

namespace TurnoDeNoche
{
	internal static class HudArt
	{
		private delegate Color Shade(float x, float y, float depth, Vector2 normal);

		private sealed class Raster
		{
			private struct Edges
			{
				public Vector2[] p;

				public Vector2[] n;

				public float minX;

				public float minY;

				public float maxX;

				public float maxY;

				public float Distance(float x, float y, out Vector2 normal)
				{
					float num = float.MinValue;
					normal = Vector2.zero;
					for (int i = 0; i < p.Length; i++)
					{
						float num2 = (x - p[i].x) * n[i].x + (y - p[i].y) * n[i].y;
						if (num2 > num)
						{
							num = num2;
							normal = n[i];
						}
					}
					return num;
				}
			}

			private readonly int w;

			private readonly int h;

			private readonly float scale;

			private readonly float offX;

			private readonly float offY;

			private readonly Color[] px;

			public Raster(float width, float height, float scale, float offX, float offY)
			{
				this.scale = scale;
				this.offX = offX;
				this.offY = offY;
				w = Mathf.CeilToInt(width * scale);
				h = Mathf.CeilToInt(height * scale);
				px = new Color[w * h];
			}

			private static Edges Prepare(Vector2[] poly)
			{
				Edges result = new Edges
				{
					p = poly,
					n = new Vector2[poly.Length],
					minX = float.MaxValue,
					minY = float.MaxValue,
					maxX = float.MinValue,
					maxY = float.MinValue
				};
				Vector2 zero = Vector2.zero;
				for (int i = 0; i < poly.Length; i++)
				{
					Vector2 vector = poly[i];
					zero += vector;
					result.minX = Mathf.Min(result.minX, vector.x);
					result.maxX = Mathf.Max(result.maxX, vector.x);
					result.minY = Mathf.Min(result.minY, vector.y);
					result.maxY = Mathf.Max(result.maxY, vector.y);
				}
				zero /= (float)poly.Length;
				for (int j = 0; j < poly.Length; j++)
				{
					Vector2 vector2 = poly[(j + 1) % poly.Length] - poly[j];
					Vector2 vector3 = new Vector2(vector2.y, 0f - vector2.x).normalized;
					if (Vector2.Dot(vector3, zero - poly[j]) > 0f)
					{
						vector3 = -vector3;
					}
					result.n[j] = vector3;
				}
				return result;
			}

			private void Bounds(in Edges e, float grow, out int x0, out int x1, out int y0, out int y1)
			{
				x0 = Mathf.Max(0, Mathf.FloorToInt((e.minX - grow + offX) * scale));
				x1 = Mathf.Min(w - 1, Mathf.CeilToInt((e.maxX + grow + offX) * scale));
				y0 = Mathf.Max(0, Mathf.FloorToInt((e.minY - grow + offY) * scale));
				y1 = Mathf.Min(h - 1, Mathf.CeilToInt((e.maxY + grow + offY) * scale));
			}

			private void Over(int i, int j, Color c)
			{
				if (!(c.a <= 0f))
				{
					int num = j * w + i;
					Color color = px[num];
					float num2 = c.a + color.a * (1f - c.a);
					float num3 = color.a * (1f - c.a);
					px[num] = new Color((c.r * c.a + color.r * num3) / num2, (c.g * c.a + color.g * num3) / num2, (c.b * c.a + color.b * num3) / num2, num2);
				}
			}

			public void Fill(Vector2[] poly, Shade shade)
			{
				Edges e = Prepare(poly);
				Bounds(in e, 1f, out var x, out var x2, out var y, out var y2);
				for (int i = y; i <= y2; i++)
				{
					float y3 = ((float)i + 0.5f) / scale - offY;
					for (int j = x; j <= x2; j++)
					{
						float x3 = ((float)j + 0.5f) / scale - offX;
						float num = e.Distance(x3, y3, out var normal);
						float num2 = Mathf.Clamp01(0.5f - num * scale);
						if (!(num2 <= 0f))
						{
							Color c = shade(x3, y3, Mathf.Max(0f, 0f - num), normal);
							c.a *= num2;
							Over(j, i, c);
						}
					}
				}
			}

			public void Flat(Vector2[] poly, Color color)
			{
				Fill(poly, (float x, float y, float depth, Vector2 n) => color);
			}

			public void Shadow(Vector2[] poly, float dx, float dy, float soft, float alpha)
			{
				Edges e = Prepare(poly);
				Bounds(in e, soft + Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)), out var x, out var x2, out var y, out var y2);
				for (int i = y; i <= y2; i++)
				{
					float y3 = ((float)i + 0.5f) / scale - offY - dy;
					for (int j = x; j <= x2; j++)
					{
						float x3 = ((float)j + 0.5f) / scale - offX - dx;
						float num = 1f - Mathf.Clamp01(e.Distance(x3, y3, out var _) / soft);
						if (num > 0f)
						{
							Over(j, i, new Color(0f, 0f, 0f, alpha * num * num));
						}
					}
				}
			}

			public void Metal(Vector2[] poly, Color top, Color bottom, float bevel)
			{
				Edges edges = Prepare(poly);
				float minY = edges.minY;
				float span = Mathf.Max(1f, edges.maxY - edges.minY);
				Vector2 light = new Vector2(-0.35f, -0.94f);
				Fill(poly, (float x, float y, float depth, Vector2 n) =>
				{
					Color color = Color.Lerp(top, bottom, (y - minY) / span);
					float num = (Hash((int)(y * 1.3f), 7) - 0.5f) * 0.05f + (Hash((int)(x * 0.22f), (int)(y * 1.3f)) - 0.5f) * 0.045f;
					color.r += num;
					color.g += num;
					color.b += num;
					float a = color.a;
					if (depth < bevel)
					{
						float num2 = Vector2.Dot(n, light);
						color = ((num2 > 0f) ? Color.Lerp(color, Color.white, num2 * 0.5f) : Color.Lerp(color, Color.black, (0f - num2) * 0.62f));
					}
					if (depth < 1.2f)
					{
						color = Color.Lerp(Color.black, color, 0.3f + 0.55f * depth);
					}
					color.a = a;
					return color;
				});
			}

			public void Trough(Vector2[] poly, Color a, Color b, float period)
			{
				float minY = Prepare(poly).minY;
				Fill(poly, (float x, float y, float depth, Vector2 n) =>
				{
					Color color = ((Mathf.Repeat(x + y * 0.8f, period) < period * 0.42f) ? b : a);
					float t = Mathf.Clamp01((y - minY) / 7f);
					float num = Mathf.Lerp(0.35f, 1f, t);
					return new Color(color.r * num, color.g * num, color.b * num, color.a);
				});
			}

			public void Hazard(Vector2[] poly, Color a, Color b, float period, float maxY = float.MaxValue)
			{
				Fill(poly, (float x, float y, float depth, Vector2 n) =>
				{
					if (y > maxY)
					{
						return new Color(0f, 0f, 0f, 0f);
					}
					float num = Mathf.Repeat((x - y) / period, 1f);
					float t = Mathf.Clamp01((0.25f - Mathf.Abs(num - 0.5f)) * period * scale + 0.5f);
					Color result = Color.Lerp(b, a, t);
					result *= Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(depth / 2.5f));
					result.a = 1f;
					return result;
				});
			}

			public void Rivet(float x, float y, float radius)
			{
				Flat(Polygon(new Vector2(x, y + 0.8f), radius + 1.2f, 12), new Color(0f, 0f, 0f, 0.6f));
				Metal(Polygon(new Vector2(x, y), radius, 12), new Color(0.72f, 0.75f, 0.8f), new Color(0.3f, 0.32f, 0.36f), radius * 0.7f);
			}

			public void Ring(Vector2[] poly, float width, float halo)
			{
				Edges e = Prepare(poly);
				Bounds(in e, halo, out var x, out var x2, out var y, out var y2);
				for (int i = y; i <= y2; i++)
				{
					float y3 = ((float)i + 0.5f) / scale - offY;
					for (int j = x; j <= x2; j++)
					{
						float x3 = ((float)j + 0.5f) / scale - offX;
						float num = e.Distance(x3, y3, out var _);
						float num3;
						if (num > 0f)
						{
							float num2 = 1f - Mathf.Clamp01(num / halo);
							num3 = num2 * num2 * 0.8f;
						}
						else if (num > 0f - width)
						{
							num3 = 1f;
						}
						else
						{
							float num4 = 1f - Mathf.Clamp01((0f - num - width) / halo);
							num3 = num4 * num4 * 0.45f;
						}
						if (num3 > 0f)
						{
							Over(j, i, new Color(1f, 1f, 1f, num3));
						}
					}
				}
			}

			private static float Hash(int x, int y)
			{
				int num = x * 374761393 + y * 668265263;
				int num2 = (num ^ (num >> 13)) * 1274126177;
				return (float)((num2 ^ (num2 >> 16)) & 0x3FF) / 1023f;
			}

			public Sprite Build(string name, bool whiteMask)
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
						Color color = px[i * w + j];
						if (whiteMask)
						{
							color.r = 1f;
							color.g = 1f;
							color.b = 1f;
						}
						array[(h - 1 - i) * w + j] = color;
					}
				}
				texture2D.SetPixels32(array);
				texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
				return Sprite.Create(texture2D, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
			}
		}

		public const float PlatePad = 10f;

		public const float PlateWidth = 838f;

		public const float PlateHeight = 146f;

		public const float NameY = 0f;

		public const float NameH = 44f;

		public const float NameW = 452f;

		public const float HpFrameY = 42f;

		public const float HpFrameH = 50f;

		public const float HpFrameW = 812f;

		public const float HpX = 10f;

		public const float HpY = 49f;

		public const float HpW = 798f;

		public const float HpH = 36f;

		public const float SupFrameX = 26f;

		public const float SupFrameY = 94f;

		public const float SupFrameH = 30f;

		public const float SupFrameW = 538f;

		public const float SupX = 33.5f;

		public const float SupY = 99f;

		public const float SupW = 528f;

		public const float SupH = 20f;

		public const float SupGap = 6f;

		public const int SupSegments = 4;

		public const float EnFrameX = 42f;

		public const float EnFrameY = 126f;

		public const float EnFrameH = 18f;

		public const float EnFrameW = 404f;

		public const float EnX = 48f;

		public const float EnY = 130f;

		public const float EnW = 396f;

		public const float EnH = 10f;

		public const float EnGap = 3f;

		public const int EnSegments = 10;

		public const float SupLabelX = 590f;

		public const float EnLabelX = 464f;

		private const float SupTagW = 154f;

		private const float EnTagW = 92f;

		public const float LampSize = 32f;

		public const float RimPad = 10f;

		public const float ClockW = 200f;

		public const float ClockH = 104f;

		public const float ClockPad = 10f;

		public const float StripW = 300f;

		public const float StripH = 34f;

		public const float Slant = 0.5f;

		public static Sprite Plate;

		public static Sprite HealthOverlay;

		public static Sprite SuperOverlay;

		public static Sprite HealthRim;

		public static Sprite SuperRim;

		public static Sprite Clock;

		public static Sprite ClockRim;

		public static Sprite Strip;

		public static Sprite LampOff;

		public static Sprite LampOn;

		public static Sprite Band;

		private static float bakedScale;

		private static readonly Color Amber = new Color(0.93f, 0.62f, 0.14f);

		private static readonly Color Black = new Color(0.015f, 0.017f, 0.022f);

		public static void Ensure()
		{
			float num = Mathf.Min((float)Screen.width / 1920f, (float)Screen.height / 1080f);
			num = Mathf.Clamp(Mathf.Round(num * 4f) / 4f, 1f, 2f);
			if (!(Plate != null) || !Mathf.Approximately(num, bakedScale))
			{
				if (Plate != null)
				{
					Release();
				}
				bakedScale = num;
				Plate = BuildPlate(num);
				HealthOverlay = BuildHealthOverlay(num);
				SuperOverlay = BuildSuperOverlay(num);
				HealthRim = BuildRim("BrilloVida", Para(0f, 0f, 812f, 50f), 837f, 50f, num);
				SuperRim = BuildRim("BrilloSuper", Para(0f, 0f, 538f, 30f), 553f, 30f, num);
				Clock = BuildClock(num);
				ClockRim = BuildRim("BrilloReloj", ClockShape(0f, 0f), 200f, 104f, num);
				Strip = BuildStrip(num);
				LampOff = BuildLamp(on: false, num);
				LampOn = BuildLamp(on: true, num);
				Band = BuildBand();
			}
		}

		private static void Release()
		{
			Sprite[] array = new Sprite[11]
			{
				Plate, HealthOverlay, SuperOverlay, HealthRim, SuperRim, Clock, ClockRim, Strip, LampOff, LampOn,
				Band
			};
			foreach (Sprite sprite in array)
			{
				if (!(sprite == null))
				{
					UnityEngine.Object.Destroy(sprite.texture);
					UnityEngine.Object.Destroy(sprite);
				}
			}
		}

		private static Sprite BuildPlate(float s)
		{
			Raster raster = new Raster(858f, 166f, s, 10f, 10f);
			Vector2[] poly = Para(0f, 0f, 452f, 44f);
			Vector2[] poly2 = Para(0f, 42f, 812f, 50f);
			Vector2[] poly3 = Para(26f, 94f, 538f, 30f);
			Vector2[] poly4 = Para(42f, 126f, 404f, 18f);
			raster.Shadow(poly, 0f, 4f, 9f, 0.5f);
			raster.Shadow(poly2, 0f, 5f, 10f, 0.6f);
			raster.Shadow(poly3, 0f, 4f, 8f, 0.55f);
			raster.Shadow(poly4, 0f, 3f, 7f, 0.5f);
			Vector2[] poly5 = Para(576f, 96f, 154f, 26f);
			Vector2[] poly6 = Para(452f, 126f, 92f, 18f);
			raster.Shadow(poly5, 0f, 3f, 7f, 0.5f);
			raster.Shadow(poly6, 0f, 3f, 7f, 0.5f);
			raster.Metal(poly5, C(0.12f, 0.135f, 0.165f, 0.9f), C(0.055f, 0.062f, 0.08f, 0.9f), 2f);
			raster.Metal(poly6, C(0.12f, 0.135f, 0.165f, 0.9f), C(0.055f, 0.062f, 0.08f, 0.9f), 2f);
			raster.Metal(Para(96f, 88f, 18f, 10f), C(0.2f, 0.215f, 0.24f), C(0.1f, 0.11f, 0.13f), 2f);
			raster.Metal(Para(470f, 88f, 18f, 10f), C(0.2f, 0.215f, 0.24f), C(0.1f, 0.11f, 0.13f), 2f);
			raster.Metal(Para(120f, 120f, 14f, 10f), C(0.2f, 0.215f, 0.24f), C(0.1f, 0.11f, 0.13f), 2f);
			raster.Metal(poly, C(0.19f, 0.21f, 0.245f, 0.95f), C(0.075f, 0.083f, 0.1f, 0.95f), 3f);
			raster.Hazard(Para(412f, 7f, 22f, 29f), Amber, Black, 11f);
			raster.Rivet(398f, 13f, 3.2f);
			raster.Rivet(409f, 34f, 3.2f);
			raster.Metal(poly2, C(0.6f, 0.63f, 0.68f), C(0.2f, 0.215f, 0.25f), 4f);
			raster.Flat(Para(7.5f, 46.5f, 802f, 41f), Black);
			raster.Trough(Para(10f, 49f, 798f, 36f), C(0.07f, 0.028f, 0.026f), C(0.17f, 0.045f, 0.03f), 18f);
			raster.Rivet(814.2f, 54f, 2.4f);
			raster.Rivet(823.8f, 73f, 2.4f);
			raster.Metal(poly3, C(0.45f, 0.48f, 0.54f), C(0.15f, 0.165f, 0.2f), 3f);
			raster.Flat(Para(31.5f, 97f, 531f, 24f), Black);
			float num = 127.5f;
			for (int i = 0; i < 4; i++)
			{
				raster.Trough(Para(33.5f + (float)i * (num + 6f), 99f, num, 20f), C(0.035f, 0.05f, 0.08f), C(0.07f, 0.095f, 0.135f), 10f);
			}
			for (int j = 1; j < 4; j++)
			{
				raster.Flat(Para(33.5f + (float)j * (num + 6f) - 3f - 1f, 98f, 2f, 22f), C(0.55f, 0.58f, 0.63f));
			}
			raster.Metal(poly4, C(0.34f, 0.36f, 0.4f), C(0.13f, 0.14f, 0.17f), 2f);
			raster.Flat(Para(46.5f, 128.5f, 398f, 13f), Black);
			float num2 = 36.9f;
			for (int k = 0; k < 10; k++)
			{
				raster.Flat(Para(48f + (float)k * (num2 + 3f), 130f, num2, 10f), C(0.075f, 0.068f, 0.045f));
			}
			return raster.Build("HudChapa", whiteMask: false);
		}

		private static Sprite BuildHealthOverlay(float s)
		{
			Raster raster = new Raster(816f, 36f, s, 0f, 0f);
			Vector2[] poly = Para(0f, 0f, 798f, 36f);
			raster.Fill(poly, (float x, float y, float depth, Vector2 n) =>
			{
				float num4 = y / 36f;
				if (num4 < 0.42f)
				{
					return new Color(1f, 1f, 1f, Mathf.Lerp(0.26f, 0.06f, num4 / 0.42f));
				}
				return (num4 > 0.68f) ? new Color(0f, 0f, 0f, Mathf.Lerp(0f, 0.34f, (num4 - 0.68f) / 0.32f)) : new Color(0f, 0f, 0f, 0f);
			});
			raster.Flat(Para(2f, 3f, 794f, 1.4f), new Color(1f, 1f, 1f, 0.35f));
			for (int num = 1; num < 20; num++)
			{
				float num2 = 798f * (float)num / 20f;
				if (num % 5 == 0)
				{
					raster.Flat(Para(num2 - 1.6f, 0f, 3.2f, 36f), new Color(0f, 0f, 0f, 0.7f));
					raster.Flat(Para(num2 + 1.6f, 0f, 1.2f, 36f), new Color(1f, 1f, 1f, 0.28f));
				}
				else
				{
					float num3 = ((num % 2 == 0) ? 16.56f : 8.639999f);
					raster.Flat(Para(num2 - 1f + (36f - num3) * 0.5f, 36f - num3, 2f, num3), new Color(0f, 0f, 0f, (num % 2 == 0) ? 0.55f : 0.42f));
				}
			}
			return raster.Build("HudVidaMarcas", whiteMask: false);
		}

		private static Sprite BuildSuperOverlay(float s)
		{
			Raster raster = new Raster(538f, 20f, s, 0f, 0f);
			float num = 127.5f;
			for (int i = 0; i < 4; i++)
			{
				float num2 = (float)i * (num + 6f);
				raster.Flat(Para(num2 + 2f, 2f, num - 4f, 4f), new Color(1f, 1f, 1f, 0.06f));
				for (int j = 1; j < 5; j++)
				{
					raster.Flat(Para(num2 + num * (float)j / 5f + 5.6f, 11.2f, 1.4f, 8.8f), new Color(0f, 0f, 0f, 0.4f));
				}
			}
			return raster.Build("HudSuperMarcas", whiteMask: false);
		}

		private static Sprite BuildRim(string name, Vector2[] shape, float w, float h, float s)
		{
			Raster raster = new Raster(w + 20f, h + 20f, s, 10f, 10f);
			raster.Ring(shape, 3f, 9f);
			return raster.Build(name, whiteMask: true);
		}

		private static Vector2[] ClockShape(float inset, float top)
		{
			float num = 1260f / 4095f;
			float num2 = inset + top;
			float num3 = 104f - inset;
			return new Vector2[4]
			{
				new Vector2(num2 * num + inset, num2),
				new Vector2(200f - num2 * num - inset, num2),
				new Vector2(200f - num3 * num - inset, num3),
				new Vector2(num3 * num + inset, num3)
			};
		}

		private static Sprite BuildClock(float s)
		{
			Raster raster = new Raster(220f, 124f, s, 10f, 10f);
			Vector2[] poly = ClockShape(0f, 0f);
			raster.Shadow(poly, 0f, 5f, 10f, 0.65f);
			raster.Metal(poly, C(0.64f, 0.67f, 0.72f), C(0.2f, 0.215f, 0.25f), 5f);
			raster.Flat(ClockShape(6f, 0f), Black);
			raster.Hazard(ClockShape(8f, 0f), Amber, Black, 13f, 17f);
			Vector2[] poly2 = ClockShape(8f, 12f);
			raster.Fill(poly2, (float x, float y, float depth, Vector2 n) =>
			{
				float t = Mathf.InverseLerp(20f, 96f, y);
				Color result = Color.Lerp(C(0.05f, 0.065f, 0.095f), C(0.11f, 0.135f, 0.18f), t);
				if (((int)(y * 0.5f) & 1) == 0)
				{
					result *= 0.9f;
				}
				result *= Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(depth / 7f));
				result.a = 1f;
				return result;
			});
			raster.Rivet(41f, 99.5f, 2.2f);
			raster.Rivet(159f, 99.5f, 2.2f);
			return raster.Build("HudReloj", whiteMask: false);
		}

		private static Sprite BuildStrip(float s)
		{
			Raster raster = new Raster(320f, 54f, s, 10f, 10f);
			Vector2[] poly = new Vector2[4]
			{
				new Vector2(0f, 0f),
				new Vector2(300f, 0f),
				new Vector2(283f, 34f),
				new Vector2(17f, 34f)
			};
			raster.Shadow(poly, 0f, 3f, 8f, 0.55f);
			raster.Metal(poly, C(0.17f, 0.19f, 0.23f, 0.96f), C(0.07f, 0.078f, 0.098f, 0.96f), 3f);
			raster.Flat(new Vector2[4]
			{
				new Vector2(86f, 30f),
				new Vector2(214f, 30f),
				new Vector2(212f, 33f),
				new Vector2(88f, 33f)
			}, Amber);
			return raster.Build("HudTiraRonda", whiteMask: false);
		}

		private static Sprite BuildLamp(bool on, float s)
		{
			Raster raster = new Raster(32f, 32f, s, 0f, 0f);
			Vector2 c = new Vector2(16f, 16f);
			raster.Flat(Polygon(c, 15.428572f, 6), Black);
			if (!on)
			{
				raster.Flat(Polygon(c, 13.714287f, 6), Color.white);
				raster.Flat(Polygon(c, 9.828572f, 6), C(0.13f, 0.13f, 0.13f));
			}
			else
			{
				raster.Fill(Polygon(c, 13.142858f, 6), (float x, float y, float depth, Vector2 n) =>
				{
					float num = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(depth / 9.142858f));
					if (y < c.y - 3.4285717f)
					{
						num = Mathf.Min(1f, num + 0.14f);
					}
					return new Color(num, num, num, 1f);
				});
			}
			return raster.Build(on ? "HudLamparaOn" : "HudLamparaOff", whiteMask: false);
		}

		private static Sprite BuildBand()
		{
			Texture2D texture2D = new Texture2D(256, 4, TextureFormat.RGBA32, mipChain: false)
			{
				name = "HudFranja",
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear
			};
			Color32[] array = new Color32[1024];
			for (int i = 0; i < 256; i++)
			{
				float num = Mathf.Clamp01((float)Mathf.Min(i, 255 - i) / 78f);
				byte a = (byte)Mathf.RoundToInt(num * num * (3f - 2f * num) * 255f);
				for (int j = 0; j < 4; j++)
				{
					array[j * 256 + i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return Sprite.Create(texture2D, new Rect(0f, 0f, 256f, 4f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
		}

		private static Color C(float r, float g, float b, float a = 1f)
		{
			return new Color(r, g, b, a);
		}

		private static Vector2[] Para(float x, float y, float w, float h)
		{
			float num = h * 0.5f;
			return new Vector2[4]
			{
				new Vector2(x, y),
				new Vector2(x + w, y),
				new Vector2(x + w + num, y + h),
				new Vector2(x + num, y + h)
			};
		}

		private static Vector2[] Polygon(Vector2 center, float radius, int sides)
		{
			Vector2[] array = new Vector2[sides];
			for (int i = 0; i < sides; i++)
			{
				float f = (float)i * MathF.PI * 2f / (float)sides;
				array[i] = center + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * radius;
			}
			return array;
		}
	}
}
