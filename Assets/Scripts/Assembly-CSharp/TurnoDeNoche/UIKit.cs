using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public static class UIKit
	{
		public static readonly Color Ink = new Color(0.93f, 0.9f, 0.83f, 1f);

		public static readonly Color Dim = new Color(0.62f, 0.6f, 0.55f, 1f);

		public static readonly Color Faint = new Color(0.4f, 0.39f, 0.36f, 1f);

		public static readonly Color Ochre = new Color(0.9f, 0.6f, 0.16f, 1f);

		public static readonly Color Cyan = new Color(0.4f, 0.8f, 0.88f, 1f);

		public static readonly Color Panel = new Color(0.055f, 0.06f, 0.065f, 0.9f);

		public static readonly Color PanelLight = new Color(0.12f, 0.125f, 0.13f, 0.95f);

		public static readonly Color Steel = new Color(0.24f, 0.25f, 0.26f, 1f);

		public static readonly Color Danger = new Color(0.92f, 0.28f, 0.16f, 1f);

		public static readonly Color Good = new Color(0.6f, 0.86f, 0.38f, 1f);

		public static readonly Color Energy = new Color(0.98f, 0.82f, 0.3f, 1f);

		private static Font body;

		private static Font head;

		public const float RefWidth = 1920f;

		public const float RefHeight = 1080f;

		public const int SizeTitle = 56;

		public const int SizeHeading = 34;

		public const int SizeOption = 32;

		public const int SizeBody = 24;

		public const int SizeSmall = 21;

		public const int SizeLabel = 18;

		public const float Pad = 40f;

		public static Font Body
		{
			get
			{
				if (!(body != null))
				{
					return body = LoadFont("Bahnschrift", "Segoe UI", "Arial");
				}
				return body;
			}
		}

		public static Font Head
		{
			get
			{
				if (!(head != null))
				{
					return head = LoadFont("Bahnschrift SemiBold Condensed", "Bahnschrift Condensed", "Bahnschrift SemiBold", "Bahnschrift", "Arial");
				}
				return head;
			}
		}

		private static Font LoadFont(params string[] names)
		{
			HashSet<string> hashSet = new HashSet<string>(Font.GetOSInstalledFontNames());
			foreach (string text in names)
			{
				if (hashSet.Contains(text))
				{
					return Font.CreateDynamicFontFromOSFont(text, 48);
				}
			}
			return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		}

		public static Canvas MakeCanvas(string name, int order, Transform parent = null)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
			if (parent != null)
			{
				gameObject.transform.SetParent(parent, worldPositionStays: false);
			}
			Canvas component = gameObject.GetComponent<Canvas>();
			component.renderMode = RenderMode.ScreenSpaceOverlay;
			component.sortingOrder = order;
			component.pixelPerfect = false;
			CanvasScaler component2 = gameObject.GetComponent<CanvasScaler>();
			component2.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			component2.referenceResolution = new Vector2(1920f, 1080f);
			component2.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
			component2.matchWidthOrHeight = 0.5f;
			return component;
		}

		public static Text Fit(Text t, int minSize)
		{
			t.horizontalOverflow = HorizontalWrapMode.Wrap;
			t.verticalOverflow = VerticalWrapMode.Truncate;
			t.resizeTextForBestFit = true;
			t.resizeTextMaxSize = t.fontSize;
			t.resizeTextMinSize = Mathf.Min(minSize, t.fontSize);
			return t;
		}

		public static Image Rule(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, float width, Color color, float thickness = 2f)
		{
			Image image = Img(parent, name, color);
			Place(image.rectTransform, anchor, pivot, pos, new Vector2(width, thickness));
			return image;
		}

		public static Image RuleH(Transform parent, string name, float y, float margin, Color color, float thickness = 2f)
		{
			Image image = Img(parent, name, color);
			RectTransform rectTransform = image.rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 1f);
			rectTransform.anchorMax = new Vector2(1f, 1f);
			rectTransform.pivot = new Vector2(0.5f, 1f);
			rectTransform.offsetMin = new Vector2(margin, y - thickness);
			rectTransform.offsetMax = new Vector2(0f - margin, y);
			return image;
		}

		public static Text Row(Transform parent, string name, string text, int size, Color color, TextAnchor align, float y, float height, float margin, bool heading = false)
		{
			Text text2 = Txt(parent, name, text, size, color, align, heading);
			RectTransform rectTransform = text2.rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 1f);
			rectTransform.anchorMax = new Vector2(1f, 1f);
			rectTransform.pivot = new Vector2(0.5f, 1f);
			rectTransform.offsetMin = new Vector2(margin, y - height);
			rectTransform.offsetMax = new Vector2(0f - margin, y);
			return text2;
		}

		public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
		{
			RectTransform obj = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
			obj.SetParent(parent, worldPositionStays: false);
			Vector2 anchorMin = (obj.anchorMax = anchor);
			obj.anchorMin = anchorMin;
			obj.pivot = pivot;
			obj.anchoredPosition = pos;
			obj.sizeDelta = size;
			return obj;
		}

		public static RectTransform Stretch(Transform parent, string name, float margin = 0f)
		{
			RectTransform obj = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
			obj.SetParent(parent, worldPositionStays: false);
			obj.anchorMin = Vector2.zero;
			obj.anchorMax = Vector2.one;
			obj.offsetMin = new Vector2(margin, margin);
			obj.offsetMax = new Vector2(0f - margin, 0f - margin);
			return obj;
		}

		public static Image Img(Transform parent, string name, Color color, Sprite sprite = null, Image.Type type = Image.Type.Simple)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			Image component = gameObject.GetComponent<Image>();
			component.sprite = ((sprite != null) ? sprite : UISprites.Solid);
			component.type = ((sprite != null) ? type : Image.Type.Simple);
			component.color = color;
			component.raycastTarget = false;
			return component;
		}

		public static Image Img(RectTransform rt, Color color, Sprite sprite = null, Image.Type type = Image.Type.Simple)
		{
			Image image = rt.gameObject.AddComponent<Image>();
			image.sprite = ((sprite != null) ? sprite : UISprites.Solid);
			image.type = ((sprite != null) ? type : Image.Type.Simple);
			image.color = color;
			image.raycastTarget = false;
			return image;
		}

		public static Text Txt(Transform parent, string name, string text, int size, Color color, TextAnchor align, bool heading = false)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			Text component = gameObject.GetComponent<Text>();
			component.font = (heading ? Head : Body);
			component.text = text;
			component.fontSize = size;
			component.color = color;
			component.alignment = align;
			component.horizontalOverflow = HorizontalWrapMode.Overflow;
			component.verticalOverflow = VerticalWrapMode.Overflow;
			component.raycastTarget = false;
			component.supportRichText = true;
			return component;
		}

		public static Text Txt(RectTransform rt, string text, int size, Color color, TextAnchor align, bool heading = false)
		{
			Text text2 = rt.gameObject.AddComponent<Text>();
			text2.font = (heading ? Head : Body);
			text2.text = text;
			text2.fontSize = size;
			text2.color = color;
			text2.alignment = align;
			text2.horizontalOverflow = HorizontalWrapMode.Wrap;
			text2.verticalOverflow = VerticalWrapMode.Overflow;
			text2.raycastTarget = false;
			text2.supportRichText = true;
			return text2;
		}

		public static void Fill(RectTransform rt)
		{
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			Vector2 offsetMin = (rt.offsetMax = Vector2.zero);
			rt.offsetMin = offsetMin;
		}

		public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
		{
			Vector2 anchorMin = (rt.anchorMax = anchor);
			rt.anchorMin = anchorMin;
			rt.pivot = pivot;
			rt.anchoredPosition = pos;
			rt.sizeDelta = size;
		}

		public static Shadow AddShadow(Graphic g, float dist = 2f, float alpha = 0.8f)
		{
			Shadow shadow = g.gameObject.AddComponent<Shadow>();
			shadow.effectColor = new Color(0f, 0f, 0f, alpha);
			shadow.effectDistance = new Vector2(dist, 0f - dist);
			return shadow;
		}

		public static Outline AddOutline(Graphic g, Color c, float dist = 2f)
		{
			Outline outline = g.gameObject.AddComponent<Outline>();
			outline.effectColor = c;
			outline.effectDistance = new Vector2(dist, 0f - dist);
			return outline;
		}

		public static RectTransform Plate(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color fill, Color accent)
		{
			RectTransform rectTransform = Rect(parent, name, anchor, pivot, pos, size);
			Img(rectTransform, fill, UISprites.Chamfer, Image.Type.Sliced).pixelsPerUnitMultiplier = 1f;
			RectTransform rectTransform2 = Img(rectTransform, "Franja", accent, UISprites.Solid).rectTransform;
			rectTransform2.anchorMin = new Vector2(0f, 1f);
			rectTransform2.anchorMax = new Vector2(0.35f, 1f);
			rectTransform2.pivot = new Vector2(0f, 1f);
			rectTransform2.anchoredPosition = new Vector2(14f, 0f);
			rectTransform2.sizeDelta = new Vector2(0f, 4f);
			return rectTransform;
		}

		public static string Hex(Color c)
		{
			return ColorUtility.ToHtmlStringRGB(c);
		}

		public static Vector2 CanvasSize(Canvas c)
		{
			if (c == null)
			{
				return new Vector2(1920f, 1080f);
			}
			Vector2 size = ((RectTransform)c.transform).rect.size;
			if (!(size.x > 1f) || !(size.y > 1f))
			{
				return new Vector2(1920f, 1080f);
			}
			return size;
		}
	}
}
