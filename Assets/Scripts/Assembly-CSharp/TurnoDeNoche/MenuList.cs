using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class MenuList
	{
		public sealed class Item
		{
			public string label;

			public Func<string> value;

			public Action accept;

			public Action<int> adjust;

			public Func<bool> enabled;

			public string help;

			public bool silent;

			public RectTransform rt;

			public Text text;

			public Text valueText;

			public Image bg;

			public Image mark;

			internal string shownValue;

			internal bool shownArrows;

			internal Image fill;

			internal Image glint;

			internal Image frame;

			internal Image chevron;

			internal Image iconBox;

			internal Image icon;

			internal Text number;

			internal float t;

			internal float textX;

			internal float shownT = -1f;

			internal float shownX = float.NaN;

			internal bool shownSel;

			internal bool shownEnabled;

			public bool IsEnabled
			{
				get
				{
					if (enabled != null)
					{
						return enabled();
					}
					return true;
				}
			}
		}

		public readonly List<Item> items = new List<Item>();

		public RectTransform root;

		public int index;

		public int slot = -1;

		public Action back;

		public bool silentBack;

		public Action<Item> changed;

		public float rowHeight = 58f;

		public float width = 620f;

		public int fontSize = 34;

		public bool active = true;

		public Color accent = UIKit.Ochre;

		public bool mouse = true;

		public float valueColumn = -1f;

		public Color valueIdle = UIKit.Dim;

		public bool numbered;

		public bool intro;

		public float slide = -1f;

		private float openedTime = -10f;

		private int openedFrame = -1;

		private Vector2 lastMouse;

		private bool valuesDirty = true;

		private int valuesFrame = -1000;

		private static readonly Color IdleBody = new Color(0.15f, 0.175f, 0.21f, 0.9f);

		private static readonly Color IdleEdge = new Color(0.62f, 0.72f, 0.84f, 0.24f);

		private static readonly Color IdleMark = new Color(0.42f, 0.5f, 0.6f, 0.75f);

		public Item Selected
		{
			get
			{
				if (index < 0 || index >= items.Count)
				{
					return null;
				}
				return items[index];
			}
		}

		public MenuList(RectTransform parent, float width, float rowHeight = 58f, int fontSize = 34)
		{
			this.width = width;
			this.rowHeight = rowHeight;
			this.fontSize = fontSize;
			root = UIKit.Rect(parent, "Lista", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(width, 10f));
		}

		public Item Add(string label, Action accept, string help = null, Func<bool> enabled = null)
		{
			Item item = new Item
			{
				label = label,
				accept = accept,
				help = help,
				enabled = enabled
			};
			Build(item);
			return item;
		}

		public Item AddValue(string label, Func<string> value, Action<int> adjust, string help = null)
		{
			Item item = new Item
			{
				label = label,
				value = value,
				adjust = adjust,
				help = help
			};
			item.accept = () =>
			{
				adjust?.Invoke(1);
			};
			Build(item);
			return item;
		}

		public Item AddAction(string label, Func<string> value, Action accept, string help = null)
		{
			Item item = new Item
			{
				label = label,
				value = value,
				accept = accept,
				help = help
			};
			Build(item);
			return item;
		}

		private void Build(Item it)
		{
			int count = items.Count;
			it.rt = UIKit.Rect(root, "Opcion" + count, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, (float)(-count) * rowHeight), new Vector2(width, rowHeight - 6f));
			it.bg = UIKit.Img(it.rt, IdleBody, MenuArt.Button, Image.Type.Sliced);
			it.fill = UIKit.Img(it.rt, "Relleno", Color.clear, UISprites.FadeRight);
			it.glint = UIKit.Img(it.rt, "Destello", Color.clear, UISprites.Glow);
			it.glint.enabled = false;
			it.frame = MenuArt.Fill(it.rt, "Filo", UISprites.ChamferLine, IdleEdge);
			it.mark = UIKit.Img(it.rt, "Marca", accent);
			it.text = UIKit.Txt(it.rt, "Texto", it.label, fontSize, UIKit.Ink, TextAnchor.MiddleLeft, heading: true);
			UIKit.AddShadow(it.text, 2f, 0.65f);
			if (it.value != null)
			{
				it.valueText = UIKit.Txt(it.rt, "Valor", "", fontSize - 4, UIKit.Ochre, TextAnchor.MiddleRight, heading: true);
			}
			else
			{
				it.chevron = UIKit.Img(it.rt, "Flecha", Color.white, UISprites.Arrow);
				it.chevron.enabled = false;
				if (numbered)
				{
					it.number = UIKit.Txt(it.rt, "Indice", (count + 1).ToString("00"), 20, UIKit.Faint, TextAnchor.MiddleRight, heading: true);
				}
			}
			LayoutItem(it, count, rowHeight, fontSize);
			items.Add(it);
			root.sizeDelta = new Vector2(width, (float)items.Count * rowHeight);
			valuesDirty = true;
		}

		private void LayoutItem(Item it, int i, float h, int fs)
		{
			it.rt.anchoredPosition = new Vector2(0f, (float)(-i) * h);
			it.rt.sizeDelta = new Vector2(width, h - Mathf.Clamp(h * 0.1f, 4f, 7f));
			float y = it.rt.sizeDelta.y;
			it.shownT = -1f;
			it.shownX = float.NaN;
			float pixelsPerUnitMultiplier = ((y < 44f) ? 2f : 1f);
			it.bg.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
			it.frame.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
			Vector2 vector = new Vector2(0f, 0.5f);
			Vector2 vector2 = new Vector2(1f, 0.5f);
			UIKit.Place(it.fill.rectTransform, vector, vector, new Vector2(2f, 0f), new Vector2(0f, y - 6f));
			UIKit.Place(it.glint.rectTransform, vector, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, y - 4f));
			UIKit.Place(it.mark.rectTransform, vector, vector, Vector2.zero, new Vector2(6f, Mathf.Max(8f, y - 12f)));
			if (it.iconBox != null)
			{
				UIKit.Place(it.iconBox.rectTransform, vector, vector, new Vector2(6f, 0f), new Vector2(y - 8f, y - 10f));
				UIKit.Place(it.icon.rectTransform, vector, new Vector2(0.5f, 0.5f), new Vector2(6f + (y - 8f) * 0.5f, 0f), new Vector2(y * 0.6f, y * 0.6f));
			}
			if (it.chevron != null)
			{
				UIKit.Place(it.chevron.rectTransform, vector2, new Vector2(0.5f, 0.5f), new Vector2(-22f, 0f), new Vector2(y * 0.34f, y * 0.38f));
			}
			if (it.number != null)
			{
				UIKit.Place(it.number.rectTransform, vector2, vector2, new Vector2(-18f, 0f), new Vector2(40f, y));
			}
			float num = ((it.iconBox != null) ? (y + 18f) : 26f);
			float num2 = ((it.valueText == null) ? 48f : 20f);
			bool flag = valueColumn >= 0f;
			float num3 = ((it.valueText == null) ? (width - num - num2) : (flag ? (valueColumn - num - 16f) : (width * 0.56f - num)));
			it.textX = num;
			it.text.fontSize = fs;
			UIKit.Place(it.text.rectTransform, vector, vector, new Vector2(num, 0f), new Vector2(num3, y));
			UIKit.Fit(it.text, Mathf.Max(14, fs - 10));
			if (!(it.valueText == null))
			{
				it.valueText.fontSize = (flag ? fs : Mathf.Max(14, fs - 4));
				if (flag)
				{
					it.valueText.alignment = TextAnchor.MiddleLeft;
					UIKit.Place(it.valueText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(valueColumn, 0f), new Vector2(width - valueColumn - 20f, y));
				}
				else
				{
					it.valueText.alignment = TextAnchor.MiddleRight;
					UIKit.Place(it.valueText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(width - num - num3 - 16f - 20f, y));
				}
				UIKit.Fit(it.valueText, Mathf.Max(13, fs - 12));
			}
		}

		public void SetIcon(Item it, Sprite sprite)
		{
			if (it != null && !(sprite == null))
			{
				if (it.iconBox == null)
				{
					it.iconBox = UIKit.Img(it.rt, "Casilla", Color.black, MenuArt.Button, Image.Type.Sliced);
					it.iconBox.pixelsPerUnitMultiplier = 2f;
					it.icon = UIKit.Img(it.rt, "Icono", accent, sprite);
					it.icon.preserveAspect = true;
					it.iconBox.rectTransform.SetSiblingIndex(it.frame.rectTransform.GetSiblingIndex());
					it.icon.rectTransform.SetSiblingIndex(it.iconBox.rectTransform.GetSiblingIndex() + 1);
				}
				it.icon.sprite = sprite;
				LayoutItem(it, items.IndexOf(it), rowHeight, fontSize);
			}
		}

		public void Relayout(float h, int fs)
		{
			rowHeight = h;
			fontSize = fs;
			for (int i = 0; i < items.Count; i++)
			{
				LayoutItem(items[i], i, h, fs);
			}
			root.sizeDelta = new Vector2(width, (float)items.Count * h);
		}

		public void Clear()
		{
			foreach (Item item in items)
			{
				UnityEngine.Object.Destroy(item.rt.gameObject);
			}
			items.Clear();
			index = 0;
		}

		public void MarkOpened()
		{
			openedFrame = Time.frameCount;
			openedTime = Time.unscaledTime;
			Mouse current = Mouse.current;
			if (current != null)
			{
				lastMouse = current.position.ReadValue();
			}
			valuesDirty = true;
		}

		public void MarkDirty()
		{
			valuesDirty = true;
		}

		private bool Pressed(string action)
		{
			if (slot >= 0)
			{
				return InputHub.I.WasPressed(slot, action);
			}
			if (!InputHub.I.WasPressed(0, action))
			{
				return InputHub.I.WasPressed(1, action);
			}
			return true;
		}

		private Vector2Int Nav()
		{
			if (slot >= 0)
			{
				return InputHub.I.NavStep(slot);
			}
			Vector2Int vector2Int = InputHub.I.NavStep(0);
			Vector2Int result = InputHub.I.NavStep(1);
			if (!(vector2Int != Vector2Int.zero))
			{
				return result;
			}
			return vector2Int;
		}

		public bool Tick()
		{
			Refresh();
			if (!active || items.Count == 0 || Time.frameCount == openedFrame)
			{
				return false;
			}
			bool result = false;
			Vector2Int vector2Int = Nav();
			if (vector2Int.y != 0)
			{
				Move(-vector2Int.y);
				result = true;
			}
			else if (vector2Int.x != 0 && Selected != null && Selected.adjust != null && Selected.IsEnabled)
			{
				Selected.adjust(vector2Int.x);
				AudioHub.I.Play2D("UI_Mover", 0.6f, (vector2Int.x > 0) ? 1.08f : 0.94f);
				valuesDirty = true;
				changed?.Invoke(Selected);
				result = true;
			}
			Mouse current = Mouse.current;
			if (mouse && current != null && slot <= 0)
			{
				Vector2 vector = current.position.ReadValue();
				bool flag = (vector - lastMouse).sqrMagnitude > 1f;
				lastMouse = vector;
				for (int i = 0; i < items.Count; i++)
				{
					if (RectTransformUtility.RectangleContainsScreenPoint(items[i].rt, vector, null))
					{
						if (flag && index != i && items[i].IsEnabled)
						{
							index = i;
							AudioHub.I.Play2D("UI_Mover", 0.4f);
							valuesDirty = true;
							changed?.Invoke(Selected);
						}
						if (current.leftButton.wasPressedThisFrame && items[i].IsEnabled)
						{
							index = i;
							Accept();
							return true;
						}
						if (current.rightButton.wasPressedThisFrame && items[i].adjust != null && items[i].IsEnabled)
						{
							index = i;
							items[i].adjust(-1);
							AudioHub.I.Play2D("UI_Mover", 0.6f, 0.94f);
							valuesDirty = true;
							changed?.Invoke(Selected);
							return true;
						}
					}
				}
			}
			if (Pressed("Aceptar"))
			{
				Accept();
				return true;
			}
			if (Pressed("Volver") && back != null)
			{
				if (!silentBack)
				{
					AudioHub.I.Play2D("UI_Volver", 0.8f);
				}
				back();
				return true;
			}
			return result;
		}

		private void Accept()
		{
			Item selected = Selected;
			if (selected != null && selected.IsEnabled)
			{
				if (!selected.silent)
				{
					AudioHub.I.Play2D("UI_Aceptar", 0.85f);
				}
				valuesDirty = true;
				selected.accept?.Invoke();
				changed?.Invoke(selected);
			}
		}

		public void Move(int dir)
		{
			if (items.Count == 0)
			{
				return;
			}
			int num = index;
			for (int i = 0; i < items.Count; i++)
			{
				index = (index + dir + items.Count) % items.Count;
				if (items[index].IsEnabled)
				{
					break;
				}
			}
			if (index != num)
			{
				AudioHub.I.Play2D("UI_Mover", 0.55f);
				valuesDirty = true;
				changed?.Invoke(Selected);
			}
		}

		public static void Skin(RectTransform row)
		{
			UIKit.Img(row, IdleBody, MenuArt.Button, Image.Type.Sliced).pixelsPerUnitMultiplier = 2f;
			MenuArt.Fill(row, "Filo", UISprites.ChamferLine, IdleEdge).pixelsPerUnitMultiplier = 2f;
			Vector2 vector = new Vector2(0f, 0.5f);
			MenuArt.At(row, "Marca", UISprites.Solid, IdleMark, vector, vector, Vector2.zero, new Vector2(6f, Mathf.Max(8f, row.sizeDelta.y - 12f)));
		}

		private void Paint(Item it, float e, bool sel, bool en)
		{
			Color b = Color.Lerp(Color.black, accent, 0.74f);
			b.a = 0.97f;
			Color b2 = Color.Lerp(accent, Color.white, 0.45f);
			it.bg.color = Color.Lerp(IdleBody, b, e);
			it.frame.color = Color.Lerp(IdleEdge, new Color(b2.r, b2.g, b2.b, 1f), e);
			it.fill.color = new Color(b2.r, b2.g, b2.b, 0.34f * e);
			it.fill.rectTransform.sizeDelta = new Vector2((width - 4f) * 0.72f * e, it.fill.rectTransform.sizeDelta.y);
			it.mark.color = Color.Lerp(IdleMark, b2, e);
			it.mark.rectTransform.sizeDelta = new Vector2(6f + 3f * e, it.mark.rectTransform.sizeDelta.y);
			it.text.color = ((!en) ? UIKit.Faint : Color.Lerp(UIKit.Ink, Color.white, e));
			float num = ((valueColumn >= 0f) ? 5f : 12f) * e;
			it.text.rectTransform.anchoredPosition = new Vector2(it.textX + num, 0f);
			if (it.chevron != null)
			{
				it.chevron.enabled = sel;
				it.chevron.color = Color.white;
			}
			if (it.number != null)
			{
				it.number.enabled = !sel;
				it.number.color = UIKit.Faint;
			}
			if (it.iconBox != null)
			{
				it.iconBox.color = Color.Lerp(new Color(0.03f, 0.04f, 0.055f, 0.92f), b2, e);
				it.icon.color = ((!en) ? UIKit.Faint : Color.Lerp(accent, new Color(0.08f, 0.06f, 0.03f), e));
			}
		}

		public void Refresh()
		{
			bool flag = valuesDirty || Time.frameCount - valuesFrame >= 15;
			if (flag)
			{
				valuesDirty = false;
				valuesFrame = Time.frameCount;
			}
			float unscaledTime = Time.unscaledTime;
			float maxDelta = Mathf.Min(Time.unscaledDeltaTime, 0.05f) / 0.13f;
			float num = ((slide >= 0f) ? slide : ((rowHeight >= 50f) ? 10f : 0f));
			for (int i = 0; i < items.Count; i++)
			{
				Item item = items[i];
				bool flag2 = i == index && active;
				bool isEnabled = item.IsEnabled;
				item.t = Mathf.MoveTowards(item.t, flag2 ? 1f : 0f, maxDelta);
				float num2 = item.t * (2f - item.t);
				if (num2 != item.shownT || flag2 != item.shownSel || isEnabled != item.shownEnabled)
				{
					if (!flag2 && item.shownSel)
					{
						item.frame.canvasRenderer.SetAlpha(1f);
						item.glint.enabled = false;
					}
					item.shownT = num2;
					item.shownSel = flag2;
					item.shownEnabled = isEnabled;
					Paint(item, num2, flag2, isEnabled);
				}
				float num3 = num * num2;
				if (intro)
				{
					float num4 = Mathf.Clamp01((unscaledTime - openedTime - (float)i * 0.05f) / 0.3f);
					num3 -= (1f - num4) * (1f - num4) * 90f;
				}
				if (num3 != item.shownX)
				{
					item.shownX = num3;
					item.rt.anchoredPosition = new Vector2(num3, item.rt.anchoredPosition.y);
				}
				if (flag2)
				{
					item.frame.canvasRenderer.SetAlpha(0.72f + 0.28f * Mathf.Sin(unscaledTime * 4.2f));
					float num5 = Mathf.Repeat(unscaledTime, 2.6f) / 0.75f;
					bool flag3 = num5 < 1f;
					if (item.glint.enabled != flag3)
					{
						item.glint.enabled = flag3;
					}
					if (flag3)
					{
						item.glint.color = new Color(1f, 0.95f, 0.82f, 0.38f * Mathf.Sin(num5 * MathF.PI));
						item.glint.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(85f, width - 85f, num5), 0f);
					}
					if (item.chevron != null)
					{
						item.chevron.rectTransform.anchoredPosition = new Vector2(-22f + Mathf.Sin(unscaledTime * 5f) * 3f, 0f);
					}
				}
				if (!(item.valueText != null))
				{
					continue;
				}
				bool flag4 = flag2 && item.adjust != null;
				if (flag || flag4 != item.shownArrows)
				{
					string text = ((item.value != null) ? (item.value() ?? "") : "");
					if (text != item.shownValue || flag4 != item.shownArrows || item.valueText.text.Length == 0)
					{
						item.shownValue = text;
						item.shownArrows = flag4;
						item.valueText.text = (flag4 ? ("‹  " + text + "  ›") : text);
					}
				}
				item.valueText.color = ((!isEnabled) ? UIKit.Faint : (flag2 ? Color.white : valueIdle));
			}
		}
	}
}
