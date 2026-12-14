using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class ResultsScreen : MonoBehaviour
	{
		private const float ShowDelay = 0.6f;

		private const float InputGuard = 0.35f;

		private const float FadeIn = 0.22f;

		private MatchSetup m;

		private CombatDirector director;

		private Canvas canvas;

		private CanvasGroup group;

		private RectTransform panel;

		private Text title;

		private Text score;

		private Text nameL;

		private Text nameR;

		private Text help;

		private MenuList list;

		private float shownAt;

		private bool locked;

		private bool leaving;

		private int helpIndex = -1;

		private Coroutine pending;

		private const float PanelW = 1180f;

		private const float ValueX = 380f;

		private const float ValueW = 220f;

		private const float NameW = 340f;

		private const float LabelW = 420f;

		private const float StatsTop = -214f;

		private const float StatRow = 44f;

		private static readonly string[] StatNames = new string[6] { "Daño causado", "Golpes que conectan", "Contragolpes", "Golpes bloqueados", "Golpes fallados", "Esquivas que evitan un golpe" };

		private readonly Text[] valuesL = new Text[6];

		private readonly Text[] valuesR = new Text[6];

		public bool IsOpen
		{
			get
			{
				if (canvas != null)
				{
					return canvas.gameObject.activeSelf;
				}
				return false;
			}
		}

		public string TitleText
		{
			get
			{
				if (!(title != null))
				{
					return "";
				}
				return title.text;
			}
		}

		public int TimesShown { get; private set; }

		public void Init(MatchSetup setup)
		{
			m = setup;
			director = m.Director;
			if (director != null)
			{
				director.MatchEnded += OnMatchEnded;
			}
			canvas = UIKit.MakeCanvas("Resultados", 30, base.transform);
			group = canvas.gameObject.AddComponent<CanvasGroup>();
			group.interactable = false;
			group.blocksRaycasts = false;
			UIKit.Fill(UIKit.Img(canvas.transform, "Oscuro", new Color(0f, 0f, 0f, 0.45f)).rectTransform);
			panel = UIKit.Plate(canvas.transform, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1180f, 790f), MenuArt.Fondo, UIKit.Ochre);
			MenuArt.Frame(panel, UIKit.Ochre, hazard: true, 118f);
			title = UIKit.Row(panel, "Titulo", "", 80, UIKit.Ink, TextAnchor.MiddleCenter, -24f, 96f, 60f, heading: true);
			UIKit.Fit(title, 44);
			UIKit.RuleH(panel, "FileteTitulo", -132f, 60f, new Color(UIKit.Ochre.r, UIKit.Ochre.g, UIKit.Ochre.b, 0.55f));
			nameL = Cell(panel, "NombreI", 34, UIKit.Ink, -380f, 340f, -146f, 54f, head: true);
			score = Cell(panel, "Marcador", 48, UIKit.Ochre, 0f, 300f, -142f, 60f, head: true);
			nameR = Cell(panel, "NombreD", 34, UIKit.Ink, 380f, 340f, -146f, 54f, head: true);
			for (int i = 0; i < StatNames.Length; i++)
			{
				float y = -214f - (float)i * 44f;
				if (i % 2 == 0)
				{
					UIKit.Place(UIKit.Img(panel, "Banda" + i, new Color(1f, 1f, 1f, 0.04f)).rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1060f, 44f));
				}
				Cell(panel, "Dato" + i, 24, UIKit.Dim, 0f, 420f, y, 44f, head: false).text = StatNames[i];
				valuesL[i] = Cell(panel, "ValorI" + i, 30, UIKit.Ink, -380f, 220f, y, 44f, head: true);
				valuesR[i] = Cell(panel, "ValorD" + i, 30, UIKit.Ink, 380f, 220f, y, 44f, head: true);
			}
			float num = -214f - (float)StatNames.Length * 44f;
			UIKit.RuleH(panel, "FileteTabla", num - 12f, 60f, new Color(1f, 1f, 1f, 0.12f));
			list = new MenuList(panel, 520f, 58f, 32);
			UIKit.Place(list.root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, num - 32f), list.root.sizeDelta);
			list.Add("Revancha", Rematch, "Mismos robots y misma arena: la partida vuelve a empezar.", Unlocked);
			list.Add("Cambiar robots", () =>
			{
				Leave("robots");
			}, "Vuelve a la elección de robot.", Unlocked);
			list.Add("Menú principal", () =>
			{
				Leave(null);
			}, "Vuelve al hangar.", Unlocked);
			help = UIKit.Txt(panel, "Ayuda", "", 22, UIKit.Dim, TextAnchor.MiddleCenter);
			UIKit.Place(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1060f, 40f));
			UIKit.Fit(help, 16);
			canvas.gameObject.SetActive(value: false);
		}

		private static Text Cell(Transform parent, string name, int size, Color c, float x, float w, float y, float h, bool head)
		{
			Text text = UIKit.Txt(parent, name, "", size, c, TextAnchor.MiddleCenter, head);
			UIKit.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(w, h));
			UIKit.Fit(text, Mathf.Max(14, size - 12));
			return text;
		}

		private void OnDestroy()
		{
			if ((object)director != null)
			{
				director.MatchEnded -= OnMatchEnded;
			}
		}

		private bool Unlocked()
		{
			if (!locked)
			{
				return !leaving;
			}
			return false;
		}

		private void OnMatchEnded(MatchResult r)
		{
			if (pending != null)
			{
				StopCoroutine(pending);
			}
			pending = StartCoroutine(ShowAfter(r, 0.6f));
		}

		private IEnumerator ShowAfter(MatchResult r, float delay)
		{
			yield return new WaitForSecondsRealtime(delay);
			pending = null;
			if (!(director != null) || director.Phase == RoundPhase.FinPartida)
			{
				Show(r);
			}
		}

		public void Show(MatchResult r)
		{
			Fighter[] fighters = m.Director.Fighters;
			bool flag = Session.Mode == MatchMode.VersusLocal;
			if (r.winner < 0)
			{
				title.text = "EMPATE";
			}
			else if (flag)
			{
				title.text = "GANA J" + (r.winner + 1) + " · " + fighters[r.winner].data.nombre.ToUpperInvariant();
			}
			else
			{
				title.text = ((r.winner == 0) ? "VICTORIA" : "DERROTA");
			}
			title.color = (((r.winner == 0) | flag) ? UIKit.Ink : UIKit.Danger);
			AudioHub.I.PlayStinger((r.winner == 0 || (flag && r.winner >= 0)) ? "Musica_Victoria" : "Musica_Derrota", 0.9f);
			score.text = r.winsP1 + "  –  " + r.winsP2;
			nameL.text = "J1 · " + fighters[0].data.nombre.ToUpperInvariant();
			nameR.text = (flag ? "J2 · " : "IA · ") + fighters[1].data.nombre.ToUpperInvariant();
			FillStats(valuesL, r.statsP1);
			FillStats(valuesR, r.statsP2);
			canvas.gameObject.SetActive(value: true);
			leaving = false;
			locked = false;
			list.index = 0;
			list.slot = -1;
			list.active = true;
			list.MarkOpened();
			list.Refresh();
			helpIndex = -1;
			group.alpha = 0f;
			panel.localScale = new Vector3(0.96f, 0.96f, 1f);
			shownAt = Time.unscaledTime;
			TimesShown++;
			AudioHub.I.Play2D(((r.winner == 0) | flag) ? "UI_Victoria" : "UI_Volver", 0.9f);
		}

		private static void FillStats(Text[] cells, FighterStats s)
		{
			cells[0].text = s.damageDealt.ToString();
			cells[1].text = s.hits.ToString();
			cells[2].text = s.counters.ToString();
			cells[3].text = s.blocks.ToString();
			cells[4].text = s.whiffs.ToString();
			cells[5].text = s.dodges.ToString();
		}

		public void Hide()
		{
			if (pending != null)
			{
				StopCoroutine(pending);
				pending = null;
			}
			locked = false;
			if (canvas != null)
			{
				canvas.gameObject.SetActive(value: false);
			}
		}

		private void Rematch()
		{
			if (!leaving)
			{
				m.Rematch();
			}
		}

		private void Leave(string screen)
		{
			if (!leaving)
			{
				leaving = true;
				GameRoot.LoadMenu(screen);
			}
		}

		private void Update()
		{
			if (IsOpen)
			{
				float num = Time.unscaledTime - shownAt;
				float num2 = Mathf.Clamp01(num / 0.22f);
				float num3 = 1f - (1f - num2) * (1f - num2);
				if (group.alpha != num3)
				{
					group.alpha = num3;
				}
				float num4 = Mathf.Lerp(0.96f, 1f, num3);
				if (panel.localScale.x != num4)
				{
					panel.localScale = new Vector3(num4, num4, 1f);
				}
				if (list.index != helpIndex)
				{
					helpIndex = list.index;
					MenuList.Item selected = list.Selected;
					help.text = ((selected != null && selected.help != null) ? selected.help : "");
				}
				if (leaving || SceneLoader.Busy)
				{
					list.Refresh();
				}
				else if (num < 0.35f)
				{
					locked = true;
					list.Tick();
					locked = false;
					list.Refresh();
				}
				else
				{
					locked = false;
					list.Tick();
				}
			}
		}
	}
}
