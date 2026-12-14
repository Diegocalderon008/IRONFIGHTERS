using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class MenuLogo : MonoBehaviour
	{
		public const float Height = 304f;

		private const float Periodo = 5.6f;

		private const float Barrido = 1.15f;

		private const float Ventana = 150f;

		private const float Left = 36f;

		private RectTransform window;

		private RectTransform counter;

		private float width;

		private float start;

		private static readonly MenuForgedText.Band[] Metal = new MenuForgedText.Band[4]
		{
			new MenuForgedText.Band
			{
				from = 0f,
				to = 0.2f,
				bottom = new Color(0.98f, 0.8f, 0.5f),
				top = new Color(0.72f, 0.7f, 0.68f)
			},
			new MenuForgedText.Band
			{
				from = 0.2f,
				to = 0.5f,
				bottom = new Color(0.72f, 0.7f, 0.68f),
				top = new Color(0.45f, 0.49f, 0.56f)
			},
			new MenuForgedText.Band
			{
				from = 0.5f,
				to = 0.54f,
				bottom = new Color(0.45f, 0.49f, 0.56f),
				top = new Color(1f, 1f, 1f)
			},
			new MenuForgedText.Band
			{
				from = 0.54f,
				to = 1f,
				bottom = new Color(0.98f, 0.98f, 0.97f),
				top = new Color(0.8f, 0.85f, 0.92f)
			}
		};

		public static MenuLogo Create(Transform parent, Vector2 pos, float width)
		{
			RectTransform rectTransform = UIKit.Rect(parent, "Logo", new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(width, 304f));
			rectTransform.gameObject.AddComponent<Canvas>();
			MenuLogo menuLogo = rectTransform.gameObject.AddComponent<MenuLogo>();
			menuLogo.width = width;
			menuLogo.Build(rectTransform);
			return menuLogo;
		}

		private void Build(RectTransform root)
		{
			Vector2 vector = new Vector2(0f, 1f);
			Vector2 pivot = new Vector2(0.5f, 0.5f);
			Image image = MenuArt.Fill(root, "Sombra", MenuArt.Plate, new Color(0f, 0f, 0f, 0.55f));
			image.rectTransform.offsetMin = new Vector2(10f, -12f);
			image.rectTransform.offsetMax = new Vector2(10f, -12f);
			MenuArt.Fill(root, "Placa", MenuArt.Plate, new Color(0.93f, 0.95f, 1f, 0.97f));
			MenuArt.Fill(root, "Cepillado", MenuArt.Brushed, new Color(1f, 1f, 1f, 0.85f), 12f, Image.Type.Tiled);
			MenuArt.Rivets(root, 21f, 17f);
			MenuArt.At(root, "Liston", UISprites.Solid, UIKit.Ochre, vector, vector, new Vector2(46f, -4f), new Vector2(150f, 4f));
			float num = width - 36f - 40f;
			float num2 = width - 108f;
			float num3 = -96f;
			MenuArt.At(root, "Emblema_Halo", UISprites.Glow, new Color(1f, 0.55f, 0.1f, 0.28f), vector, pivot, new Vector2(num2, num3), new Vector2(190f, 190f));
			MenuArt.At(root, "Emblema_Sombra", UISprites.Nut, new Color(0f, 0f, 0f, 0.7f), vector, pivot, new Vector2(num2 + 5f, num3 - 6f), new Vector2(132f, 132f));
			MenuArt.At(root, "Emblema_Tuerca", UISprites.Nut, new Color(0.9f, 0.6f, 0.16f), vector, pivot, new Vector2(num2, num3), new Vector2(132f, 132f));
			MenuArt.At(root, "Emblema_Aro", UISprites.NutEmpty, new Color(1f, 0.86f, 0.52f), vector, pivot, new Vector2(num2, num3), new Vector2(132f, 132f));
			MenuArt.At(root, "Emblema_Fondo", UISprites.Glow, new Color(0f, 0f, 0f, 1f), vector, pivot, new Vector2(num2, num3), new Vector2(96f, 96f));
			MenuArt.At(root, "Emblema_Nucleo", UISprites.Nut, new Color(0.07f, 0.08f, 0.1f), vector, pivot, new Vector2(num2, num3), new Vector2(84f, 84f));
			MenuArt.At(root, "Emblema_Rayo", UISprites.Bolt, new Color(1f, 0.9f, 0.62f), vector, pivot, new Vector2(num2, num3), new Vector2(66f, 70f));
			MenuArt.At(root, "Franjas_Fondo", UISprites.Solid, new Color(0f, 0f, 0f, 0.6f), vector, vector, new Vector2(32f, -249f), new Vector2(num + 8f, 18f));
			MenuArt.At(root, "Franjas", UISprites.Stripes, new Color(0.98f, 0.66f, 0.14f), vector, vector, new Vector2(36f, -252f), new Vector2(num, 12f), Image.Type.Tiled);
			Text text = UIKit.Txt(root, "Lema", "C O M B A T E   D E   R O B O T S", 20, new Color(0.66f, 0.86f, 0.94f), TextAnchor.MiddleCenter, heading: true);
			UIKit.Place(text.rectTransform, vector, vector, new Vector2(36f, -268f), new Vector2(num, 28f));
			UIKit.Fit(text, 14);
			UIKit.AddShadow(text, 2f, 0.85f);
			Line(root, "IRON", 172, new Vector2(36f, -34f), new Vector2(330f, 128f), 0f);
			Line(root, "FIGHTERS", 112, new Vector2(36f, -165f), new Vector2(num, 82f), num);
			window = UIKit.Rect(root, "Destello", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(150f, 304f));
			window.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(69, 0);
			counter = UIKit.Rect(window, "Copia", vector, vector, Vector2.zero, new Vector2(width, 304f));
			Color color = new Color(1f, 0.97f, 0.86f, 0.85f);
			Layer(counter, "Brillo1", "IRON", 172, new Vector2(36f, -34f), new Vector2(330f, 128f), 0f, color, null);
			Layer(counter, "Brillo2", "FIGHTERS", 112, new Vector2(36f, -165f), new Vector2(num, 82f), num, color, null);
			window.gameObject.SetActive(value: false);
		}

		private static void Line(Transform root, string text, int size, Vector2 pos, Vector2 box, float fit)
		{
			Layer(root, text + "_Sombra", text, size, pos + new Vector2(11f, -13f), box, fit, new Color(0f, 0f, 0f, 0.6f), null);
			Layer(root, text + "_Canto2", text, size, pos + new Vector2(6f, -7f), box, fit, new Color(0.24f, 0.11f, 0.04f), null);
			Layer(root, text + "_Canto1", text, size, pos + new Vector2(3f, -3.5f), box, fit, new Color(0.74f, 0.4f, 0.1f), null);
			Layer(root, text + "_Filo", text, size, pos + new Vector2(-1.5f, 2f), box, fit, new Color(1f, 0.96f, 0.88f), null);
			UIKit.AddOutline(Layer(root, text + "_Cara", text, size, pos, box, fit, Color.white, Metal), new Color(0.04f, 0.04f, 0.05f, 0.55f), 1.2f);
		}

		private static Text Layer(Transform parent, string name, string text, int size, Vector2 pos, Vector2 box, float fit, Color color, MenuForgedText.Band[] bands)
		{
			Text text2 = UIKit.Txt(parent, name, text, size, color, TextAnchor.MiddleLeft, heading: true);
			text2.supportRichText = false;
			text2.fontStyle = FontStyle.Bold;
			UIKit.Place(text2.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, box);
			MenuForgedText menuForgedText = text2.gameObject.AddComponent<MenuForgedText>();
			menuForgedText.width = fit;
			menuForgedText.bands = bands;
			return text2;
		}

		private void OnEnable()
		{
			start = Time.unscaledTime - 5.6f + 1.2f;
		}

		private void Update()
		{
			if (!(window == null))
			{
				float num = Mathf.Repeat(Time.unscaledTime - start, 5.6f);
				bool flag = num < 1.15f;
				if (window.gameObject.activeSelf != flag)
				{
					window.gameObject.SetActive(flag);
				}
				if (flag)
				{
					float num2 = Mathf.Lerp(-150f, width, num / 1.15f);
					window.anchoredPosition = new Vector2(num2, 0f);
					counter.anchoredPosition = new Vector2(0f - num2, 0f);
				}
			}
		}
	}
}
