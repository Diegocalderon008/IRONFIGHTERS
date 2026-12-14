using System;
using UnityEngine;

namespace TurnoDeNoche
{
	/// <summary>Emblemas de robot dibujados por código (máscara blanca que se tiñe con el color del robot).</summary>
	public static class ExpansionEmblems
	{
		private static readonly Sprite[] cache = new Sprite[8];

		private const int Size = 128;

		public static Sprite Get(int kind)
		{
			kind = Mathf.Clamp(kind, 0, cache.Length - 1);
			if (cache[kind] == null)
			{
				cache[kind] = Make(kind);
			}
			return cache[kind];
		}

		private static float Seg(Vector2 p, Vector2 a, Vector2 b)
		{
			Vector2 ab = b - a;
			float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
			return (p - (a + ab * t)).magnitude;
		}

		private static bool InPoly(Vector2 p, Vector2[] v)
		{
			bool inside = false;
			int j = v.Length - 1;
			for (int i = 0; i < v.Length; i++)
			{
				if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x)
				{
					inside = !inside;
				}
				j = i;
			}
			return inside;
		}

		private static float PolyEdge(Vector2 p, Vector2[] v)
		{
			float d = float.MaxValue;
			int j = v.Length - 1;
			for (int i = 0; i < v.Length; i++)
			{
				d = Mathf.Min(d, Seg(p, v[j], v[i]));
				j = i;
			}
			return d;
		}

		/// <summary>Distancia con signo aproximada (negativa dentro) en unidades -1..1.</summary>
		private static float Shape(int kind, Vector2 p)
		{
			switch (kind)
			{
			case 0:
			{
				Vector2[] hex = new Vector2[6];
				for (int i = 0; i < 6; i++)
				{
					float a = (float)i * MathF.PI / 3f + MathF.PI / 6f;
					hex[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.8f;
				}
				float outer = InPoly(p, hex) ? (0f - PolyEdge(p, hex)) : PolyEdge(p, hex);
				float hole = 0.32f - p.magnitude;
				return Mathf.Max(outer, hole);
			}
			case 1:
			{
				Vector2[] tri = new Vector2[3]
				{
					new Vector2(0f, 0.85f),
					new Vector2(-0.78f, -0.6f),
					new Vector2(0.78f, -0.6f)
				};
				Vector2[] inner = new Vector2[3]
				{
					new Vector2(0f, 0.3f),
					new Vector2(-0.3f, -0.3f),
					new Vector2(0.3f, -0.3f)
				};
				float o = InPoly(p, tri) ? (0f - PolyEdge(p, tri)) : PolyEdge(p, tri);
				float h = InPoly(p, inner) ? PolyEdge(p, inner) : (0f - PolyEdge(p, inner));
				return Mathf.Max(o, h);
			}
			case 2:
			{
				Vector2 q = new Vector2(Mathf.Abs(p.x), p.y + 0.1f);
				Vector2 d = new Vector2(Mathf.Max(q.x - 0.5f, 0f), Mathf.Max(Mathf.Abs(q.y) - 0.42f, 0f));
				float box = d.magnitude + Mathf.Min(Mathf.Max(q.x - 0.5f, Mathf.Abs(q.y) - 0.42f), 0f) - 0.12f;
				float k = float.MaxValue;
				for (int i = 0; i < 4; i++)
				{
					k = Mathf.Min(k, (p - new Vector2(-0.45f + (float)i * 0.3f, 0.5f)).magnitude - 0.17f);
				}
				float thumb = Seg(p, new Vector2(-0.62f, 0f), new Vector2(-0.3f, -0.25f)) - 0.13f;
				return Mathf.Min(Mathf.Min(box, k), thumb);
			}
			case 3:
			{
				Vector2[] bolt = new Vector2[6]
				{
					new Vector2(0.2f, 0.9f),
					new Vector2(-0.45f, -0.05f),
					new Vector2(-0.02f, -0.05f),
					new Vector2(-0.22f, -0.9f),
					new Vector2(0.48f, 0.15f),
					new Vector2(0.05f, 0.15f)
				};
				return InPoly(p, bolt) ? (0f - PolyEdge(p, bolt)) : PolyEdge(p, bolt);
			}
			case 4:
			{
				float body = (p - new Vector2(0f, -0.3f)).magnitude - 0.5f;
				Vector2[] tip = new Vector2[3]
				{
					new Vector2(-0.48f, -0.18f),
					new Vector2(0.12f, 0.92f),
					new Vector2(0.48f, -0.18f)
				};
				float t = InPoly(p, tip) ? (0f - PolyEdge(p, tip)) : PolyEdge(p, tip);
				float flame = Mathf.Min(body, t);
				float inner = Mathf.Max((p - new Vector2(0f, -0.38f)).magnitude - 0.22f, 0f - flame - 0.08f);
				return Mathf.Max(flame, 0f - inner);
			}
			case 5:
			{
				float d5 = float.MaxValue;
				for (int i = 0; i < 6; i++)
				{
					float a = (float)i * MathF.PI / 3f;
					Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
					d5 = Mathf.Min(d5, Seg(p, Vector2.zero, dir * 0.85f) - 0.07f);
					Vector2 m = dir * 0.55f;
					Vector2 n = new Vector2(0f - dir.y, dir.x);
					d5 = Mathf.Min(d5, Seg(p, m, m + (dir + n) * 0.18f) - 0.05f);
					d5 = Mathf.Min(d5, Seg(p, m, m + (dir - n) * 0.18f) - 0.05f);
				}
				return Mathf.Min(d5, p.magnitude - 0.14f);
			}
			case 6:
			{
				float lid = Mathf.Max((p - new Vector2(0f, -0.55f)).magnitude - 0.95f, (p - new Vector2(0f, 0.55f)).magnitude - 0.95f);
				float ring = Mathf.Abs(lid + 0.05f) - 0.07f;
				float pupil = p.magnitude - 0.2f;
				return Mathf.Min(ring, pupil);
			}
			default:
			{
				float orbit = Mathf.Abs(new Vector2(p.x, p.y * 2.4f).magnitude - 0.78f) / 1.4f - 0.05f;
				float core = p.magnitude - 0.26f;
				float moon = (p - new Vector2(0.66f, 0.22f)).magnitude - 0.11f;
				return Mathf.Min(Mathf.Min(orbit, core), moon);
			}
			}
		}

		private static Sprite Make(int kind)
		{
			Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false)
			{
				name = "Emblema" + kind,
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear
			};
			Color32[] px = new Color32[Size * Size];
			float aa = 2.5f / (float)Size;
			for (int y = 0; y < Size; y++)
			{
				for (int x = 0; x < Size; x++)
				{
					Vector2 p = new Vector2(((float)x + 0.5f) / (float)Size * 2f - 1f, ((float)y + 0.5f) / (float)Size * 2f - 1f);
					float d = Shape(kind, p);
					float a = Mathf.Clamp01(0.5f - d / aa);
					px[y * Size + x] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(a * 255f));
				}
			}
			tex.SetPixels32(px);
			tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
		}
	}
}
