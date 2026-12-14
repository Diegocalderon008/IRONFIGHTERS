using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class Hud : MonoBehaviour
	{
		private sealed class Side
		{
			public int slot;

			public bool left;

			public Color accent;

			public RectTransform root;

			public RectTransform body;

			public HudBar hp;

			public HudBar ghost;

			public HudBar hpFlash;

			public Image hpRim;

			public Text critical;

			public float ghostValue = 1f;

			public float ghostTimer;

			public float shownHp = 1f;

			public float lastHp = 1f;

			public float flash;

			public float heavy;

			public float shake;

			public bool ghostOn;

			public bool shaking;

			public bool critOn;

			public HudBar en;

			public HudBar enGhost;

			public Image bolt;

			public float enShown = 1f;

			public float enTrail = 1f;

			public bool hasSuper;

			public HudBar supFill;

			public HudBar supCharge;

			public HudBar supShine;

			public RectTransform supTip;

			public RectTransform supShineRt;

			public RectTransform supRimRt;

			public RectTransform keyChip;

			public Image supGlow;

			public Image supRim;

			public Image supTipImg;

			public Text supLabel;

			public Text keyText;

			public float supShown;

			public float supLastTarget;

			public float supFlash;

			public float supGain;

			public float readyTime;

			public float keyRefresh;

			public float lastSound = -10f;

			public float tipX = -1f;

			public float shineX = -9999f;

			public float readyWidth = 124f;

			public int shownPct = -1;

			public bool ready;

			public bool human;

			public bool pendingSound;

			public string scheme;

			public string keyLabel;

			public Image[] lamps;

			public Image[] lampGlows;

			public int shownWins = -1;

			public int popFrom;

			public float winPop = -1f;

			public RectTransform readouts;

			public CanvasGroup readoutsGroup;

			public readonly List<ReadoutLine> items = new List<ReadoutLine>();

			public readonly Stack<ReadoutLine> pool = new Stack<ReadoutLine>();

			public GameObject combo;

			public CanvasGroup comboGroup;

			public RectTransform comboRt;

			public Text comboCount;

			public Text comboDamageText;

			public int comboHits;

			public int comboDamage;

			public float comboAge;

			public float comboIdle;
		}

		private sealed class ReadoutLine
		{
			public RectTransform rt;

			public RectTransform textRt;

			public RectTransform barRt;

			public CanvasGroup group;

			public HudBar plate;

			public HudBar stripe;

			public Image bar;

			public Text text;

			public Color color;

			public float age;

			public float life;

			public float height;

			public float width;

			public float y;

			public bool emphasis;
		}

		private const float SideMargin = 28f;

		private const float SideTop = 16f;

		private const float SupLabelX = 590f;

		private const float ToastX = 44f;

		private const float ToastY = 154f;

		private const float ToastGap = 6f;

		private const float ComboX = 604f;

		private const float ComboY = 152f;

		private const float ComboW = 150f;

		private const float ComboH = 60f;

		private const float CenterTop = 8f;

		private const float StripY = 110f;

		private const float AnnounceY = 132f;

		private const float AnnounceH = 128f;

		private const float HintW = 1640f;

		private const float TrainingHintW = 820f;

		private const float GhostHold = 0.45f;

		private const float HeavyLoss = 0.07f;

		private const float CriticalHp = 0.25f;

		private const string SupReadyText = "SÚPER LISTO";

		private const float LetterboxFrac = 0.08f;

		private const float LetterboxTime = 0.15f;

		private const float SuperNameLife = 1.2f;

		private const float HudFadeRate = 2f;

		private const int MaxReadouts = 3;

		private const float ComboLinger = 1.1f;

		private static readonly Color GhostWhite = new Color(1f, 0.97f, 0.9f, 1f);

		private static readonly Color GhostHot = new Color(0.93f, 0.12f, 0.1f, 1f);

		private static readonly Color GhostCritical = new Color(1f, 0.9f, 0.7f, 1f);

		private static readonly Color SupIdleColor = new Color(0.82f, 0.84f, 0.88f, 1f);

		private static readonly Color EnergyTone = new Color(0.84f, 0.69f, 0.24f, 1f);

		private static readonly Color EnLabelColor = new Color(0.84f, 0.81f, 0.75f, 1f);

		private static readonly Color ToastBack = new Color(0.035f, 0.042f, 0.058f, 0.86f);

		private static readonly Color DarkInk = new Color(0.04f, 0.045f, 0.055f, 1f);

		private static string[] digits;

		private static readonly string[] superPct = new string[101];

		private CombatDirector d;

		private bool training;

		private readonly Side[] sides = new Side[2];

		private readonly Fighter[] subscribed = new Fighter[2];

		private Canvas canvas;

		private CanvasGroup hudGroup;

		private Text clock;

		private Text roundLabel;

		private RectTransform clockRt;

		private RectTransform roundRt;

		private Image clockRim;

		private float clockPop = 10f;

		private float roundPop = 10f;

		private bool clockWarn;

		private int shownSecs = -2;

		private int shownRound = -2;

		private RectTransform announceRoot;

		private CanvasGroup announceGroup;

		private Text announce;

		private Text announceSub;

		private Image announceBand;

		private Image lineUp;

		private Image lineDown;

		private Image hazardUp;

		private Image hazardDown;

		private float announceTime;

		private float announceLife;

		private Text hints;

		private Text fps;

		private HudBar hintPlate;

		private HudBar hintMarkL;

		private HudBar hintMarkR;

		private string shownHintText = "";

		private float fpsAccum;

		private int fpsFrames;

		private float fpsTimer;

		private int shownFps = -1;

		private int shownMs = -1;

		private bool visible = true;

		private bool snapSuper = true;

		private Canvas cineCanvas;

		private RectTransform barTop;

		private RectTransform barBottom;

		private RectTransform cineName;

		private Image lineTop;

		private Image lineBottom;

		private Image nameLine;

		private Text nameText;

		private Color cineAccent = UIKit.Ochre;

		private bool cineOn;

		private bool cineShown;

		private float cineK;

		private float cineAge;

		private float nameAge = -1f;

		private float nameSlide = -1f;

		private float appliedK = -1f;

		public static Hud Current { get; private set; }

		private float NameY => (0f - UIKit.CanvasSize(cineCanvas).y) * 0.08f * 0.5f;

		public Canvas Canvas => canvas;

		public bool CinematicActive
		{
			get
			{
				if (!cineOn)
				{
					return cineK > 0f;
				}
				return true;
			}
		}

		public void Init(CombatDirector director, string tagP1, string tagP2)
		{
			Current = this;
			d = director;
			training = d.Mode == MatchMode.Entrenamiento;
			if (digits == null)
			{
				digits = new string[100];
				for (int i = 0; i < 100; i++)
				{
					digits[i] = i.ToString("00");
				}
			}
			HudArt.Ensure();
			canvas = UIKit.MakeCanvas("HUD", 10, base.transform);
			hudGroup = canvas.gameObject.AddComponent<CanvasGroup>();
			hudGroup.interactable = false;
			hudGroup.blocksRaycasts = false;
			Transform root = canvas.transform;
			sides[0] = BuildSide(root, 0, d.Fighters[0], tagP1);
			sides[1] = BuildSide(root, 1, d.Fighters[1], tagP2);
			BuildCenter(root);
			BuildAnnounce(root);
			BuildFooter(root);
			BuildCinema();
			for (int j = 0; j < 2; j++)
			{
				Fighter fighter = d.Fighters[j];
				if (!(fighter == null))
				{
					fighter.SuperFilled += OnSuperFilled;
					subscribed[j] = fighter;
				}
			}
			d.SuperSequenceStarted += OnSuperSequenceStarted;
			d.SuperSequenceEnded += OnSuperSequenceEnded;
			d.PhaseChanged += OnPhaseChanged;
			d.HitResolved += OnHitResolved;
		}

		private void OnDestroy()
		{
			if (Current == this)
			{
				Current = null;
			}
			for (int i = 0; i < 2; i++)
			{
				if ((object)subscribed[i] != null)
				{
					subscribed[i].SuperFilled -= OnSuperFilled;
				}
				subscribed[i] = null;
			}
			if ((object)d != null)
			{
				d.SuperSequenceStarted -= OnSuperSequenceStarted;
				d.SuperSequenceEnded -= OnSuperSequenceEnded;
				d.PhaseChanged -= OnPhaseChanged;
				d.HitResolved -= OnHitResolved;
			}
		}

		private static void PlaceSide(RectTransform rt, bool left, float x, float y, float w, float h)
		{
			Vector2 anchor = new Vector2(left ? 0f : 1f, 1f);
			float num = x + w * 0.5f;
			UIKit.Place(rt, anchor, new Vector2(0.5f, 0.5f), new Vector2(left ? num : (0f - num), 0f - (y + h * 0.5f)), new Vector2(w, h));
		}

		private static Image Art(Transform parent, string name, Sprite sprite, Color color, bool left, float x, float y, float w, float h)
		{
			Image image = UIKit.Img(parent, name, color, sprite);
			PlaceSide(image.rectTransform, left, x, y, w, h);
			if (!left)
			{
				image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
			}
			return image;
		}

		private static HudBar Bar(Transform parent, string name, Color color, bool left, float x, float y, float w, float h, bool bevel = true, int segments = 1, float gap = 0f, float partialDim = 1f)
		{
			float num = h * 0.5f;
			HudBar hudBar = HudBar.Create(parent, name, color, num, !left, bevel, segments, gap, partialDim);
			PlaceSide(hudBar.rectTransform, left, x, y, w + num, h);
			return hudBar;
		}

		private static Text Label(Transform parent, string name, string text, int size, Color color, bool left, float x, float y, float w, float h, bool alignOuter = true)
		{
			bool flag = left == alignOuter;
			Text text2 = UIKit.Txt(parent, name, text, size, color, flag ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, heading: true);
			PlaceSide(text2.rectTransform, left, x, y, w, h);
			return text2;
		}

		private Side BuildSide(Transform root, int slot, Fighter f, string tag)
		{
			bool flag = slot == 0;
			Side side = new Side
			{
				slot = slot,
				left = flag,
				accent = f.data.colorAcento
			};
			Vector2 vector = (flag ? new Vector2(0f, 1f) : new Vector2(1f, 1f));
			float num = (flag ? 1f : (-1f));
			side.root = UIKit.Rect(root, flag ? "J1" : "J2", vector, vector, new Vector2(28f * num, -16f), new Vector2(838f, 240f));
			side.root.gameObject.AddComponent<Canvas>();
			side.body = UIKit.Stretch(side.root, "Cuerpo");
			RectTransform body = side.body;
			side.hasSuper = f.HasSuper;
			float num2 = 553f;
			side.supGlow = UIKit.Img(body, "BrilloSuper", Transparent(side.accent), UISprites.Glow);
			PlaceSide(side.supGlow.rectTransform, flag, -34f, 70f, num2 + 120f, 78f);
			Art(body, "Chapa", HudArt.Plate, Color.white, flag, -10f, -10f, 858f, 166f);
			Bar(body, "EtiquetaBorde", DarkInk, flag, 5f, 6f, 60f, 32f, bevel: false);
			Bar(body, "Etiqueta", side.accent, flag, 8f, 8f, 54f, 28f);
			PlaceSide(UIKit.Txt(body, "EtiquetaTexto", tag, 24, DarkInk, TextAnchor.MiddleCenter, heading: true).rectTransform, flag, 8f, 7f, 68f, 30f);
			UIKit.AddShadow(Label(body, "Nombre", f.data.nombre.ToUpperInvariant(), 36, UIKit.Ink, flag, 86f, 1f, 316f, 40f));
			Bar(body, "FiloNombre", side.accent, flag, 23f, 39f, 372f, 3f, bevel: false);
			side.critical = Label(body, "Critico", "CRÍTICO", 24, UIKit.Danger, flag, 490f, 11f, 170f, 30f);
			UIKit.AddShadow(side.critical, 2f, 0.9f);
			side.critical.enabled = false;
			side.ghost = Bar(body, "Rastro", GhostWhite, flag, 10f, 49f, 798f, 36f, bevel: false);
			side.hp = Bar(body, "Vida", side.accent, flag, 10f, 49f, 798f, 36f);
			side.hpFlash = Bar(body, "Destello", new Color(1f, 1f, 1f, 0f), flag, 10f, 49f, 798f, 36f, bevel: false);
			Art(body, "MarcasVida", HudArt.HealthOverlay, Color.white, flag, 10f, 49f, 816f, 36f);
			side.hpRim = Art(body, "AlarmaVida", HudArt.HealthRim, Transparent(UIKit.Danger), flag, -10f, 32f, 857f, 70f);
			side.hpRim.enabled = false;
			BuildSuper(side, num2);
			side.enGhost = Bar(body, "EnergiaGastada", new Color(1f, 1f, 1f, 0.4f), flag, 48f, 130f, 396f, 10f, bevel: false, 10, 3f);
			side.en = Bar(body, "Energia", EnergyTone, flag, 48f, 130f, 396f, 10f, bevel: true, 10, 3f, 0.7f);
			side.bolt = UIKit.Img(body, "Rayo", EnergyTone, UISprites.Bolt);
			PlaceSide(side.bolt.rectTransform, flag, 20f, 124f, 24f, 24f);
			UIKit.AddShadow(Label(body, "EnergiaRotulo", "ENERGÍA", 18, EnLabelColor, flag, 464f, 125f, 110f, 20f), 1.5f, 0.9f);
			side.readouts = UIKit.Rect(side.root, "Avisos", vector, vector, new Vector2(44f * num, -154f), new Vector2(540f, 150f));
			side.readouts.gameObject.AddComponent<Canvas>();
			side.readoutsGroup = side.readouts.gameObject.AddComponent<CanvasGroup>();
			side.readoutsGroup.interactable = false;
			side.readoutsGroup.blocksRaycasts = false;
			for (int i = 0; i < 3; i++)
			{
				side.pool.Push(NewReadout(side));
			}
			BuildCombo(side);
			return side;
		}

		private void BuildSuper(Side s, float supBox)
		{
			bool left = s.left;
			RectTransform body = s.body;
			s.supCharge = Bar(body, "SuperCarga", new Color(s.accent.r, s.accent.g, s.accent.b, 0.36f), left, 33.5f, 99f, 528f, 20f, bevel: false, 4, 6f);
			s.supFill = Bar(body, "SuperRelleno", s.accent, left, 33.5f, 99f, 528f, 20f, bevel: true, 4, 6f, 0.95f);
			s.supFill.AlongFrom = 1f;
			s.supCharge.Amount = 0f;
			s.supFill.Amount = 0f;
			s.supShine = Bar(body, "SuperBarrido", new Color(1f, 1f, 1f, 0.7f), left, 33.5f, 99f, 26f, 20f, bevel: false);
			s.supShineRt = s.supShine.rectTransform;
			s.supShine.enabled = false;
			Art(body, "SuperMarcas", HudArt.SuperOverlay, Color.white, left, 33.5f, 99f, 538f, 20f);
			s.supTipImg = UIKit.Img(body, "SuperPunta", new Color(1f, 1f, 1f, 0f), UISprites.Glow);
			s.supTip = s.supTipImg.rectTransform;
			PlaceSide(s.supTip, left, 16.5f, 93f, 36f, 32f);
			s.supRim = Art(body, "SuperMarco", HudArt.SuperRim, Transparent(s.accent), left, 16f, 84f, supBox + 20f, 50f);
			s.supRimRt = s.supRim.rectTransform;
			s.supLabel = Label(body, "SuperAviso", SuperPercent(0), 23, SupIdleColor, left, 590f, 94f, 160f, 30f);
			UIKit.AddShadow(s.supLabel, 2f, 0.9f);
			Image image = UIKit.Img(body, "Tecla", UIKit.Ink, UISprites.Chamfer, Image.Type.Sliced);
			image.pixelsPerUnitMultiplier = 2.5f;
			s.keyChip = image.rectTransform;
			PlaceSide(s.keyChip, left, 722f, 96f, 40f, 26f);
			s.keyText = UIKit.Txt(s.keyChip, "TeclaTexto", "", 19, DarkInk, TextAnchor.MiddleCenter, heading: true);
			UIKit.Fill(s.keyText.rectTransform);
			s.keyChip.gameObject.SetActive(value: false);
			if (!s.hasSuper)
			{
				s.supCharge.enabled = false;
				s.supFill.enabled = false;
				s.supTipImg.enabled = false;
				s.supRim.enabled = false;
				s.supGlow.enabled = false;
				s.supLabel.enabled = false;
			}
		}

		private ReadoutLine NewReadout(Side s)
		{
			ReadoutLine readoutLine = new ReadoutLine();
			bool left = s.left;
			Vector2 vector = (left ? new Vector2(0f, 1f) : new Vector2(1f, 1f));
			readoutLine.rt = UIKit.Rect(s.readouts, "Aviso", vector, vector, Vector2.zero, new Vector2(240f, 34f));
			readoutLine.group = readoutLine.rt.gameObject.AddComponent<CanvasGroup>();
			readoutLine.plate = HudBar.Create(readoutLine.rt, "Placa", ToastBack, 17f, !left, bevel: false);
			UIKit.Fill(readoutLine.plate.rectTransform);
			readoutLine.stripe = HudBar.Create(readoutLine.rt, "Canto", Color.white, 17f, !left);
			RectTransform rectTransform = readoutLine.stripe.rectTransform;
			rectTransform.anchorMin = new Vector2(left ? 0f : 1f, 0f);
			rectTransform.anchorMax = new Vector2(left ? 0f : 1f, 1f);
			rectTransform.pivot = new Vector2(left ? 0f : 1f, 0.5f);
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.sizeDelta = new Vector2(23f, 0f);
			readoutLine.bar = UIKit.Img(readoutLine.rt, "Trazo", Color.white);
			readoutLine.barRt = readoutLine.bar.rectTransform;
			Vector2 vector2 = new Vector2(left ? 0f : 1f, 0f);
			UIKit.Place(readoutLine.barRt, vector2, vector2, new Vector2(left ? 22f : (-22f), 0f), new Vector2(0f, 3f));
			readoutLine.text = UIKit.Txt(readoutLine.rt, "Texto", "", 25, Color.white, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, heading: true);
			readoutLine.textRt = readoutLine.text.rectTransform;
			UIKit.Fill(readoutLine.textRt);
			readoutLine.textRt.offsetMin = new Vector2(left ? 28f : 12f, 1f);
			readoutLine.textRt.offsetMax = new Vector2(left ? (-12f) : (-28f), 1f);
			UIKit.AddShadow(readoutLine.text, 1.5f, 0.9f);
			readoutLine.rt.gameObject.SetActive(value: false);
			return readoutLine;
		}

		private void BuildCombo(Side s)
		{
			bool left = s.left;
			Vector2 vector = (left ? new Vector2(0f, 1f) : new Vector2(1f, 1f));
			float x = 180f;
			RectTransform rectTransform = UIKit.Rect(s.root, "Combo", vector, vector, new Vector2(left ? 604f : (-604f), -152f), new Vector2(x, 60f));
			rectTransform.gameObject.AddComponent<Canvas>();
			s.combo = rectTransform.gameObject;
			s.comboRt = rectTransform;
			s.comboGroup = rectTransform.gameObject.AddComponent<CanvasGroup>();
			Bar(rectTransform, "Placa", ToastBack, left, 0f, 0f, 150f, 60f, bevel: false);
			Bar(rectTransform, "Canto", s.accent, left, 0f, 0f, 6f, 60f);
			s.comboCount = UIKit.Txt(rectTransform, "Golpes", "", 52, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			PlaceSide(s.comboCount.rectTransform, left, 16f, 1f, 66f, 60f);
			UIKit.AddOutline(s.comboCount, new Color(0f, 0f, 0f, 0.85f));
			UIKit.AddShadow(Label(rectTransform, "Rotulo", "GOLPES", 22, s.accent, left, 86f, 8f, 84f, 24f), 1.5f, 0.9f);
			s.comboDamageText = Label(rectTransform, "Dano", "", 22, UIKit.Ochre, left, 94f, 31f, 80f, 24f);
			UIKit.AddShadow(s.comboDamageText, 1.5f, 0.9f);
			s.combo.SetActive(value: false);
		}

		private void BuildCenter(Transform root)
		{
			Vector2 vector = new Vector2(0.5f, 1f);
			RectTransform rectTransform = UIKit.Rect(root, "Central", vector, vector, new Vector2(0f, -8f), new Vector2(300f, 150f));
			rectTransform.gameObject.AddComponent<Canvas>();
			UIKit.Place(UIKit.Img(rectTransform, "PlacaReloj", Color.white, HudArt.Clock).rectTransform, vector, vector, new Vector2(0f, 10f), new Vector2(220f, 124f));
			clockRim = UIKit.Img(rectTransform, "AlarmaReloj", Transparent(UIKit.Danger), HudArt.ClockRim);
			UIKit.Place(clockRim.rectTransform, vector, vector, new Vector2(0f, 10f), new Vector2(220f, 124f));
			clockRim.enabled = false;
			clock = UIKit.Txt(rectTransform, "Cifras", "60", 72, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			clockRt = clock.rectTransform;
			UIKit.Place(clockRt, vector, new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(170f, 86f));
			UIKit.AddOutline(clock, new Color(0f, 0f, 0f, 0.8f));
			UIKit.Place(UIKit.Img(rectTransform, "TiraRonda", Color.white, HudArt.Strip).rectTransform, vector, vector, new Vector2(0f, -100f), new Vector2(320f, 54f));
			float y = -126f;
			roundLabel = UIKit.Txt(rectTransform, "Ronda", "", 23, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			roundRt = roundLabel.rectTransform;
			UIKit.Place(roundRt, vector, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(240f, 28f));
			UIKit.AddShadow(roundLabel, 1.5f, 0.9f);
			int num = ((!training) ? Mathf.Clamp(d.rondasParaGanar, 1, 3) : 0);
			float num2 = ((num > 2) ? 63f : 74f);
			float num3 = ((num > 2) ? 29f : 35f);
			float num4 = ((num > 2) ? 28f : 32f);
			for (int i = 0; i < 2; i++)
			{
				Side side = sides[i];
				side.lamps = new Image[num];
				side.lampGlows = new Image[num];
				float num5 = ((i == 0) ? (-1f) : 1f);
				for (int j = 0; j < num; j++)
				{
					Vector2 pos = new Vector2(num5 * (num2 + (float)j * num3), y);
					Image image = UIKit.Img(rectTransform, "Halo" + i + j, Transparent(side.accent), UISprites.Glow);
					UIKit.Place(image.rectTransform, vector, new Vector2(0.5f, 0.5f), pos, new Vector2(56f, 56f));
					side.lampGlows[j] = image;
					Image image2 = UIKit.Img(rectTransform, "Victoria" + i + j, LampIdle(side.accent), HudArt.LampOff);
					UIKit.Place(image2.rectTransform, vector, new Vector2(0.5f, 0.5f), pos, new Vector2(num4, num4));
					side.lamps[j] = image2;
				}
			}
		}

		private void BuildAnnounce(Transform root)
		{
			float y = (training ? 1f : 0f);
			float num = (training ? 104f : 128f);
			announceRoot = UIKit.Rect(root, "Anuncio", new Vector2(0.5f, y), new Vector2(0.5f, 0.5f), new Vector2(0f, training ? (-266f) : 132f), new Vector2(0f, num));
			announceRoot.anchorMin = new Vector2(0f, y);
			announceRoot.anchorMax = new Vector2(1f, y);
			announceRoot.sizeDelta = new Vector2(0f, num);
			announceRoot.gameObject.AddComponent<Canvas>();
			announceGroup = announceRoot.gameObject.AddComponent<CanvasGroup>();
			float num2 = (training ? 900f : 1600f);
			Vector2 vector = new Vector2(0.5f, 0.5f);
			announceBand = UIKit.Img(announceRoot, "Banda", new Color(0.02f, 0.025f, 0.038f, 0.8f), HudArt.Band);
			UIKit.Place(announceBand.rectTransform, vector, vector, Vector2.zero, new Vector2(num2, num));
			lineUp = UIKit.Img(announceRoot, "FiloArriba", UIKit.Ochre, HudArt.Band);
			UIKit.Place(lineUp.rectTransform, vector, vector, new Vector2(0f, num * 0.5f), new Vector2(num2 * 0.8f, 3f));
			lineDown = UIKit.Img(announceRoot, "FiloAbajo", UIKit.Ochre, HudArt.Band);
			UIKit.Place(lineDown.rectTransform, vector, vector, new Vector2(0f, (0f - num) * 0.5f), new Vector2(num2 * 0.8f, 3f));
			hazardUp = Hazard("PeligroArriba", num * 0.5f - 7f, num2 * 0.34f);
			hazardDown = Hazard("PeligroAbajo", (0f - num) * 0.5f + 7f, num2 * 0.34f);
			announce = UIKit.Txt(announceRoot, "Grande", "", training ? 60 : 88, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			UIKit.Place(announce.rectTransform, vector, vector, new Vector2(0f, training ? 13f : 14f), new Vector2(1760f, training ? 76f : 108f));
			UIKit.Fit(announce, training ? 36 : 64);
			UIKit.AddOutline(announce, new Color(0f, 0f, 0f, 0.9f), 3f);
			announceSub = UIKit.Txt(announceRoot, "Sub", "", training ? 23 : 26, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			UIKit.Place(announceSub.rectTransform, vector, vector, new Vector2(0f, training ? (-29f) : (-38f)), new Vector2(1600f, training ? 30f : 34f));
			UIKit.Fit(announceSub, 18);
			UIKit.AddShadow(announceSub, 2f, 0.95f);
			announceRoot.SetAsFirstSibling();
			announceRoot.gameObject.SetActive(value: false);
		}

		private Image Hazard(string name, float y, float width)
		{
			Image image = UIKit.Img(announceRoot, name, new Color(UIKit.Ochre.r, UIKit.Ochre.g, UIKit.Ochre.b, 0.75f), UISprites.Stripes, Image.Type.Tiled);
			image.pixelsPerUnitMultiplier = 2.6f;
			Vector2 vector = new Vector2(0.5f, 0.5f);
			UIKit.Place(image.rectTransform, vector, vector, new Vector2(0f, y), new Vector2(width, 7f));
			return image;
		}

		private void BuildFooter(Transform root)
		{
			Vector2 anchor = new Vector2(0.5f, 0f);
			Vector2 pivot = new Vector2(0.5f, 0.5f);
			hintPlate = HudBar.Create(root, "PistasPlaca", new Color(ToastBack.r, ToastBack.g, ToastBack.b, 0.76f), 20f, mirrored: false, bevel: false);
			hintMarkL = HudBar.Create(root, "PistasMarcaI", UIKit.Ochre, 20f, mirrored: false);
			hintMarkR = HudBar.Create(root, "PistasMarcaD", UIKit.Ochre, 20f, mirrored: false);
			UIKit.Place(hintPlate.rectTransform, anchor, pivot, new Vector2(0f, 40f), new Vector2(400f, 40f));
			UIKit.Place(hintMarkL.rectTransform, anchor, pivot, new Vector2(-200f, 40f), new Vector2(26f, 40f));
			UIKit.Place(hintMarkR.rectTransform, anchor, pivot, new Vector2(200f, 40f), new Vector2(26f, 40f));
			HudBar hudBar = hintPlate;
			HudBar hudBar2 = hintMarkL;
			bool flag = (hintMarkR.enabled = false);
			bool flag3 = (hudBar2.enabled = flag);
			hudBar.enabled = flag3;
			hints = UIKit.Txt(root, "Pistas", "", 24, UIKit.Ink, TextAnchor.MiddleCenter);
			UIKit.Place(hints.rectTransform, anchor, pivot, new Vector2(0f, 40f), new Vector2(training ? 820f : 1640f, 66f));
			UIKit.Fit(hints, 17);
			UIKit.AddShadow(hints);
			fps = UIKit.Txt(root, "FPS", "", 20, UIKit.Faint, TextAnchor.LowerRight);
			UIKit.Place(fps.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 10f), new Vector2(400f, 30f));
		}

		private void BuildCinema()
		{
			cineCanvas = UIKit.MakeCanvas("HUD_Cine", 11, base.transform);
			Transform parent = cineCanvas.transform;
			barTop = UIKit.Rect(parent, "FranjaArriba", Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
			barTop.anchorMin = new Vector2(0f, 0.92f);
			barTop.anchorMax = Vector2.one;
			RectTransform rectTransform = barTop;
			Vector2 offsetMin = (barTop.offsetMax = Vector2.zero);
			rectTransform.offsetMin = offsetMin;
			UIKit.Img(barTop, Color.black);
			lineTop = UIKit.Img(barTop, "Filo", cineAccent);
			RectTransform rectTransform2 = lineTop.rectTransform;
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = new Vector2(1f, 0f);
			rectTransform2.pivot = new Vector2(0.5f, 1f);
			rectTransform2.anchoredPosition = Vector2.zero;
			rectTransform2.sizeDelta = new Vector2(0f, 3f);
			barBottom = UIKit.Rect(parent, "FranjaAbajo", Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
			barBottom.anchorMin = Vector2.zero;
			barBottom.anchorMax = new Vector2(1f, 0.08f);
			RectTransform rectTransform3 = barBottom;
			offsetMin = (barBottom.offsetMax = Vector2.zero);
			rectTransform3.offsetMin = offsetMin;
			UIKit.Img(barBottom, Color.black);
			lineBottom = UIKit.Img(barBottom, "Filo", cineAccent);
			RectTransform rectTransform4 = lineBottom.rectTransform;
			rectTransform4.anchorMin = new Vector2(0f, 1f);
			rectTransform4.anchorMax = Vector2.one;
			rectTransform4.pivot = new Vector2(0.5f, 0f);
			rectTransform4.anchoredPosition = Vector2.zero;
			rectTransform4.sizeDelta = new Vector2(0f, 3f);
			cineName = UIKit.Rect(parent, "NombreSuper", new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, NameY), new Vector2(1600f, 80f));
			nameText = UIKit.Txt(cineName, "Texto", "", 60, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			UIKit.Fill(nameText.rectTransform);
			UIKit.Fit(nameText, 36);
			UIKit.AddOutline(nameText, new Color(0f, 0f, 0f, 0.85f));
			nameLine = UIKit.Img(cineName, "Subrayado", cineAccent);
			UIKit.Place(nameLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(0f, 3f));
			cineName.gameObject.SetActive(value: false);
			cineK = 0f;
			nameAge = -1f;
			ApplyCinema(force: true);
		}

		private static Color Transparent(Color c)
		{
			c.a = 0f;
			return c;
		}

		private static Color WithAlpha(Color c, float a)
		{
			c.a = a;
			return c;
		}

		private static Color LampIdle(Color accent)
		{
			return new Color(accent.r * 0.72f, accent.g * 0.72f, accent.b * 0.72f, 1f);
		}

		private static string SuperPercent(int pct)
		{
			pct = Mathf.Clamp(pct, 0, 100);
			return superPct[pct] ?? (superPct[pct] = "SÚPER  " + pct + " %");
		}

		public void Announce(string big, string small, Color color, float seconds, bool band = false)
		{
			announceRoot.gameObject.SetActive(value: true);
			announce.text = big;
			announce.color = color;
			announceSub.text = small ?? "";
			announceBand.color = new Color(0.02f, 0.025f, 0.038f, band ? 0.82f : 0.42f);
			Image image = lineUp;
			Color color2 = (lineDown.color = WithAlpha(color, band ? 0.95f : 0.65f));
			image.color = color2;
			Image image2 = hazardUp;
			bool flag = (hazardDown.enabled = band);
			image2.enabled = flag;
			announceTime = 0f;
			announceLife = seconds;
			announceGroup.alpha = 0f;
		}

		public void HideAnnounce()
		{
			announceRoot.gameObject.SetActive(value: false);
		}

		public void Readout(int slot, string text, Color color)
		{
			if (!SettingsStore.Data.lecturaGolpes || slot < 0 || slot >= sides.Length || string.IsNullOrEmpty(text))
			{
				return;
			}
			Side side = sides[slot];
			if (side != null)
			{
				bool flag = text[0] == '¡';
				ReadoutLine readoutLine;
				if (side.items.Count >= 3)
				{
					readoutLine = side.items[side.items.Count - 1];
					side.items.RemoveAt(side.items.Count - 1);
				}
				else
				{
					readoutLine = ((side.pool.Count > 0) ? side.pool.Pop() : NewReadout(side));
				}
				readoutLine.rt.gameObject.SetActive(value: true);
				readoutLine.text.text = text;
				readoutLine.text.fontSize = (flag ? 33 : 25);
				readoutLine.height = (flag ? 44f : 34f);
				readoutLine.color = color;
				readoutLine.text.color = (flag ? Color.white : Color.Lerp(color, Color.white, 0.2f));
				float num = readoutLine.height * 0.5f;
				readoutLine.width = Mathf.Clamp(readoutLine.text.preferredWidth + 44f + num, 130f, 540f);
				readoutLine.rt.sizeDelta = new Vector2(readoutLine.width, readoutLine.height);
				readoutLine.plate.Skew = num;
				readoutLine.plate.color = (flag ? new Color(color.r * 0.3f, color.g * 0.3f, color.b * 0.3f, 0.92f) : ToastBack);
				readoutLine.stripe.Skew = num;
				readoutLine.stripe.rectTransform.sizeDelta = new Vector2((flag ? 11f : 6f) + num, 0f);
				readoutLine.stripe.color = color;
				readoutLine.age = 0f;
				readoutLine.life = (flag ? 1.9f : 1.6f);
				readoutLine.emphasis = flag;
				readoutLine.y = 0f;
				readoutLine.group.alpha = 0f;
				readoutLine.rt.anchoredPosition = new Vector2(side.left ? (-60f) : 60f, 0f);
				readoutLine.rt.localScale = Vector3.one;
				readoutLine.bar.enabled = flag;
				if (flag)
				{
					readoutLine.bar.color = color;
					readoutLine.barRt.sizeDelta = new Vector2(0f, 3f);
				}
				readoutLine.rt.SetAsLastSibling();
				side.items.Insert(0, readoutLine);
			}
		}

		public void SetHints(string text)
		{
			if (hints == null)
			{
				return;
			}
			text = text ?? "";
			if (!(text == shownHintText))
			{
				shownHintText = text;
				hints.text = text;
				bool flag = text.Length > 0;
				HudBar hudBar = hintPlate;
				HudBar hudBar2 = hintMarkL;
				bool flag2 = (hintMarkR.enabled = flag);
				bool flag4 = (hudBar2.enabled = flag2);
				hudBar.enabled = flag4;
				if (flag)
				{
					hints.resizeTextForBestFit = false;
					float preferredWidth = hints.preferredWidth;
					hints.resizeTextForBestFit = true;
					float num = (training ? 820f : 1640f);
					bool flag6 = preferredWidth > num;
					float num2 = Mathf.Min(preferredWidth, num) + 80f;
					float num3 = (flag6 ? 70f : 40f);
					float y = (flag6 ? 52f : 40f);
					hints.rectTransform.anchoredPosition = new Vector2(0f, y);
					RectTransform rectTransform = hintPlate.rectTransform;
					rectTransform.anchoredPosition = new Vector2(0f, y);
					rectTransform.sizeDelta = new Vector2(num2, num3);
					hintPlate.Skew = num3 * 0.5f;
					HudBar hudBar3 = hintMarkL;
					float skew = (hintMarkR.Skew = num3 * 0.5f);
					hudBar3.Skew = skew;
					RectTransform rectTransform2 = hintMarkL.rectTransform;
					RectTransform rectTransform3 = hintMarkR.rectTransform;
					Vector2 sizeDelta = (rectTransform3.sizeDelta = new Vector2(6f + num3 * 0.5f, num3));
					rectTransform2.sizeDelta = sizeDelta;
					float num5 = num2 * 0.5f - rectTransform2.sizeDelta.x * 0.5f;
					rectTransform2.anchoredPosition = new Vector2(0f - num5, y);
					rectTransform3.anchoredPosition = new Vector2(num5, y);
				}
			}
		}

		public void SetVisible(bool on)
		{
			visible = on;
			if (canvas != null)
			{
				canvas.enabled = on;
			}
			if (cineCanvas != null)
			{
				cineCanvas.enabled = on && cineShown;
			}
		}

		private void OnSuperFilled(Fighter f)
		{
			if ((object)f == null)
			{
				return;
			}
			int slot = f.Slot;
			if (slot >= 0 && slot <= 1 && sides[slot] != null)
			{
				Side side = sides[slot];
				side.supFlash = 1f;
				side.readyTime = 0f;
				if (CinematicActive)
				{
					side.pendingSound = true;
				}
				else
				{
					PlayReady(side);
				}
			}
		}

		private void PlayReady(Side s)
		{
			if (!(Time.unscaledTime - s.lastSound < 0.3f))
			{
				s.lastSound = Time.unscaledTime;
				bool flag = d != null && d.Sources[s.slot] is PlayerCommandSource;
				AudioHub.I.Play2D("UI_SuperListo", flag ? 0.9f : 0.6f, (s.slot == 0) ? 1f : 0.96f);
				Fighter fighter = ((d != null) ? d.Fighters[s.slot] : null);
				if (fighter != null && fighter.data != null && !fighter.IsKO)
				{
					AudioHub.I.Play(fighter.data.prefijoSonido + "_SuperLista", fighter.Position + Vector3.up * 1.6f, flag ? 0.45f : 0.35f, 1f, SoundCat.Efectos, 0.5f, 60);
				}
			}
		}

		private void OnHitResolved(HitEvent e)
		{
			if (e.attacker == null || e.defender == null || e.outcome != HitOutcome.Impacto || e.super)
			{
				return;
			}
			int slot = e.attacker.Slot;
			int slot2 = e.defender.Slot;
			if (slot >= 0 && slot <= 1 && slot2 >= 0 && slot2 <= 1 && slot != slot2)
			{
				sides[slot2].comboHits = 0;
				sides[slot2].comboDamage = 0;
				Side side = sides[slot];
				side.comboHits++;
				side.comboDamage += Mathf.Max(0, e.damage);
				if (side.comboHits >= 2 && SettingsStore.Data.lecturaGolpes)
				{
					side.combo.SetActive(value: true);
					side.comboCount.text = ((digits != null && side.comboHits >= 10 && side.comboHits < 100) ? digits[side.comboHits] : side.comboHits.ToString());
					side.comboDamageText.text = "-" + side.comboDamage;
					side.comboAge = 0f;
					side.comboIdle = 0f;
				}
			}
		}

		private void OnSuperSequenceStarted(Fighter atk, Fighter vic, SuperData sd)
		{
			cineOn = true;
			cineAge = 0f;
			nameAge = 0f;
			cineAccent = ((atk != null && atk.data != null) ? atk.data.colorAcento : UIKit.Ochre);
			nameSlide = ((atk != null && atk.Slot == 1) ? 1f : (-1f));
			nameText.text = SuperName(atk, sd);
			Color color = new Color(cineAccent.r, cineAccent.g, cineAccent.b, 0.9f);
			lineTop.color = color;
			lineBottom.color = color;
			nameLine.color = color;
			ApplyCinema(force: false);
		}

		private void OnSuperSequenceEnded(Fighter atk, Fighter vic, SuperData sd, bool ko)
		{
			EndCinema(instant: false);
		}

		private void OnPhaseChanged(RoundPhase p)
		{
			if (p == RoundPhase.Intro || p == RoundPhase.Preparados)
			{
				EndCinema(instant: true);
				ClearReadouts();
				if (d != null && d.Round <= 1)
				{
					snapSuper = true;
				}
			}
		}

		private static string SuperName(Fighter atk, SuperData sd)
		{
			string text = ((sd != null) ? sd.nombre : null);
			if (string.IsNullOrEmpty(text) && atk != null && atk.data != null)
			{
				text = ((atk.data.id == "remache") ? "Martillo de fundición" : ((atk.data.id == "vertice") ? "Corte vectorial" : null));
			}
			if (!string.IsNullOrEmpty(text))
			{
				return text.ToUpperInvariant();
			}
			return "SÚPER";
		}

		private void EndCinema(bool instant)
		{
			cineOn = false;
			if (instant)
			{
				cineK = 0f;
				nameAge = -1f;
			}
			else if (nameAge >= 0f && nameAge < 0.95000005f)
			{
				nameAge = 0.95000005f;
			}
			ApplyCinema(instant);
		}

		private void ClearReadouts()
		{
			for (int i = 0; i < sides.Length; i++)
			{
				Side side = sides[i];
				if (side != null)
				{
					for (int num = side.items.Count - 1; num >= 0; num--)
					{
						Recycle(side, side.items[num]);
					}
					side.items.Clear();
					side.comboHits = 0;
					side.comboDamage = 0;
					if (side.combo != null)
					{
						side.combo.SetActive(value: false);
					}
				}
			}
		}

		private static void Recycle(Side s, ReadoutLine r)
		{
			r.rt.gameObject.SetActive(value: false);
			s.pool.Push(r);
		}

		private void Update()
		{
			if (!(d == null))
			{
				Fighter fighter = d.Fighters[0];
				Fighter fighter2 = d.Fighters[1];
				if (!(fighter == null) && !(fighter2 == null))
				{
					float dt = Mathf.Min(Time.deltaTime, 0.1f);
					float unscaledTime = Time.unscaledTime;
					UpdateCinema(dt);
					UpdateSide(sides[0], fighter, fighter2, d.Wins[0], dt, unscaledTime);
					UpdateSide(sides[1], fighter2, fighter, d.Wins[1], dt, unscaledTime);
					snapSuper = false;
					UpdateClock(dt);
					UpdateAnnounce(dt);
					UpdateFps();
				}
			}
		}

		private void UpdateClock(float dt)
		{
			bool flag = false;
			if (d.InfiniteTime)
			{
				if (shownSecs != -1)
				{
					clock.text = "--";
					shownSecs = -1;
				}
			}
			else
			{
				int num = Mathf.Clamp(Mathf.CeilToInt(d.Clock), 0, 99);
				flag = num <= 10 && d.Phase == RoundPhase.Combate;
				if (num != shownSecs)
				{
					clock.text = digits[num];
					shownSecs = num;
					if (flag)
					{
						clockPop = 0f;
					}
				}
			}
			if (flag)
			{
				clockPop += dt;
				float num2 = Mathf.Exp((0f - clockPop) * 5f);
				clock.color = Color.Lerp(UIKit.Danger, Color.white, num2 * 0.75f);
				float num3 = 1f + 0.22f * Mathf.Exp((0f - clockPop) * 9f);
				clockRt.localScale = new Vector3(num3, num3, 1f);
				clockRim.color = WithAlpha(UIKit.Danger, 0.35f + 0.65f * num2);
				if (!clockWarn)
				{
					clockWarn = true;
					clockRim.enabled = true;
				}
			}
			else if (clockWarn || clockPop >= 10f)
			{
				clockWarn = false;
				clockPop = 0f;
				clock.color = UIKit.Ink;
				clockRt.localScale = Vector3.one;
				clockRim.enabled = false;
			}
			int num4 = (training ? (-1) : Mathf.Max(1, d.Round));
			if (num4 != shownRound)
			{
				shownRound = num4;
				roundLabel.text = ((num4 < 0) ? "ENTRENAMIENTO" : ("RONDA " + num4));
				roundPop = 0f;
			}
			if (roundPop < 1f)
			{
				roundPop = Mathf.Min(1f, roundPop + dt);
				float num5 = 1f + 0.35f * Mathf.Exp((0f - roundPop) * 8f) * (1f - roundPop);
				roundRt.localScale = new Vector3(num5, num5, 1f);
			}
		}

		private void UpdateAnnounce(float dt)
		{
			if (announceRoot.gameObject.activeSelf)
			{
				announceTime += dt;
				float num = announceTime / Mathf.Max(0.01f, announceLife);
				float num2 = 1f + 0.16f * Mathf.Exp((0f - announceTime) * 14f);
				announce.rectTransform.localScale = new Vector3(num2, num2, 1f);
				float num3 = Mathf.Clamp01(announceTime / 0.16f);
				num3 = 1f - (1f - num3) * (1f - num3);
				announceBand.rectTransform.localScale = new Vector3(1f, num3, 1f);
				RectTransform rectTransform = lineUp.rectTransform;
				Vector3 localScale = (lineDown.rectTransform.localScale = new Vector3(num3, 1f, 1f));
				rectTransform.localScale = localScale;
				float a = Mathf.Clamp01(announceTime / 0.07f);
				float b = ((num < 0.85f) ? 1f : Mathf.Clamp01((1f - num) / 0.15f));
				announceGroup.alpha = Mathf.Min(a, b);
				if (num >= 1f)
				{
					announceRoot.gameObject.SetActive(value: false);
				}
			}
		}

		private void UpdateFps()
		{
			if (SettingsStore.Data.mostrarFps)
			{
				float unscaledDeltaTime = Time.unscaledDeltaTime;
				fpsAccum += unscaledDeltaTime;
				fpsFrames++;
				fpsTimer += unscaledDeltaTime;
				if (!(fpsTimer < 0.5f))
				{
					float num = fpsAccum / (float)fpsFrames;
					int num2 = Mathf.RoundToInt(1f / Mathf.Max(0.0001f, num));
					int num3 = Mathf.RoundToInt(num * 10000f);
					if (num2 != shownFps || num3 != shownMs)
					{
						shownFps = num2;
						shownMs = num3;
						fps.text = $"{num2} FPS  {(float)num3 * 0.1f:0.0} ms";
					}
					fpsAccum = 0f;
					fpsFrames = 0;
					fpsTimer = 0f;
				}
			}
			else if (shownFps != -1 || fps.text.Length > 0)
			{
				shownFps = (shownMs = -1);
				fps.text = "";
			}
		}

		private void UpdateSide(Side s, Fighter f, Fighter rival, int wins, float dt, float t)
		{
			UpdateHealth(s, f, dt, t);
			UpdateEnergy(s, f, dt, t);
			UpdateWins(s, wins, dt);
			UpdateSuper(s, f, dt);
			if (s.pendingSound && !CinematicActive)
			{
				s.pendingSound = false;
				if (f.SuperReady)
				{
					s.supFlash = 1f;
					s.readyTime = 0f;
					PlayReady(s);
				}
			}
			UpdateReadouts(s, dt);
			UpdateCombo(s, rival, dt);
		}

		private void UpdateHealth(Side s, Fighter f, float dt, float t)
		{
			float health = f.Health01;
			if (health < s.lastHp - 0.0001f)
			{
				float num = s.lastHp - health;
				if (!s.ghostOn)
				{
					s.ghostValue = Mathf.Max(s.shownHp, health);
				}
				s.ghostOn = true;
				s.ghostTimer = 0.45f;
				s.shownHp = health;
				s.flash = 1f;
				if (num >= 0.07f)
				{
					s.heavy = 1f;
					s.shake = 1f;
				}
				else
				{
					s.shake = Mathf.Max(s.shake, Mathf.Min(0.35f, num * 5f));
				}
			}
			else if (health > s.lastHp + 0.0001f)
			{
				s.ghostOn = false;
			}
			s.lastHp = health;
			if (s.shownHp > health)
			{
				s.shownHp = health;
			}
			else if (s.shownHp < health)
			{
				s.shownHp = Mathf.MoveTowards(s.shownHp, health, dt * 2.5f);
			}
			if (s.ghostOn)
			{
				if (s.ghostTimer > 0f)
				{
					s.ghostTimer -= dt;
				}
				else
				{
					s.ghostValue -= Mathf.Max(0.12f, (s.ghostValue - health) * 5f) * dt;
					if (s.ghostValue <= health)
					{
						s.ghostOn = false;
					}
				}
			}
			if (!s.ghostOn)
			{
				s.ghostValue = s.shownHp;
			}
			s.ghostValue = Mathf.Max(s.ghostValue, s.shownHp);
			bool flag = health > 0f && health < 0.25f;
			s.ghost.Amount = (s.ghostOn ? s.ghostValue : 0f);
			s.ghost.color = Color.Lerp(flag ? GhostCritical : GhostHot, GhostWhite, Mathf.Clamp01((s.ghostTimer - 0.2925f) / 0.135f));
			s.hp.Amount = s.shownHp;
			float num2 = (flag ? (0.5f + 0.5f * Mathf.Sin(t * 8f)) : 0f);
			s.hp.color = (flag ? Color.Lerp(UIKit.Danger * 0.82f + new Color(0f, 0f, 0f, 0.18f), new Color(1f, 0.52f, 0.24f), num2) : s.accent);
			s.flash = Mathf.MoveTowards(s.flash, 0f, dt * 7f);
			s.hpFlash.Amount = s.shownHp;
			s.hpFlash.color = new Color(1f, 1f, 1f, s.flash * 0.08f);
			s.heavy = Mathf.MoveTowards(s.heavy, 0f, dt * 3.2f);
			float num3 = Mathf.Max(s.heavy, flag ? (0.3f + 0.7f * num2) : 0f);
			if (num3 > 0f)
			{
				s.hpRim.color = WithAlpha(Color.Lerp(UIKit.Danger, Color.white, Mathf.Clamp01(s.heavy * 1.6f - 0.6f)), num3);
			}
			if (s.hpRim.enabled != num3 > 0f)
			{
				s.hpRim.enabled = num3 > 0f;
			}
			if (flag != s.critOn)
			{
				s.critOn = flag;
				s.critical.enabled = flag;
			}
			if (flag)
			{
				s.critical.color = Color.Lerp(UIKit.Danger, new Color(1f, 0.85f, 0.6f), num2);
			}
			if (s.shake > 0f)
			{
				s.shake = Mathf.MoveTowards(s.shake, 0f, dt * 4.5f);
				s.shaking = true;
				s.body.anchoredPosition = ((dt > 0f) ? new Vector2(s.shake * 9f * Mathf.Sin(t * 95f), s.shake * 5f * Mathf.Cos(t * 77f)) : Vector2.zero);
			}
			else if (s.shaking)
			{
				s.shaking = false;
				s.body.anchoredPosition = Vector2.zero;
			}
		}

		private void UpdateEnergy(Side s, Fighter f, float dt, float t)
		{
			float energy = f.Energy01;
			s.enShown = Mathf.MoveTowards(s.enShown, energy, dt * 3f);
			s.enTrail = ((energy >= s.enTrail) ? s.enShown : Mathf.Max(s.enShown, Mathf.MoveTowards(s.enTrail, energy, dt * 0.6f)));
			s.en.Amount = s.enShown;
			s.enGhost.Amount = s.enTrail;
			float num = f.data.costeEsquiva / Mathf.Max(1f, f.data.energiaMax);
			Color color = ((energy < num) ? Color.Lerp(UIKit.Danger, UIKit.Energy, Mathf.PingPong(t * 4f, 1f) * 0.45f) : EnergyTone);
			s.en.color = color;
			s.bolt.color = color;
		}

		private void UpdateWins(Side s, int wins, float dt)
		{
			if (wins != s.shownWins)
			{
				if (s.shownWins >= 0 && wins > s.shownWins)
				{
					s.winPop = 0f;
					s.popFrom = s.shownWins;
				}
				else
				{
					s.winPop = -1f;
				}
				s.shownWins = wins;
				for (int i = 0; i < s.lamps.Length; i++)
				{
					bool flag = i < wins;
					s.lamps[i].sprite = (flag ? HudArt.LampOn : HudArt.LampOff);
					s.lamps[i].color = (flag ? s.accent : LampIdle(s.accent));
					s.lamps[i].rectTransform.localScale = Vector3.one;
					s.lampGlows[i].color = WithAlpha(s.accent, flag ? 0.5f : 0f);
				}
			}
			if (!(s.winPop < 0f))
			{
				s.winPop += dt;
				float num = Mathf.Clamp01(s.winPop / 0.7f);
				float num2 = 1f + 1.1f * (1f - num) * (1f - num);
				for (int j = s.popFrom; j < wins && j < s.lamps.Length; j++)
				{
					s.lamps[j].rectTransform.localScale = new Vector3(num2, num2, 1f);
					s.lampGlows[j].color = WithAlpha(s.accent, Mathf.Lerp(1f, 0.5f, num));
					s.lampGlows[j].rectTransform.localScale = new Vector3(num2, num2, 1f);
				}
				if (num >= 1f)
				{
					s.winPop = -1f;
				}
			}
		}

		private void UpdateSuper(Side s, Fighter f, float dt)
		{
			if (!s.hasSuper)
			{
				return;
			}
			float super = f.Super01;
			bool superReady = f.SuperReady;
			bool flag = snapSuper;
			if (flag)
			{
				s.supShown = super;
				s.supLastTarget = super;
				s.supGain = 0f;
				s.supFlash = 0f;
			}
			else if (super < s.supLastTarget - 0.2f)
			{
				s.supFlash = Mathf.Max(s.supFlash, 0.75f);
			}
			s.supLastTarget = super;
			if (super > s.supShown)
			{
				float num = (superReady ? 16f : 7f);
				s.supShown = Mathf.Min(super, s.supShown + (super - s.supShown) * (1f - Mathf.Exp((0f - dt) * num)) + dt * 0.03f);
				s.supGain = 1f;
			}
			else if (super < s.supShown)
			{
				s.supShown = Mathf.MoveTowards(s.supShown, super, dt * 3.5f);
			}
			s.supGain = Mathf.MoveTowards(s.supGain, 0f, dt * 2.5f);
			s.supCharge.Amount = super;
			s.supFill.Amount = s.supShown;
			float num2 = s.supFill.HeadX(s.supShown);
			if (Mathf.Abs(num2 - s.tipX) > 0.05f)
			{
				s.tipX = num2;
				float num3 = 33.5f + num2 + 5f;
				s.supTip.anchoredPosition = new Vector2(s.left ? num3 : (0f - num3), -109f);
			}
			Color color = Color.Lerp(s.accent, Color.white, 0.6f);
			color.a = ((superReady || s.supShown <= 0f) ? 0f : (s.supGain * 0.95f));
			s.supTipImg.color = color;
			if (superReady != s.ready)
			{
				s.ready = superReady;
				s.supShine.enabled = superReady;
				if (superReady)
				{
					s.readyTime = (flag ? 1f : 0f);
					if (!flag)
					{
						s.supFlash = 1f;
					}
					s.supLabel.text = "SÚPER LISTO";
					s.readyWidth = s.supLabel.preferredWidth;
					RefreshKey(s, force: true);
				}
				else
				{
					s.shownPct = -1;
					s.supLabel.color = SupIdleColor;
					s.supLabel.rectTransform.localScale = Vector3.one;
					s.supRimRt.localScale = new Vector3(s.left ? 1f : (-1f), 1f, 1f);
					s.keyChip.gameObject.SetActive(value: false);
				}
			}
			Color a;
			if (s.ready)
			{
				s.readyTime += dt;
				s.keyRefresh -= dt;
				RefreshKey(s, force: false);
				float num4 = 0.5f + 0.5f * Mathf.Sin(s.readyTime * 9f);
				float num5 = Mathf.Exp((0f - s.readyTime) * 7f);
				a = Color.Lerp(s.accent, Color.white, 0.08f + 0.42f * num4);
				s.supGlow.color = WithAlpha(s.accent, Mathf.Clamp01(0.3f + 0.45f * num4 + 0.4f * s.supFlash));
				s.supRim.color = WithAlpha(Color.Lerp(s.accent, Color.white, 0.2f + 0.7f * num4), Mathf.Clamp01(0.7f + 0.3f * num4));
				float num6 = 1f + 0.03f * num5;
				s.supRimRt.localScale = new Vector3(s.left ? num6 : (0f - num6), 1f + 0.5f * num5, 1f);
				s.supLabel.color = Color.Lerp(Color.Lerp(s.accent, Color.white, 0.35f), Color.white, num4);
				float num7 = 1f + 0.3f * num5;
				s.supLabel.rectTransform.localScale = new Vector3(num7, num7, 1f);
				float num8 = Mathf.Clamp01(s.readyTime % 1.1f / 0.55f);
				float num9 = 33.5f + num8 * 502f + 18f;
				if (Mathf.Abs(num9 - s.shineX) > 0.05f)
				{
					s.shineX = num9;
					s.supShineRt.anchoredPosition = new Vector2(s.left ? num9 : (0f - num9), -109f);
				}
				s.supShine.color = new Color(1f, 1f, 1f, (num8 < 1f) ? (0.75f * Mathf.Sin(num8 * MathF.PI)) : 0f);
			}
			else
			{
				a = s.accent;
				s.supGlow.color = WithAlpha(s.accent, 0.45f * s.supFlash);
				s.supRim.color = WithAlpha(s.accent, 0.8f * s.supFlash);
				int num10 = Mathf.FloorToInt(super * 100f + 0.001f);
				if (num10 != s.shownPct)
				{
					s.shownPct = num10;
					s.supLabel.text = SuperPercent(num10);
				}
			}
			s.supFill.color = Color.Lerp(a, Color.white, s.supFlash * 0.8f);
			s.supFlash = Mathf.MoveTowards(s.supFlash, 0f, dt * 2.6f);
		}

		private void RefreshKey(Side s, bool force)
		{
			bool flag = d != null && d.Sources[s.slot] is PlayerCommandSource;
			string text = (flag ? InputHub.I.SchemeFor(s.slot) : null);
			if (!force && flag == s.human && text == s.scheme && s.keyRefresh > 0f)
			{
				return;
			}
			s.keyRefresh = 2f;
			s.human = flag;
			s.scheme = text;
			string text2 = (flag ? InputHub.I.Label(s.slot, "Super") : null);
			switch (text2)
			{
			case "?":
			case "—":
			case "":
				text2 = null;
				break;
			}
			if (!force && text2 == s.keyLabel)
			{
				return;
			}
			s.keyLabel = text2;
			bool flag2 = s.ready && text2 != null;
			s.keyChip.gameObject.SetActive(flag2);
			if (flag2)
			{
				s.keyText.fontSize = 19;
				s.keyText.text = text2;
				float preferredWidth = s.keyText.preferredWidth;
				if (preferredWidth > 54f)
				{
					s.keyText.fontSize = 14;
					preferredWidth = s.keyText.preferredWidth;
				}
				PlaceSide(s.keyChip, s.left, 590f + s.readyWidth + 8f, 96f, Mathf.Clamp(preferredWidth + 16f, 32f, 70f), 26f);
			}
		}

		private void UpdateReadouts(Side s, float dt)
		{
			for (int num = s.items.Count - 1; num >= 0; num--)
			{
				ReadoutLine readoutLine = s.items[num];
				readoutLine.age += dt;
				if (readoutLine.age >= readoutLine.life)
				{
					Recycle(s, readoutLine);
					s.items.RemoveAt(num);
				}
			}
			float num2 = 0f;
			float t = Mathf.Min(1f, dt * 18f);
			float num3 = (s.left ? (-1f) : 1f);
			for (int i = 0; i < s.items.Count; i++)
			{
				ReadoutLine readoutLine2 = s.items[i];
				readoutLine2.y = Mathf.Lerp(readoutLine2.y, num2, t);
				num2 += readoutLine2.height + 6f;
				float num4 = Mathf.Clamp01(readoutLine2.age / 0.14f);
				float num5 = Mathf.Clamp01((readoutLine2.age - (readoutLine2.life - 0.28f)) / 0.28f);
				float num6 = (1f - num4) * (1f - num4) * 60f + num5 * num5 * 44f;
				readoutLine2.rt.anchoredPosition = new Vector2(num3 * num6, 0f - readoutLine2.y);
				readoutLine2.group.alpha = Mathf.Min(Mathf.Clamp01(readoutLine2.age / 0.08f), 1f - num5);
				float num7 = (readoutLine2.emphasis ? (1f + 0.22f * Mathf.Exp((0f - readoutLine2.age) * 11f)) : 1f);
				readoutLine2.rt.localScale = new Vector3(num7, num7, 1f);
				if (readoutLine2.emphasis && readoutLine2.age < 0.3f)
				{
					float num8 = Mathf.Clamp01(readoutLine2.age / 0.2f);
					readoutLine2.barRt.sizeDelta = new Vector2((readoutLine2.width - 50f) * (1f - (1f - num8) * (1f - num8)), 3f);
					readoutLine2.text.color = Color.Lerp(readoutLine2.color, Color.white, Mathf.Clamp01(1f - readoutLine2.age * 3f));
				}
				else if (readoutLine2.emphasis)
				{
					readoutLine2.text.color = Color.Lerp(readoutLine2.color, Color.white, 0.35f);
				}
			}
		}

		private void UpdateCombo(Side s, Fighter rival, float dt)
		{
			if (s.comboHits > 0 && !rival.IsStunned && rival.State != FighterState.Derribo)
			{
				s.comboHits = 0;
				s.comboDamage = 0;
			}
			if (s.combo.activeSelf)
			{
				s.comboAge += dt;
				if (s.comboHits < 2)
				{
					s.comboIdle += dt;
				}
				else
				{
					s.comboIdle = 0f;
				}
				float num = Mathf.Clamp01((s.comboIdle - 0.8f) / 0.3f);
				if (num >= 1f)
				{
					s.combo.SetActive(value: false);
					return;
				}
				s.comboGroup.alpha = Mathf.Min(Mathf.Clamp01(s.comboAge / 0.05f + 0.4f), 1f - num);
				float num2 = 1f + 0.55f * Mathf.Exp((0f - s.comboAge) * 12f);
				s.comboCount.rectTransform.localScale = new Vector3(num2, num2, 1f);
			}
		}

		private void UpdateCinema(float dt)
		{
			if (cineOn)
			{
				cineAge += dt;
				if (d != null && !d.SuperSequenceActive && cineAge > 0.1f)
				{
					EndCinema(instant: false);
				}
			}
			cineK = Mathf.MoveTowards(cineK, cineOn ? 1f : 0f, dt / 0.15f);
			if (nameAge >= 0f)
			{
				nameAge += dt;
				if (nameAge >= 1.2f)
				{
					nameAge = -1f;
				}
				else
				{
					float num = nameAge;
					float num2 = Mathf.Min(Mathf.Clamp01(num / 0.12f), Mathf.Clamp01((1.2f - num) / 0.25f));
					float num3 = Mathf.Clamp01(num / 0.18f);
					float x = (1f - num3) * (1f - num3) * 70f * nameSlide;
					float num4 = 1f + 0.12f * Mathf.Exp((0f - num) * 12f);
					cineName.anchoredPosition = new Vector2(x, NameY);
					cineName.localScale = new Vector3(num4, num4, 1f);
					Color color = Color.Lerp(Color.white, UIKit.Ink, Mathf.Clamp01(num / 0.2f));
					color.a = num2;
					nameText.color = color;
					float num5 = Mathf.Clamp01((num - 0.05f) / 0.22f);
					nameLine.rectTransform.sizeDelta = new Vector2(760f * (1f - (1f - num5) * (1f - num5)), 3f);
					nameLine.color = new Color(cineAccent.r, cineAccent.g, cineAccent.b, 0.9f * num2);
				}
			}
			ApplyCinema(force: false);
		}

		private void ApplyCinema(bool force)
		{
			float num = cineK * cineK * (3f - 2f * cineK);
			if (force || num != appliedK)
			{
				appliedK = num;
				barTop.localScale = new Vector3(1f, num, 1f);
				barBottom.localScale = new Vector3(1f, num, 1f);
				if (hudGroup != null)
				{
					hudGroup.alpha = 1f - Mathf.Clamp01(num * 2f);
				}
				for (int i = 0; i < sides.Length; i++)
				{
					if (sides[i] != null)
					{
						sides[i].readoutsGroup.ignoreParentGroups = num > 0f;
					}
				}
			}
			bool flag = nameAge >= 0f;
			if (flag != cineName.gameObject.activeSelf)
			{
				cineName.gameObject.SetActive(flag);
			}
			bool flag2 = (num > 0f) | flag;
			if (force || flag2 != cineShown)
			{
				cineShown = flag2;
				cineCanvas.enabled = flag2 && visible;
			}
		}
	}
}
