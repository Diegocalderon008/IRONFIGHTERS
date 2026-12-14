using System;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	/// <summary>
	/// Nueva pantalla de selección de robots: dos fichas destacadas (jugador 1 y jugador 2 / IA)
	/// y una rejilla con todos los robots del catálogo. MenuFlow la construye y la alimenta;
	/// la navegación, la confirmación y el flujo de partida siguen siendo los de MenuFlow.
	/// </summary>
	public sealed class RobotSelectView
	{
		private sealed class Card
		{
			public RectTransform root;

			public Image accent;

			public Image emblem;

			public Image emblemGlow;

			public Text role;

			public Text name;

			public Text title;

			public Text origin;

			public Text specialty;

			public Text style;

			public Image[][] nuts;

			public Text tecTitle;

			public Text tecText;

			public Text supName;

			public Text supText;

			public Image veil;

			public string shownId;

			public float flash;
		}

		private sealed class Cell
		{
			public RectTransform root;

			public Image back;

			public Image emblem;

			public Text name;

			public Image frameA;

			public Image frameB;

			public Text tag;

			public Color accent;
		}

		public const float CardWidth = 400f;

		private const float CardTop = -136f;

		private const float CardHeight = 820f;

		private const float CellW = 112f;

		private const float CellH = 124f;

		private const float CellGap = 10f;

		private static readonly string[] StatNames = new string[5] { "Fuerza", "Velocidad", "Defensa", "Alcance", "Resistencia" };

		private static readonly Color ColJ1 = new Color(0.9f, 0.6f, 0.16f, 1f);

		private static readonly Color ColJ2 = new Color(0.4f, 0.8f, 0.88f, 1f);

		private static readonly Color ColIA = new Color(0.79f, 0.77f, 0.72f, 1f);

		private readonly Card[] cards = new Card[2];

		private Cell[] cells = new Cell[0];

		private RectTransform grid;

		public RectTransform Grid => grid;

		public int Count => cells.Length;

		public int Columns { get; private set; } = 8;

		public void Build(RectTransform panel)
		{
			RobotData[] robots = (GameCatalog.I != null) ? GameCatalog.I.robots : Array.Empty<RobotData>();
			for (int i = 0; i < 2; i++)
			{
				cards[i] = BuildCard(panel, i);
			}
			int n = robots.Length;
			Columns = (n <= 8) ? Mathf.Max(1, n) : Mathf.CeilToInt((float)n / 2f);
			int rows = Mathf.CeilToInt((float)n / (float)Columns);
			float w = (float)Columns * CellW + (float)(Columns - 1) * CellGap + 36f;
			float h = (float)rows * CellH + (float)(rows - 1) * CellGap + 36f;
			grid = UIKit.Rect(panel, "Rejilla", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(w, h));
			MenuArt.Fill(grid, "Fondo", UISprites.Chamfer, new Color(0.03f, 0.035f, 0.045f, 0.88f));
			MenuArt.Fill(grid, "Filo", UISprites.ChamferLine, new Color(MenuArt.Acero.r, MenuArt.Acero.g, MenuArt.Acero.b, 0.3f));
			MenuArt.At(grid, "Liston", UISprites.Solid, new Color(UIKit.Ochre.r, UIKit.Ochre.g, UIKit.Ochre.b, 0.8f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(w - 80f, 3f));
			cells = new Cell[n];
			for (int j = 0; j < n; j++)
			{
				int c = j % Columns;
				int r = j / Columns;
				float x = 18f + (float)c * (CellW + CellGap);
				float y = -18f - (float)r * (CellH + CellGap);
				cells[j] = BuildCell(grid, j, robots[j], new Vector2(x, y));
			}
		}

		private static Color Accent(RobotData rd, Color fallback)
		{
			if (rd == null || !(rd.colorAcento.a > 0.01f))
			{
				return fallback;
			}
			Color c = rd.colorAcento;
			c.a = 1f;
			return c;
		}

		private Cell BuildCell(RectTransform parent, int index, RobotData rd, Vector2 pos)
		{
			Cell cell = new Cell();
			Color acc = Accent(rd, UIKit.Ochre);
			cell.accent = acc;
			cell.root = UIKit.Rect(parent, "Robot" + index, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(CellW, CellH));
			cell.back = MenuArt.Fill(cell.root, "Fondo", UISprites.Chamfer, new Color(0.07f, 0.08f, 0.1f, 0.96f));
			cell.back.raycastTarget = true;
			MenuArt.At(cell.root, "Franja", UISprites.Solid, acc, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(CellW - 24f, 4f));
			Image halo = MenuArt.At(cell.root, "Halo", UISprites.Glow, new Color(acc.r, acc.g, acc.b, 0.25f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(96f, 96f));
			halo.raycastTarget = false;
			int emblema = 0;
			if (rd != null && ExpansionRoster.TryGet(rd.id, out ExpansionRoster.Info info))
			{
				emblema = info.emblema;
			}
			cell.emblem = MenuArt.At(cell.root, "Emblema", ExpansionEmblems.Get(emblema), acc, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(58f, 58f));
			cell.name = UIKit.Txt(cell.root, "Nombre", (rd != null && rd.nombre != null) ? rd.nombre.ToUpperInvariant() : "?", 19, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			UIKit.Place(cell.name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(CellW - 8f, 28f));
			UIKit.Fit(cell.name, 12);
			cell.frameA = MenuArt.Fill(cell.root, "CursorJ1", UISprites.ChamferLine, ColJ1, -3f);
			cell.frameB = MenuArt.Fill(cell.root, "CursorJ2", UISprites.ChamferLine, ColJ2, -8f);
			cell.frameA.enabled = false;
			cell.frameB.enabled = false;
			cell.tag = UIKit.Txt(cell.root, "Marca", "", 17, UIKit.Ink, TextAnchor.LowerCenter, heading: true);
			UIKit.Place(cell.tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(CellW + 30f, 24f));
			UIKit.AddShadow(cell.tag, 2f, 0.9f);
			return cell;
		}

		private Card BuildCard(RectTransform panel, int i)
		{
			bool right = i == 1;
			Vector2 anchor = new Vector2(right ? 1f : 0f, 1f);
			Card c = new Card();
			RectTransform col = UIKit.Plate(panel, "Ficha" + i, anchor, anchor, new Vector2(right ? (-40f) : 40f, CardTop), new Vector2(CardWidth, CardHeight), new Color(0.045f, 0.055f, 0.07f, 0.96f), right ? ColJ2 : ColJ1);
			c.root = col;
			MenuArt.Frame(col, right ? ColJ2 : ColJ1);
			Vector2 tl = new Vector2(0f, 1f);
			c.accent = MenuArt.At(col, "Acento", UISprites.Solid, ColJ1, tl, tl, new Vector2(0f, -6f), new Vector2(6f, 150f));
			c.emblemGlow = MenuArt.At(col, "Halo", UISprites.Glow, new Color(1f, 1f, 1f, 0.25f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-70f, -92f), new Vector2(130f, 130f));
			c.emblem = MenuArt.At(col, "Emblema", ExpansionEmblems.Get(0), Color.white, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-70f, -92f), new Vector2(76f, 76f));
			c.role = T("Rol", "", 21, UIKit.Dim, -18f, 28f, 14, head: true, TextAnchor.MiddleLeft, 352f);
			c.name = T("Nombre", "", 54, UIKit.Ink, -48f, 62f, 30, head: true, TextAnchor.MiddleLeft, 250f);
			UIKit.AddShadow(c.name, 3f);
			c.title = T("Titulo", "", 22, UIKit.Ochre, -108f, 28f, 14, head: true, TextAnchor.MiddleLeft, 250f);
			c.origin = T("Origen", "", 17, UIKit.Dim, -138f, 24f, 12, head: false, TextAnchor.MiddleLeft, 352f);
			c.origin.fontStyle = FontStyle.Italic;
			UIKit.Rule(col, "Filete1", tl, tl, new Vector2(24f, -168f), 352f, new Color(1f, 1f, 1f, 0.12f));
			c.specialty = T("Especialidad", "", 20, UIKit.Ink, -176f, 28f, 13, head: true, TextAnchor.MiddleLeft, 352f);
			c.style = T("Estilo", "", 19, UIKit.Dim, -206f, 124f, 13, head: false, TextAnchor.UpperLeft, 352f);
			c.style.lineSpacing = 1.05f;
			UIKit.Rule(col, "Filete2", tl, tl, new Vector2(24f, -336f), 352f, new Color(1f, 1f, 1f, 0.12f));
			T("Atributos", "ATRIBUTOS", 17, UIKit.Ochre, -346f, 22f, 12, head: true, TextAnchor.MiddleLeft, 352f);
			c.nuts = new Image[StatNames.Length][];
			for (int s = 0; s < StatNames.Length; s++)
			{
				float y = -374f - (float)s * 32f;
				Text label = UIKit.Txt(col, "Dato" + s, StatNames[s], 20, UIKit.Dim, TextAnchor.MiddleLeft);
				UIKit.Place(label.rectTransform, tl, tl, new Vector2(24f, y), new Vector2(160f, 32f));
				UIKit.Fit(label, 13);
				c.nuts[s] = new Image[5];
				for (int k = 0; k < 5; k++)
				{
					c.nuts[s][k] = UIKit.Img(col, "Tuerca" + s + "_" + k, UIKit.Faint, UISprites.NutEmpty);
					UIKit.Place(c.nuts[s][k].rectTransform, tl, new Vector2(0f, 0.5f), new Vector2(192f + (float)k * 34f, y - 16f), new Vector2(24f, 24f));
				}
			}
			UIKit.Rule(col, "Filete3", tl, tl, new Vector2(24f, -540f), 352f, new Color(1f, 1f, 1f, 0.12f));
			T("TecTitulo", "ESPECIAL", 17, UIKit.Ochre, -550f, 22f, 12, head: true, TextAnchor.MiddleLeft, 352f);
			c.tecTitle = T("TecNombre", "", 24, UIKit.Ink, -572f, 30f, 15, head: true, TextAnchor.MiddleLeft, 352f);
			c.tecText = T("TecTexto", "", 17, UIKit.Dim, -602f, 60f, 12, head: false, TextAnchor.UpperLeft, 352f);
			UIKit.Rule(col, "Filete4", tl, tl, new Vector2(24f, -668f), 352f, new Color(1f, 1f, 1f, 0.12f));
			T("SuperTitulo", "SÚPER", 17, UIKit.Ochre, -678f, 22f, 12, head: true, TextAnchor.MiddleLeft, 352f);
			c.supName = T("SuperNombre", "", 26, UIKit.Ink, -700f, 34f, 15, head: true, TextAnchor.MiddleLeft, 352f);
			c.supText = T("SuperResumen", "", 17, UIKit.Dim, -734f, 70f, 12, head: false, TextAnchor.UpperLeft, 352f);
			c.veil = MenuArt.Fill(col, "Velo", UISprites.Chamfer, new Color(0.03f, 0.04f, 0.055f, 0f));
			c.role.rectTransform.SetAsLastSibling();
			return c;
			Text T(string name, string text, int size, Color color, float y, float hgt, int min, bool head, TextAnchor align, float width)
			{
				Text t = UIKit.Txt(col, name, text, size, color, align, head);
				UIKit.Place(t.rectTransform, tl, tl, new Vector2(24f, y), new Vector2(width, hgt));
				UIKit.Fit(t, min);
				return t;
			}
		}

		/// <summary>Rellena una ficha con el robot indicado.</summary>
		public void ShowCard(int i, RobotData rd, string role, bool dim)
		{
			Card c = cards[i];
			if (c == null)
			{
				return;
			}
			c.role.text = role ?? "";
			Color vc = c.veil.color;
			c.veil.color = new Color(vc.r, vc.g, vc.b, dim ? 0.42f : 0f);
			string id = (rd != null) ? rd.id : null;
			if (id == c.shownId)
			{
				return;
			}
			c.shownId = id;
			c.flash = 1f;
			if (rd == null)
			{
				c.name.text = "—";
				return;
			}
			Color acc = Accent(rd, (i == 1) ? ColJ2 : ColJ1);
			c.accent.color = acc;
			c.emblem.color = acc;
			c.emblemGlow.color = new Color(acc.r, acc.g, acc.b, 0.3f);
			c.name.text = (rd.nombre != null) ? rd.nombre.ToUpperInvariant() : rd.id;
			ExpansionRoster.Info info;
			bool has = ExpansionRoster.TryGet(rd.id, out info);
			c.emblem.sprite = ExpansionEmblems.Get(has ? info.emblema : 0);
			c.title.text = has ? info.titulo.ToUpperInvariant() : "";
			c.title.color = acc;
			c.origin.text = rd.origen ?? "";
			c.specialty.text = has ? ("<color=#" + UIKit.Hex(acc) + ">■</color>  " + info.especialidad) : "";
			c.style.text = rd.estilo ?? "";
			int[] vals = new int[5]
			{
				rd.potencia,
				rd.velocidad,
				has ? info.defensa : rd.resistencia,
				rd.alcanceUI,
				rd.resistencia
			};
			for (int s = 0; s < vals.Length; s++)
			{
				int v = Mathf.Clamp(vals[s], 1, 5);
				for (int k = 0; k < 5; k++)
				{
					bool on = k < v;
					c.nuts[s][k].sprite = on ? UISprites.Nut : UISprites.NutEmpty;
					c.nuts[s][k].color = on ? acc : UIKit.Faint;
				}
			}
			MoveData tec = rd.tecnica;
			c.tecTitle.text = (tec != null) ? tec.nombre : "";
			c.tecText.text = (tec != null) ? (tec.funcion ?? "") : "";
			SuperData sup = rd.super;
			c.supName.text = (sup != null) ? sup.nombre : "";
			c.supText.text = (sup != null) ? ((!string.IsNullOrEmpty(sup.resumen)) ? sup.resumen : sup.descripcion) : "";
		}

		/// <summary>Marca en la rejilla dónde está cada cursor.</summary>
		public void ShowCursors(int a, string tagA, bool readyA, int b, string tagB, bool readyB)
		{
			for (int i = 0; i < cells.Length; i++)
			{
				Cell c = cells[i];
				bool onA = i == a;
				bool onB = i == b;
				c.frameA.enabled = onA;
				c.frameB.enabled = onB;
				c.frameA.color = readyA ? new Color(0.6f, 0.86f, 0.38f, 1f) : ColJ1;
				c.frameB.color = readyB ? new Color(0.6f, 0.86f, 0.38f, 1f) : (string.Equals(tagB, "IA") || string.Equals(tagB, "MUÑECO") ? ColIA : ColJ2);
				string t = null;
				if (onA)
				{
					t = "<color=#E69A2A>" + tagA + "</color>";
				}
				if (onB)
				{
					string tb = string.Equals(tagB, "J2") ? ("<color=#66CCE0>" + tagB + "</color>") : ("<color=#C9C4B8>" + tagB + "</color>");
					t = (t == null) ? tb : (t + " · " + tb);
				}
				c.tag.text = t ?? "";
				c.back.color = (onA || onB) ? new Color(0.11f, 0.12f, 0.15f, 0.98f) : new Color(0.07f, 0.08f, 0.1f, 0.96f);
				c.emblem.color = (onA || onB) ? Color.Lerp(c.accent, Color.white, 0.25f) : new Color(c.accent.r * 0.75f, c.accent.g * 0.75f, c.accent.b * 0.75f, 1f);
				float s = (onA || onB) ? 1.06f : 1f;
				c.root.localScale = new Vector3(s, s, 1f);
			}
		}

		/// <summary>Índice de la celda bajo el ratón, o -1.</summary>
		public int CellAt(Vector2 screen, Camera cam)
		{
			for (int i = 0; i < cells.Length; i++)
			{
				if (cells[i].root != null && RectTransformUtility.RectangleContainsScreenPoint(cells[i].root, screen, cam))
				{
					return i;
				}
			}
			return -1;
		}

		/// <summary>Animación de las fichas (destello al cambiar de robot, pulso del emblema).</summary>
		public void Tick(float dt)
		{
			float t = Time.unscaledTime;
			for (int i = 0; i < 2; i++)
			{
				Card c = cards[i];
				if (c == null)
				{
					continue;
				}
				c.flash = Mathf.MoveTowards(c.flash, 0f, dt * 3f);
				float pulse = 1f + 0.04f * Mathf.Sin(t * 2.4f + (float)i) + 0.18f * c.flash;
				c.emblem.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
				Color g = c.emblemGlow.color;
				c.emblemGlow.color = new Color(g.r, g.g, g.b, 0.22f + 0.5f * c.flash + 0.06f * Mathf.Sin(t * 3f));
				c.name.rectTransform.anchoredPosition = new Vector2(24f + 14f * c.flash * c.flash, -48f);
			}
		}
	}
}
