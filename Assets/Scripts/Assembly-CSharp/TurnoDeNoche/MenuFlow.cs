using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class MenuFlow : MonoBehaviour
	{
		public enum Pantalla
		{
			Principal = 0,
			Union = 1,
			Robots = 2,
			Arena = 3,
			Ajustes = 4,
			Creditos = 5
		}

		private sealed class JoinCard
		{
			public Image edge;

			public Text device;

			public Text state;

			public Text hint;

			public Color accent;
		}

		[Header("Escena")]
		public Transform pedestalJ1;

		[Header("Escena")]
		public Transform pedestalJ2;

		public Camera camara;

		private const string TagJ1 = "<color=#E69A2A>J1</color>";

		private const string TagJ2 = "<color=#66CCE0>J2</color>";

		private const string TagIA = "<color=#C9C4B8>IA</color>";

		private const string TagDummy = "<color=#C9C4B8>MUÑECO</color>";

		private const string TagReady = " <color=#99DB61>LISTO</color>";

		private const int ExitIndex = 5;

		private MatchMode mode;

		private bool quick;

		private int step;

		private readonly string[] picks = new string[2] { "vertice", "remache" };

		private readonly bool[] confirmed = new bool[2];

		private readonly InputDevice[] joined = new InputDevice[2];

		private readonly int[] cursor = new int[2];

		private int openedFrame = -1;

		private bool launching;

		private bool exitArmed;

		private int dummyChoice = 1;

		private Vector2 lastMouse;

		private HangarStage stage;

		private Canvas canvas;

		private Image bgLeft;

		private Image bgRight;

		private Image bgTop;

		private Image bgBottom;

		private RectTransform mainPanel;

		private RectTransform joinPanel;

		private RectTransform robotsPanel;

		private RectTransform arenaPanel;

		private CanvasGroup fadeGroup;

		private MenuList mainList;

		private MenuList arenaList;

		private Text helpText;

		private Text joinStatus;

		private Text joinBack;

		private Text modeTitle;

		private Text stepText;

		private Text arenaTitle;

		private Text arenaSub;

		private Text arenaName;

		private Text arenaInfo;

		private Text hintLeft;

		private Text hintRight;

		private RawImage arenaImage;

		private SettingsScreen settings;

		private readonly Image[] columnVeils = new Image[2];

		private readonly JoinCard[] joinCards = new JoinCard[2];

		private readonly RectTransform[] tags = new RectTransform[2];

		private readonly Text[] tagTexts = new Text[2];

		private readonly bool[] tagShown = new bool[2];

		private readonly int[] arenaRows = new int[8];

		private int arenaHover;

		private int hintKey = int.MinValue;

		private int joinKey = int.MinValue;

		private const float ListWidth = 540f;

		private const float MainRow = 66f;

		private const float MainTop = -354f;

		private readonly RectTransform[] namePlates = new RectTransform[2];

		private const float JoinW = 620f;

		private const float JoinPad = 32f;

		private const float JoinInner = 556f;

		private const float JoinCardH = 154f;

		private const float ColMargin = 40f;

		private const float ColWidth = 400f;

		private const float ColTop = -136f;

		private const float ColHeight = 800f;

		private const float ColPad = 24f;

		private const float ColInner = 352f;

		private const float ColGap = 24f;

		private const float VeilAlpha = 0.48f;

		private readonly Text[] roleTexts = new Text[2];

		private RobotSelectView selectView;

		private readonly Text[] namePlateTexts = new Text[2];

		private readonly bool[] joinReady = new bool[2];

		private int joinPadsKey = int.MinValue;

		private const string RoleJ1 = "<color=#E69A2A>JUGADOR 1</color>";

		private const string RoleJ2 = "<color=#66CCE0>JUGADOR 2</color>";

		private const string RoleIA = "<color=#C9C4B8>IA</color>";

		private const string RoleDummy = "<color=#C9C4B8>MUÑECO</color>";

		public static MenuFlow Current { get; private set; }

		public Pantalla Shown { get; private set; }

		public string[] Picks => picks;

		public bool[] Confirmed => confirmed;

		public InputDevice[] Joined => joined;

		public bool[] JoinReady => joinReady;

		private static int RobotCount
		{
			get
			{
				if (!(GameCatalog.I != null))
				{
					return 0;
				}
				return GameCatalog.I.robots.Length;
			}
		}

		private void Awake()
		{
			Current = this;
		}

		private void OnDestroy()
		{
			if (Current == this)
			{
				Current = null;
			}
		}

		private void Start()
		{
			InputHub i = InputHub.I;
			bool versusMode = i.VersusMode;
			InputDevice device = i.Slots[0].device;
			InputDevice device2 = i.Slots[1].device;
			string menuStartScreen = GameRoot.MenuStartScreen;
			GameRoot.MenuStartScreen = null;
			i.SetupSingle();
			stage = ((HangarStage.Current != null) ? HangarStage.Current : UnityEngine.Object.FindAnyObjectByType<HangarStage>());
			if (stage == null)
			{
				stage = base.gameObject.AddComponent<HangarStage>();
				stage.Setup(pedestalJ1, pedestalJ2, camara);
			}
			canvas = UIKit.MakeCanvas("Menu", 20, base.transform);
			BuildBackdrops();
			BuildMain();
			BuildJoin();
			BuildRobots();
			BuildArena();
			settings = new SettingsScreen(canvas.transform, credits: true, leftAligned: true);
			BuildHints();
			AudioHub.I.PlayMusic("Musica_Menu");
			dummyChoice = ((Session.Dummy == TrainingDummy.Ejercicio) ? 3 : Mathf.Clamp((int)Session.Dummy, 0, 2));
			if (menuStartScreen == "robots" && Session.Configured)
			{
				quick = Session.QuickFight;
				mode = ((Session.Mode != MatchMode.Demo) ? Session.Mode : MatchMode.VersusIA);
				if (Session.Robots != null && Session.Robots.Length >= 2)
				{
					picks[0] = Session.Robots[0];
					picks[1] = Session.Robots[1];
				}
				if (mode == MatchMode.VersusLocal)
				{
					quick = false;
					if (versusMode && Present(device) && Present(device2) && device != device2)
					{
						joined[0] = device;
						joined[1] = device2;
						i.SetupVersus(device, device2);
						ShowRobots();
					}
					else
					{
						ShowJoin();
					}
				}
				else
				{
					if (quick)
					{
						mode = MatchMode.VersusIA;
					}
					ShowRobots();
				}
			}
			else
			{
				ShowMain();
			}
		}

		private static bool Present(InputDevice d)
		{
			return d?.added ?? false;
		}

		private static Image Band(Transform parent, string name, Sprite sprite, Color color, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
		{
			Image image = UIKit.Img(parent, name, color, sprite);
			RectTransform rectTransform = image.rectTransform;
			rectTransform.anchorMin = aMin;
			rectTransform.anchorMax = aMax;
			rectTransform.pivot = pivot;
			rectTransform.anchoredPosition = pos;
			rectTransform.sizeDelta = size;
			return image;
		}

		private void BuildBackdrops()
		{
			Transform parent = canvas.transform;
			bgLeft = Band(parent, "Sombra_Izquierda", UISprites.FadeRight, new Color(0f, 0f, 0f, 0.78f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(950f, 0f));
			bgRight = Band(parent, "Sombra_Derecha", UISprites.FadeRight, new Color(0f, 0f, 0f, 0.8f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-240f, 0f), new Vector2(480f, 0f));
			bgRight.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
			bgTop = Band(parent, "Sombra_Superior", UISprites.FadeUp, new Color(0f, 0f, 0f, 0.6f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(0f, 200f));
			bgTop.rectTransform.localScale = new Vector3(1f, -1f, 1f);
			bgBottom = Band(parent, "Sombra_Inferior", UISprites.FadeUp, new Color(0f, 0f, 0f, 0.78f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 170f));
		}

		private RectTransform Panel(string name)
		{
			RectTransform rectTransform = UIKit.Stretch(canvas.transform, name);
			rectTransform.gameObject.AddComponent<CanvasGroup>();
			rectTransform.gameObject.SetActive(value: false);
			return rectTransform;
		}

		private void BuildMain()
		{
			mainPanel = Panel("Principal");
			Vector2 vector = new Vector2(0f, 1f);
			Band(mainPanel, "Canto", UISprites.Stripes, new Color(0.95f, 0.63f, 0.13f, 0.7f), Vector2.zero, vector, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(16f, 0f)).type = Image.Type.Tiled;
			Band(mainPanel, "CantoFilo", UISprites.Solid, new Color(1f, 1f, 1f, 0.18f), Vector2.zero, vector, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(2f, 0f));
			MenuLogo.Create(mainPanel, new Vector2(56f, -34f), 616f);
			mainList = new MenuList(mainPanel, 540f, 66f)
			{
				numbered = true,
				intro = true,
				slide = 14f
			};
			UIKit.Place(mainList.root, vector, vector, new Vector2(92f, -354f), mainList.root.sizeDelta);
			Option("PELEA RÁPIDA", StartQuick, UISprites.Bolt, "Tu último robot contra la IA en la siguiente arena. Eliges robot y a pelear.");
			Option("CONTRA LA IA", StartVersusAI, MenuArt.IconChip, "Elige tu robot, el de la IA, la dificultad y la arena. Al mejor de tres rondas.");
			Option("VERSUS LOCAL", ShowJoin, MenuArt.IconVersus, "Dos jugadores, cada uno con su dispositivo: teclado y mando, o dos mandos.");
			Option("ENTRENAMIENTO", StartTraining, MenuArt.IconTarget, "Muñeco configurable, zonas de impacto, súper infinito y ejercicio de un minuto.");
			Option("AJUSTES", OpenSettings, MenuArt.IconGear, "Audio, pantalla y gráficos, accesibilidad, controles, créditos y fuentes.");
			Option("SALIR", ExitPressed, MenuArt.IconPower, "Cerrar el juego.");
			mainList.changed = (MenuList.Item _) =>
			{
				OnMainChanged();
			};
			mainList.back = FocusExit;
			RectTransform parent = UIKit.Rect(mainPanel, "PlacaAyuda", vector, vector, new Vector2(92f, -758f), new Vector2(540f, 102f));
			MenuArt.Fill(parent, "Fondo", MenuArt.Button, new Color(0.06f, 0.075f, 0.095f, 0.86f));
			MenuArt.Fill(parent, "Filo", UISprites.ChamferLine, new Color(0.62f, 0.72f, 0.84f, 0.2f));
			MenuArt.At(parent, "Marca", UISprites.Solid, UIKit.Cyan, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 74f));
			helpText = UIKit.Txt(parent, "Ayuda", "", 24, new Color(0.8f, 0.84f, 0.88f), TextAnchor.MiddleLeft);
			UIKit.Place(helpText.rectTransform, vector, vector, new Vector2(22f, -10f), new Vector2(500f, 82f));
			helpText.lineSpacing = 1.08f;
			UIKit.Fit(helpText, 17);
			BuildNamePlates();
			void Option(string label, Action action, Sprite icon, string help)
			{
				mainList.SetIcon(mainList.Add(label, action, help), icon);
			}
		}

		private void BuildNamePlates()
		{
			RobotData[] array = ((GameCatalog.I != null) ? GameCatalog.I.robots : Array.Empty<RobotData>());
			for (int i = 0; i < 2 && i < array.Length; i++)
			{
				RobotData robotData = array[i];
				if (!(robotData == null))
				{
					Color color = ((robotData.colorAcento.a > 0.01f) ? robotData.colorAcento : ((i == 1) ? UIKit.Cyan : UIKit.Ochre));
					color.a = 1f;
					RectTransform rectTransform = UIKit.Rect(mainPanel, "Rotulo" + i, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(-1000f, -1000f), new Vector2(262f, 58f));
					MenuArt.Fill(rectTransform, "Fondo", MenuArt.Plate, new Color(0.9f, 0.93f, 1f, 0.9f)).pixelsPerUnitMultiplier = 2f;
					MenuArt.At(rectTransform, "Color", UISprites.Solid, color, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(190f, 4f));
					Text text = UIKit.Txt(rectTransform, "Nombre", (robotData.nombre != null) ? robotData.nombre.ToUpperInvariant() : robotData.id, 32, Color.white, TextAnchor.MiddleCenter, heading: true);
					UIKit.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(230f, 40f));
					UIKit.Fit(text, 20);
					UIKit.AddShadow(text, 2f, 0.9f);
					namePlates[i] = rectTransform;
					namePlateTexts[i] = text;
				}
			}
		}

		private void PlaceNamePlates()
		{
			float canvasScale = ((canvas != null) ? canvas.scaleFactor : 1f);
			for (int i = 0; i < 2; i++)
			{
				RectTransform rectTransform = namePlates[i];
				if (!(rectTransform == null) && !(stage == null) && stage.PlatePoint(i, canvasScale, out var anchoredPosition))
				{
					rectTransform.anchoredPosition = anchoredPosition;
					RobotData shown = stage.DataAt(i);
					if (shown != null && namePlateTexts[i] != null)
					{
						string upper = (shown.nombre != null) ? shown.nombre.ToUpperInvariant() : shown.id;
						if (namePlateTexts[i].text != upper)
						{
							namePlateTexts[i].text = upper;
						}
					}
				}
			}
		}

		private static RectTransform Header(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
		{
			RectTransform rectTransform = UIKit.Rect(parent, "Cabecera", anchor, pivot, pos, size);
			MenuArt.Fill(rectTransform, "Placa", MenuArt.Plate, new Color(0.92f, 0.95f, 1f, 0.96f));
			MenuArt.Fill(rectTransform, "Cepillado", MenuArt.Brushed, new Color(1f, 1f, 1f, 0.7f), 12f, Image.Type.Tiled);
			MenuArt.Rivets(rectTransform, 19f, 14f);
			MenuArt.At(rectTransform, "Liston", UISprites.Solid, UIKit.Ochre, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -3f), new Vector2(120f, 4f));
			MenuArt.At(rectTransform, "Peligro", UISprites.Stripes, new Color(0.98f, 0.66f, 0.14f, 0.9f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, -2f), new Vector2(150f, 9f), Image.Type.Tiled);
			return rectTransform;
		}

		private void BuildJoin()
		{
			joinPanel = Panel("Union");
			Vector2 tl = new Vector2(0f, 1f);
			RectTransform p = UIKit.Plate(joinPanel, "Panel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 10f), new Vector2(620f, 650f), MenuArt.Fondo, UIKit.Ochre);
			MenuArt.Frame(p, UIKit.Ochre, hazard: true, 96f);
			Text text = UIKit.Txt(p, "Titulo", "VERSUS LOCAL", 54, UIKit.Ink, TextAnchor.MiddleLeft, heading: true);
			UIKit.Place(text.rectTransform, tl, tl, new Vector2(32f, -20f), new Vector2(556f, 70f));
			UIKit.AddShadow(text, 3f, 0.85f);
			Line("Instruccion", "Cada jugador pulsa <b>ACEPTAR</b> en su propio dispositivo.", 24, UIKit.Ink, -114f, 34f, 18);
			for (int i = 0; i < 2; i++)
			{
				joinCards[i] = BuildJoinCard(p, i, -160f - (float)i * 168f);
			}
			joinStatus = Line("Estado", "", 22, UIKit.Ink, -500f, 56f, 16);
			joinBack = Line("Volver", "", 20, UIKit.Dim, -562f, 62f, 15);
			Text Line(string name, string text3, int size, Color c, float y, float h, int min)
			{
				Text text2 = UIKit.Txt(p, name, text3, size, c, TextAnchor.MiddleLeft);
				UIKit.Place(text2.rectTransform, tl, tl, new Vector2(32f, y), new Vector2(556f, h));
				UIKit.Fit(text2, min);
				return text2;
			}
		}

		private JoinCard BuildJoinCard(RectTransform parent, int i, float y)
		{
			Vector2 vector = new Vector2(0f, 1f);
			JoinCard joinCard = new JoinCard
			{
				accent = ((i == 0) ? UIKit.Ochre : UIKit.Cyan)
			};
			RectTransform rectTransform = UIKit.Rect(parent, "Plaza" + i, vector, vector, new Vector2(32f, y), new Vector2(556f, 154f));
			UIKit.Img(rectTransform, new Color(0.13f, 0.155f, 0.19f, 0.97f), MenuArt.Button, Image.Type.Sliced);
			joinCard.edge = MenuArt.Fill(rectTransform, "Filo", UISprites.ChamferLine, joinCard.accent);
			MenuArt.At(rectTransform, "Marca", UISprites.Solid, joinCard.accent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 130f));
			UIKit.Place(UIKit.Txt(rectTransform, "Jugador", "JUGADOR " + (i + 1), 26, joinCard.accent, TextAnchor.MiddleLeft, heading: true).rectTransform, vector, vector, new Vector2(28f, -14f), new Vector2(260f, 34f));
			joinCard.device = UIKit.Txt(rectTransform, "Dispositivo", "", 32, UIKit.Ink, TextAnchor.MiddleLeft, heading: true);
			UIKit.Place(joinCard.device.rectTransform, vector, vector, new Vector2(28f, -54f), new Vector2(286f, 44f));
			UIKit.Fit(joinCard.device, 18);
			joinCard.state = UIKit.Txt(rectTransform, "Listo", "", 48, UIKit.Dim, TextAnchor.MiddleRight, heading: true);
			UIKit.Place(joinCard.state.rectTransform, Vector2.one, Vector2.one, new Vector2(-22f, -22f), new Vector2(216f, 70f));
			UIKit.Fit(joinCard.state, 28);
			UIKit.Rule(rectTransform, "Filete", vector, vector, new Vector2(28f, -105f), 506f, new Color(1f, 1f, 1f, 0.12f));
			joinCard.hint = UIKit.Txt(rectTransform, "Pista", "", 22, UIKit.Dim, TextAnchor.MiddleLeft);
			UIKit.Place(joinCard.hint.rectTransform, vector, vector, new Vector2(28f, -110f), new Vector2(506f, 36f));
			UIKit.Fit(joinCard.hint, 15);
			return joinCard;
		}

		private void BuildRobots()
		{
			robotsPanel = Panel("Robots");
			Header(robotsPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(780f, 120f));
			modeTitle = UIKit.Txt(robotsPanel, "Modo", "", 48, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
			UIKit.Place(modeTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(900f, 60f));
			UIKit.Fit(modeTitle, 30);
			UIKit.AddShadow(modeTitle, 3f);
			Image image = UIKit.Img(robotsPanel, "FondoPaso", new Color(0f, 0f, 0f, 0.5f), UISprites.Chamfer, Image.Type.Sliced);
			UIKit.Place(image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(700f, 36f));
			image.raycastTarget = false;
			stepText = UIKit.Txt(robotsPanel, "Paso", "", 25, UIKit.Ochre, TextAnchor.MiddleCenter, heading: true);
			UIKit.Place(stepText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(680f, 36f));
			UIKit.Fit(stepText, 18);
			UIKit.AddShadow(stepText);
			selectView = new RobotSelectView();
			selectView.Build(robotsPanel);
			for (int i = 0; i < 2; i++)
			{
				RectTransform rectTransform = UIKit.Rect(robotsPanel, "Marca" + i, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(320f, 70f));
				Text text = UIKit.Txt(rectTransform, "Texto", "", 34, UIKit.Ink, TextAnchor.LowerCenter, heading: true);
				UIKit.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(320f, 44f));
				UIKit.AddShadow(text, 2f, 0.9f);
				Image image2 = UIKit.Img(rectTransform, "Flecha", UIKit.Ink, UISprites.Arrow);
				UIKit.Place(image2.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(20f, 20f));
				image2.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
				tags[i] = rectTransform;
				tagTexts[i] = text;
				rectTransform.gameObject.SetActive(value: false);
			}
		}

		private void BuildColumn(int i, RobotData rd)
		{
			bool flag = i == 1;
			Vector2 vector = new Vector2(flag ? 1f : 0f, 1f);
			Color color = ((rd.colorAcento.a > 0.01f) ? rd.colorAcento : (flag ? UIKit.Cyan : UIKit.Ochre));
			color.a = 1f;
			RectTransform col = UIKit.Plate(robotsPanel, "Ficha" + i, vector, vector, new Vector2(flag ? (-40f) : 40f, -136f), new Vector2(400f, 800f), new Color(0.045f, 0.055f, 0.07f, 0.96f), color);
			MenuArt.Frame(col, color);
			Vector2 tl = new Vector2(0f, 1f);
			Color color2 = new Color(1f, 1f, 1f, 0.12f);
			roleTexts[i] = T("Rol", "", 22, UIKit.Dim, -18f, 30f, 16, head: true, TextAnchor.MiddleLeft);
			UIKit.AddShadow(T("Nombre", (rd.nombre != null) ? rd.nombre.ToUpperInvariant() : rd.id, 54, UIKit.Ink, -52f, 66f, 34, head: true, TextAnchor.MiddleLeft), 3f);
			T("Origen", rd.origen, 19, UIKit.Dim, -122f, 48f, 15).fontStyle = FontStyle.Italic;
			UIKit.Rule(col, "Filete1", tl, tl, new Vector2(24f, -180f), 352f, color2);
			T("Estilo", rd.estilo, 21, UIKit.Ink, -194f, 166f, 15).lineSpacing = 1.05f;
			UIKit.Rule(col, "Filete2", tl, tl, new Vector2(24f, -372f), 352f, color2);
			T("Atributos", "ATRIBUTOS", 18, UIKit.Ochre, -384f, 24f, 14, head: true, TextAnchor.MiddleLeft);
			string[] array = new string[4] { "Potencia", "Velocidad", "Alcance", "Resistencia" };
			int[] array2 = new int[4] { rd.potencia, rd.velocidad, rd.alcanceUI, rd.resistencia };
			for (int j = 0; j < 4; j++)
			{
				float num = -414f - (float)j * 36f;
				Text text = UIKit.Txt(col, "Dato" + j, array[j], 21, UIKit.Dim, TextAnchor.MiddleLeft);
				UIKit.Place(text.rectTransform, tl, tl, new Vector2(24f, num), new Vector2(160f, 36f));
				UIKit.Fit(text, 15);
				int num2 = Mathf.Clamp(array2[j], 1, 5);
				for (int k = 0; k < 5; k++)
				{
					bool flag2 = k < num2;
					UIKit.Place(UIKit.Img(col, "Tuerca", flag2 ? color : UIKit.Faint, flag2 ? UISprites.Nut : UISprites.NutEmpty).rectTransform, tl, new Vector2(0f, 0.5f), new Vector2(192f + (float)k * 34f, num - 18f), new Vector2(26f, 26f));
				}
			}
			float num3 = -558f;
			UIKit.Rule(col, "Filete3", tl, tl, new Vector2(24f, num3 - 10f), 352f, color2);
			SuperData super = rd.super;
			T("SuperTitulo", "SÚPER", 18, UIKit.Ochre, num3 - 22f, 24f, 14, head: true, TextAnchor.MiddleLeft);
			T("SuperNombre", (super != null) ? super.nombre : "", 32, UIKit.Ink, num3 - 48f, 44f, 22, head: true, TextAnchor.MiddleLeft);
			T("SuperResumen", (super != null && !string.IsNullOrEmpty(super.resumen)) ? super.resumen : rd.descripcion, 20, UIKit.Dim, num3 - 98f, 800f + num3 - 98f - 20f, 14).lineSpacing = 1.05f;
			columnVeils[i] = MenuArt.Fill(col, "Velo", UISprites.Chamfer, new Color(0.03f, 0.04f, 0.055f, 0f));
			roleTexts[i].rectTransform.SetAsLastSibling();
			Text T(string name, string text3, int size, Color c, float y, float h, int min, bool head = false, TextAnchor align = TextAnchor.UpperLeft)
			{
				Text text2 = UIKit.Txt(col, name, text3 ?? "", size, c, align, head);
				UIKit.Place(text2.rectTransform, tl, tl, new Vector2(24f, y), new Vector2(352f, h));
				UIKit.Fit(text2, min);
				return text2;
			}
		}

		private void BuildArena()
		{
			arenaPanel = Panel("Arenas");
			UIKit.Fill(UIKit.Img(arenaPanel, "Velo", new Color(0f, 0f, 0f, 0.35f)).rectTransform);
			Header(arenaPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -58f), new Vector2(750f, 142f));
			arenaTitle = UIKit.Txt(arenaPanel, "Titulo", "ARENA", 56, UIKit.Ink, TextAnchor.UpperLeft, heading: true);
			UIKit.Place(arenaTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -78f), new Vector2(800f, 70f));
			UIKit.AddShadow(arenaTitle, 3f);
			arenaSub = UIKit.Txt(arenaPanel, "Sub", "", 26, UIKit.Ochre, TextAnchor.UpperLeft, heading: true);
			UIKit.Place(arenaSub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -150f), new Vector2(720f, 40f));
			UIKit.Fit(arenaSub, 18);
			arenaList = new MenuList(arenaPanel, 580f, 62f)
			{
				intro = true
			};
			UIKit.Place(arenaList.root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -222f), arenaList.root.sizeDelta);
			arenaList.changed = (MenuList.Item _) =>
			{
				OnArenaHover();
			};
			arenaList.back = BackFromArena;
			RectTransform rectTransform = UIKit.Plate(arenaPanel, "Vista", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-80f, 70f), new Vector2(912f, 520f), new Color(0.02f, 0.02f, 0.02f, 0.95f), UIKit.Ochre);
			MenuArt.Frame(rectTransform, UIKit.Ochre, hazard: false);
			RectTransform rectTransform2 = UIKit.Stretch(rectTransform, "Imagen");
			rectTransform2.offsetMin = new Vector2(24f, 17f);
			rectTransform2.offsetMax = new Vector2(-24f, -17f);
			arenaImage = rectTransform2.gameObject.AddComponent<RawImage>();
			arenaImage.raycastTarget = false;
			MenuArt.Fill(rectTransform2, "Bisel", UISprites.ChamferLine, new Color(0.7f, 0.8f, 0.9f, 0.35f));
			MenuArt.Frame(UIKit.Plate(arenaPanel, "Ficha", new Vector2(1f, 0.5f), new Vector2(1f, 1f), new Vector2(-80f, -200f), new Vector2(912f, 184f), MenuArt.Fondo, UIKit.Ochre), UIKit.Ochre, hazard: false);
			arenaName = UIKit.Txt(arenaPanel, "NombreArena", "", 40, UIKit.Ink, TextAnchor.MiddleLeft, heading: true);
			UIKit.Place(arenaName.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 1f), new Vector2(-112f, -210f), new Vector2(848f, 52f));
			UIKit.Fit(arenaName, 26);
			arenaInfo = UIKit.Txt(arenaPanel, "Descripcion", "", 25, new Color(0.8f, 0.84f, 0.88f), TextAnchor.UpperLeft);
			UIKit.Place(arenaInfo.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 1f), new Vector2(-112f, -266f), new Vector2(848f, 104f));
			arenaInfo.lineSpacing = 1.08f;
			UIKit.Fit(arenaInfo, 17);
		}

		private void BuildHints()
		{
			hintLeft = UIKit.Txt(canvas.transform, "Pista", "", 24, UIKit.Dim, TextAnchor.LowerLeft, heading: true);
			UIKit.Place(hintLeft.rectTransform, Vector2.zero, Vector2.zero, new Vector2(92f, 32f), new Vector2(1500f, 44f));
			UIKit.Fit(hintLeft, 16);
			UIKit.AddShadow(hintLeft);
			hintRight = UIKit.Txt(canvas.transform, "PistaJ2", "", 24, UIKit.Dim, TextAnchor.LowerRight, heading: true);
			UIKit.Place(hintRight.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 32f), new Vector2(860f, 44f));
			UIKit.Fit(hintRight, 16);
			UIKit.AddShadow(hintRight);
		}

		private void HideAll()
		{
			mainPanel.gameObject.SetActive(value: false);
			joinPanel.gameObject.SetActive(value: false);
			robotsPanel.gameObject.SetActive(value: false);
			arenaPanel.gameObject.SetActive(value: false);
			openedFrame = Time.frameCount;
			hintKey = int.MinValue;
			for (int i = 0; i < 2; i++)
			{
				tagShown[i] = false;
				if (tags[i] != null)
				{
					tags[i].gameObject.SetActive(value: false);
				}
			}
		}

		private void Open(RectTransform panel, bool sides)
		{
			panel.gameObject.SetActive(value: true);
			fadeGroup = panel.GetComponent<CanvasGroup>();
			if (fadeGroup != null)
			{
				fadeGroup.alpha = 0f;
			}
			bgLeft.enabled = true;
			bgLeft.rectTransform.sizeDelta = new Vector2(sides ? 480f : 950f, 0f);
			bgRight.enabled = sides;
			bgTop.enabled = sides;
		}

		public void ShowMain()
		{
			HideAll();
			Shown = Pantalla.Principal;
			quick = false;
			step = 0;
			InputHub.I.SetupSingle();
			joined[0] = (joined[1] = null);
			Open(mainPanel, sides: false);
			ResetExit();
			mainList.MarkOpened();
			mainList.Refresh();
			OnMainChanged();
			SetStage(HangarStage.Plano.Principal);
		}

		public void ShowJoin()
		{
			HideAll();
			Shown = Pantalla.Union;
			mode = MatchMode.VersusLocal;
			quick = false;
			joined[0] = (joined[1] = null);
			InputHub.I.SetupSingle();
			Open(joinPanel, sides: false);
			joinKey = int.MinValue;
			RefreshJoinText();
			SetStage(HangarStage.Plano.Principal);
		}

		public void ShowRobots()
		{
			HideAll();
			Shown = Pantalla.Robots;
			confirmed[0] = (confirmed[1] = false);
			step = 0;
			Open(robotsPanel, sides: true);
			bool num = mode == MatchMode.VersusLocal;
			cursor[0] = Mathf.Max(0, IndexOf(picks[0]));
			picks[0] = RobotId(cursor[0]);
			if (num)
			{
				cursor[1] = Mathf.Max(0, IndexOf(picks[1]));
			}
			else
			{
				if (quick || IndexOf(picks[1]) < 0)
				{
					picks[1] = OtherId(picks[0]);
				}
				cursor[1] = Mathf.Max(0, IndexOf(picks[1]));
			}
			picks[1] = RobotId(cursor[1]);
			Mouse current = Mouse.current;
			if (current != null)
			{
				lastMouse = current.position.ReadValue();
			}
			RefreshRobotsUI();
			SetStage(HangarStage.Plano.Seleccion);
		}

		private void ShowRivalStep()
		{
			ShowRobots();
			step = 1;
			confirmed[0] = true;
			cursor[1] = Mathf.Max(0, IndexOf((Session.Robots != null && Session.Robots.Length > 1) ? Session.Robots[1] : picks[1]));
			picks[1] = RobotId(cursor[1]);
			RefreshRobotsUI();
			UpdateFocus();
		}

		public void ShowArena()
		{
			HideAll();
			Shown = Pantalla.Arena;
			Session.Robots = new string[2]
			{
				picks[0],
				picks[1]
			};
			Open(arenaPanel, sides: false);
			bgLeft.enabled = false;
			BuildArenaRows();
			arenaList.slot = ((mode == MatchMode.VersusLocal) ? (-1) : 0);
			arenaList.MarkOpened();
			arenaList.Refresh();
			arenaTitle.text = "ARENA";
			string text = RobotName(picks[0]) + " contra " + RobotName(picks[1]);
			arenaSub.text = ((mode == MatchMode.VersusLocal) ? ("Versus local · " + text) : ((mode == MatchMode.Entrenamiento) ? ("Paso 3 de 3 · " + RobotName(picks[0]) + " contra el muñeco " + RobotName(picks[1])) : ("Paso 3 de 3 · " + text)));
			OnArenaHover();
			SetStage(HangarStage.Plano.Arena);
		}

		private void OpenSettings()
		{
			HideAll();
			Shown = Pantalla.Ajustes;
			bgLeft.enabled = true;
			bgLeft.rectTransform.sizeDelta = new Vector2(1000f, 0f);
			bgRight.enabled = false;
			bgTop.enabled = false;
			fadeGroup = null;
			SetStage(HangarStage.Plano.Ajustes);
			settings.Open(ShowMain);
		}

		private void SetStage(HangarStage.Plano plano)
		{
			if (!(stage == null))
			{
				stage.SetPlano(plano);
				UpdateFocus();
			}
		}

		private void UpdateFocus()
		{
			if (!(stage == null))
			{
				if (Shown != Pantalla.Robots)
				{
					stage.Showcase();
				}
				else if (mode == MatchMode.VersusLocal)
				{
					stage.Select(cursor[0], cursor[1]);
				}
				else
				{
					stage.Select(cursor[0], (step == 0) ? IndexOf(picks[1]) : cursor[1]);
				}
			}
		}

		private void StartQuick()
		{
			quick = true;
			mode = MatchMode.VersusIA;
			picks[0] = LastRobot();
			picks[1] = OtherId(picks[0]);
			ShowRobots();
		}

		private void StartVersusAI()
		{
			quick = false;
			mode = MatchMode.VersusIA;
			picks[0] = LastRobot();
			picks[1] = OtherId(picks[0]);
			ShowRobots();
		}

		private void StartTraining()
		{
			quick = false;
			mode = MatchMode.Entrenamiento;
			picks[0] = LastRobot();
			picks[1] = OtherId(picks[0]);
			ShowRobots();
		}

		private void ExitPressed()
		{
			if (!exitArmed)
			{
				exitArmed = true;
				mainList.items[5].text.text = "SALIR · PULSA OTRA VEZ";
			}
			else
			{
				Application.Quit();
			}
		}

		private void ResetExit()
		{
			if (exitArmed)
			{
				exitArmed = false;
				mainList.items[5].text.text = "SALIR";
			}
		}

		private void FocusExit()
		{
			if (mainList.index != 5)
			{
				mainList.index = 5;
				mainList.MarkDirty();
				OnMainChanged();
			}
		}

		private void OnMainChanged()
		{
			if (mainList.index != 5)
			{
				ResetExit();
			}
			helpText.text = (exitArmed ? "Pulsa Aceptar otra vez para cerrar el juego." : (mainList.Selected?.help ?? ""));
		}

		private void TickJoin()
		{
			int num = JoinPadsKey();
			if (num != joinPadsKey)
			{
				joinPadsKey = num;
				AutoFillJoin();
			}
			Keyboard current = Keyboard.current;
			if (current != null && current.added)
			{
				if (current.enterKey.wasPressedThisFrame || current.numpadEnterKey.wasPressedThisFrame || current.spaceKey.wasPressedThisFrame || current.jKey.wasPressedThisFrame)
				{
					JoinAccept(current);
				}
				else if (current.escapeKey.wasPressedThisFrame || current.backspaceKey.wasPressedThisFrame)
				{
					JoinBack(current);
				}
			}
			ReadOnlyArray<Gamepad> all = Gamepad.all;
			for (int i = 0; i < all.Count; i++)
			{
				if (Shown != Pantalla.Union)
				{
					break;
				}
				Gamepad gamepad = all[i];
				if (gamepad.buttonSouth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame)
				{
					JoinAccept(gamepad);
				}
				else if (gamepad.buttonEast.wasPressedThisFrame)
				{
					JoinBack(gamepad);
				}
			}
			if (Shown == Pantalla.Union)
			{
				if (joinReady[0] && joinReady[1] && joined[0] != null && joined[1] != null && joined[0] != joined[1])
				{
					AudioHub.I.Play2D("UI_Aceptar", 0.9f, 1.2f);
					InputHub.I.SetupVersus(joined[0], joined[1]);
					ShowRobots();
				}
				else
				{
					RefreshJoinText();
				}
			}
		}

		private static int JoinPadsKey()
		{
			int num = 17;
			ReadOnlyArray<Gamepad> all = Gamepad.all;
			for (int i = 0; i < all.Count; i++)
			{
				num = num * 31 + all[i].deviceId;
			}
			return num * 31 + all.Count;
		}

		private void JoinAccept(InputDevice d)
		{
			int num = ((joined[0] != d) ? ((joined[1] == d) ? 1 : (-1)) : 0);
			if (num >= 0)
			{
				if (!joinReady[num])
				{
					joinReady[num] = true;
					AudioHub.I.Play2D("UI_Aceptar", 0.9f, (num == 0) ? 1f : 1.1f);
					AutoFillJoin();
				}
				return;
			}
			for (int i = 0; i < 2; i++)
			{
				if (!joinReady[i])
				{
					joined[i] = d;
					joinReady[i] = true;
					AudioHub.I.Play2D("UI_Aceptar", 0.9f, (i == 0) ? 1f : 1.1f);
					AutoFillJoin();
					break;
				}
			}
		}

		private void JoinBack(InputDevice d)
		{
			AudioHub.I.Play2D("UI_Volver", 0.8f);
			int num = ((joined[0] != d) ? ((joined[1] == d) ? 1 : (-1)) : 0);
			if (num >= 0 && joinReady[num])
			{
				joinReady[num] = false;
				AutoFillJoin();
			}
			else if (joinReady[0] || joinReady[1])
			{
				joinReady[0] = (joinReady[1] = false);
				AutoFillJoin();
			}
			else
			{
				ShowMain();
			}
		}

		private void AutoFillJoin()
		{
			for (int i = 0; i < 2; i++)
			{
				if (joined[i] != null && !joined[i].added)
				{
					joined[i] = null;
					joinReady[i] = false;
				}
			}
			InputDevice d = (joinReady[0] ? joined[0] : null);
			InputDevice d2 = (joinReady[1] ? joined[1] : null);
			if (!joinReady[0] || !joinReady[1])
			{
				InputHub.AutoPair(ref d, ref d2);
			}
			joined[0] = d;
			joined[1] = d2;
			if (joined[0] != null && joined[0] == joined[1])
			{
				joined[1] = null;
				joinReady[1] = false;
			}
		}

		private void RefreshJoinText()
		{
			if (joinKey == int.MinValue)
			{
				joinReady[0] = (joinReady[1] = false);
				joinPadsKey = JoinPadsKey();
				AutoFillJoin();
			}
			int num = 17;
			for (int i = 0; i < 2; i++)
			{
				num = num * 7919 + ((joined[i] != null) ? (joined[i].deviceId + 1) : 0) * 4 + (joinReady[i] ? 1 : 0);
			}
			num = num * 31 + joinPadsKey;
			if (num != joinKey)
			{
				joinKey = num;
				for (int j = 0; j < 2; j++)
				{
					JoinCard joinCard = joinCards[j];
					InputDevice inputDevice = joined[j];
					bool flag = inputDevice != null && joinReady[j];
					joinCard.device.text = ((inputDevice != null) ? BindingLabels.DeviceTitle(inputDevice) : "SIN MANDO");
					joinCard.device.color = ((inputDevice != null) ? UIKit.Ink : UIKit.Dim);
					joinCard.state.text = (flag ? "LISTO" : "ESPERANDO");
					joinCard.state.color = (flag ? UIKit.Good : ((inputDevice != null) ? UIKit.Dim : UIKit.Faint));
					joinCard.hint.text = ((inputDevice == null) ? "Conecta un mando para jugar." : (flag ? (BindingLabels.BackKey(inputDevice) + " para cambiar") : ("Pulsa <b>ACEPTAR</b> (" + BindingLabels.AcceptKey(inputDevice) + ") para entrar")));
					joinCard.edge.color = (flag ? UIKit.Good : new Color(joinCard.accent.r, joinCard.accent.g, joinCard.accent.b, (inputDevice != null) ? 0.55f : 0.2f));
				}
				int count = Gamepad.all.Count;
				joinStatus.text = count switch
				{
					1 => "1 mando conectado: teclado + mando.", 
					0 => "Ningún mando conectado: el jugador 2 necesita un mando.", 
					_ => count + " mandos conectados: un mando cada uno, o teclado + mando si alguien pulsa Intro.", 
				};
				string text = ((count > 0) ? BindingLabels.BackKey(Gamepad.all[0]) : BindingLabels.Pad("buttonEast", PadFamily.Generico));
				joinBack.text = "Volver (Esc, o " + text + " en el mando) quita el LISTO; sin nadie listo, vuelve al menú.";
			}
		}

		private static int IndexOf(string id)
		{
			GameCatalog i = GameCatalog.I;
			int num = ((i != null) ? i.IndexOfRobot(id) : (-1));
			if (num >= RobotCount)
			{
				return -1;
			}
			return num;
		}

		private string RobotId(int i)
		{
			GameCatalog i2 = GameCatalog.I;
			if (i2 == null || i < 0 || i >= i2.robots.Length || i2.robots[i] == null)
			{
				return picks[0];
			}
			return i2.robots[i].id;
		}

		private static string OtherId(string id)
		{
			GameCatalog i = GameCatalog.I;
			RobotData robotData = ((i != null) ? i.Other(id) : null);
			if (!(robotData != null))
			{
				return id;
			}
			return robotData.id;
		}

		private static string RobotName(string id)
		{
			GameCatalog i = GameCatalog.I;
			RobotData robotData = ((i != null) ? i.Robot(id) : null);
			if (!(robotData != null))
			{
				return id;
			}
			return robotData.nombre;
		}

		private string LastRobot()
		{
			string ultimoRobot = SettingsStore.Data.ultimoRobot;
			if (IndexOf(ultimoRobot) >= 0)
			{
				return ultimoRobot;
			}
			if (IndexOf(picks[0]) >= 0)
			{
				return picks[0];
			}
			return RobotId(0);
		}

		private void TickRobots()
		{
			if (mode == MatchMode.VersusLocal)
			{
				for (int i = 0; i < 2; i++)
				{
					if (Shown != Pantalla.Robots)
					{
						break;
					}
					if (launching)
					{
						break;
					}
					TickSlot(i, i);
				}
			}
			else
			{
				TickSlot(0, (step != 0) ? 1 : 0);
			}
			if (Shown == Pantalla.Robots && !launching)
			{
				TickMouse();
			}
		}

		private void TickSlot(int slot, int c)
		{
			InputHub i = InputHub.I;
			Vector2Int vector2Int = i.NavStep(slot);
			if (!confirmed[c])
			{
				int columns = (selectView != null) ? selectView.Columns : RobotCount;
				bool rows = columns < RobotCount;
				int num = ((vector2Int.x != 0) ? vector2Int.x : ((vector2Int.y == 0) ? 0 : (rows ? ((0 - vector2Int.y) * columns) : (0 - vector2Int.y))));
				if (num != 0)
				{
					MoveCursor(c, num);
				}
			}
			if (i.WasPressed(slot, "Aceptar"))
			{
				if (!confirmed[c])
				{
					Confirm(c);
				}
			}
			else if (i.WasPressed(slot, "Volver"))
			{
				Back(c);
			}
		}

		private void MoveCursor(int c, int dir)
		{
			int robotCount = RobotCount;
			if (robotCount > 1)
			{
				SetCursor(c, (cursor[c] + dir + robotCount) % robotCount);
			}
		}

		private void SetCursor(int c, int index)
		{
			if (cursor[c] != index)
			{
				cursor[c] = index;
				picks[c] = RobotId(index);
				if (quick && c == 0)
				{
					picks[1] = OtherId(picks[0]);
				}
				AudioHub.I.Play2D("UI_Mover", 0.55f, (c == 0) ? 1f : 1.08f);
				RefreshRobotsUI();
			}
		}

		private void Confirm(int c)
		{
			bool flag = mode == MatchMode.VersusLocal;
			picks[c] = RobotId(cursor[c]);
			confirmed[c] = true;
			RobotData robotData = ((GameCatalog.I != null) ? GameCatalog.I.Robot(picks[c]) : null);
			string text = ((robotData != null) ? ("UI_Robot_" + robotData.prefijoSonido) : null);
			if (text != null && AudioHub.I.Has(text))
			{
				AudioHub.I.Play2D(text, (quick && !flag) ? 0.5f : 0.85f);
			}
			else
			{
				AudioHub.I.Play2D("UI_Aceptar", 0.85f);
			}
			if (stage != null)
			{
				stage.Celebrate(c);
			}
			if (c == 0)
			{
				SaveLastRobot();
			}
			if (flag)
			{
				if (confirmed[0] && confirmed[1])
				{
					GoArena();
				}
				else
				{
					RefreshRobotsUI();
				}
			}
			else if (quick)
			{
				picks[1] = OtherId(picks[0]);
				LaunchQuick();
			}
			else if (step == 0)
			{
				step = 1;
				confirmed[1] = false;
				cursor[1] = Mathf.Max(0, IndexOf(OtherId(picks[0])));
				picks[1] = RobotId(cursor[1]);
				RefreshRobotsUI();
			}
			else
			{
				GoArena();
			}
		}

		private void Back(int c)
		{
			AudioHub.I.Play2D("UI_Volver", 0.8f);
			if (mode == MatchMode.VersusLocal)
			{
				if (confirmed[c])
				{
					confirmed[c] = false;
					RefreshRobotsUI();
				}
				else
				{
					ShowJoin();
				}
			}
			else if (step == 1)
			{
				step = 0;
				confirmed[0] = (confirmed[1] = false);
				RefreshRobotsUI();
			}
			else
			{
				ShowMain();
			}
		}

		private void TickMouse()
		{
			Mouse current = Mouse.current;
			if (current == null || stage == null)
			{
				return;
			}
			bool flag = mode == MatchMode.VersusLocal;
			int num = (flag ? ((!(joined[0] is Keyboard)) ? ((joined[1] is Keyboard) ? 1 : (-1)) : 0) : 0);
			if (num < 0)
			{
				return;
			}
			int num2 = (flag ? num : ((step != 0) ? 1 : 0));
			Vector2 vector = current.position.ReadValue();
			bool flag2 = (vector - lastMouse).sqrMagnitude > 1f;
			lastMouse = vector;
			int cell = (selectView != null) ? selectView.CellAt(vector, null) : (-1);
			if (cell >= 0 && !confirmed[num2])
			{
				if (flag2 && cursor[num2] != cell)
				{
					SetCursor(num2, cell);
				}
				if (current.leftButton.wasPressedThisFrame)
				{
					SetCursor(num2, cell);
					Confirm(num2);
					return;
				}
			}
			if (stage.ScreenRect(num2, out var r) && r.Contains(vector) && !confirmed[num2] && current.leftButton.wasPressedThisFrame)
			{
				Confirm(num2);
				return;
			}
			if (current.rightButton.wasPressedThisFrame)
			{
				Back(num2);
			}
		}

		private void GoArena()
		{
			Session.Robots = new string[2]
			{
				picks[0],
				picks[1]
			};
			ShowArena();
		}

		private void SaveLastRobot()
		{
			SettingsData data = SettingsStore.Data;
			if (!(data.ultimoRobot == picks[0]))
			{
				data.ultimoRobot = picks[0];
				SettingsStore.Save();
			}
		}

		private void RefreshRobotsUI()
		{
			bool flag = mode == MatchMode.VersusLocal;
			if (flag)
			{
				modeTitle.text = "VERSUS LOCAL";
				stepText.text = ((confirmed[0] && confirmed[1]) ? "¡Listos!" : "Cada jugador elige con su dispositivo");
			}
			else if (quick)
			{
				modeTitle.text = "PELEA RÁPIDA";
				stepText.text = "Elige tu robot · la IA lleva el otro";
			}
			else
			{
				bool flag2 = mode == MatchMode.Entrenamiento;
				modeTitle.text = (flag2 ? "ENTRENAMIENTO" : "CONTRA LA IA");
				stepText.text = ((step == 0) ? "Paso 1 de 3 · Elige tu robot" : (flag2 ? "Paso 2 de 3 · Elige el robot del muñeco" : "Paso 2 de 3 · Elige el robot de la IA"));
			}
			bool single = !flag;
			bool rivalChosen = single && step == 1;
			bool training = mode == MatchMode.Entrenamiento;
			string rivalTag = (training ? "MUÑECO" : "IA");
			string rivalRole = (training ? "<color=#C9C4B8>MUÑECO</color>" : "<color=#C9C4B8>IA</color>");
			bool readyA = confirmed[0] || rivalChosen;
			int rivalIndex = ((flag || rivalChosen) ? cursor[1] : IndexOf(picks[1]));
			GameCatalog catalog = GameCatalog.I;
			RobotData leftData = (catalog != null) ? catalog.Robot(RobotId(cursor[0])) : null;
			RobotData rightData = (catalog != null && rivalIndex >= 0) ? catalog.Robot(RobotId(rivalIndex)) : null;
			string leftRole = Role("<color=#E69A2A>JUGADOR 1</color>", readyA);
			string rightRole;
			bool rightDim = false;
			if (flag)
			{
				rightRole = Role("<color=#66CCE0>JUGADOR 2</color>", confirmed[1]);
			}
			else if (quick)
			{
				rightRole = rivalRole + "  <color=#66645C>· automático</color>";
			}
			else if (step == 0)
			{
				rightRole = rivalRole + "  <color=#66645C>· después</color>";
				rightDim = true;
			}
			else
			{
				rightRole = rivalRole;
			}
			if (selectView != null)
			{
				selectView.ShowCard(0, leftData, leftRole, dim: false);
				selectView.ShowCard(1, rightData, rightRole, rightDim);
				int gridB = (flag || quick || rivalChosen) ? rivalIndex : (-1);
				selectView.ShowCursors(cursor[0], "J1", readyA, gridB, flag ? "J2" : rivalTag, flag ? confirmed[1] : false);
			}
			string tag0 = (readyA ? "<color=#E69A2A>J1</color> <color=#99DB61>LISTO</color>" : "<color=#E69A2A>J1</color>");
			string tag1 = (flag ? (confirmed[1] ? "<color=#66CCE0>J2</color> <color=#99DB61>LISTO</color>" : "<color=#66CCE0>J2</color>") : ("<color=#C9C4B8>" + rivalTag + "</color>"));
			string[] pedTags = new string[2] { tag0, tag1 };
			for (int i = 0; i < 2; i++)
			{
				tagShown[i] = true;
				if (tagTexts[i] != null && tagTexts[i].text != pedTags[i])
				{
					tagTexts[i].text = pedTags[i];
				}
			}
			hintKey = int.MinValue;
			UpdateFocus();
		}

		private static string Role(string who, bool ready)
		{
			if (!ready)
			{
				return who;
			}
			return who + "  <color=#99DB61>LISTO</color>";
		}

		private static string Join(string a, string b)
		{
			if (!string.IsNullOrEmpty(a))
			{
				return a + "  <color=#66645C>·</color>  " + b;
			}
			return b;
		}

		private void PlaceTags()
		{
			float num = Mathf.Sin(Time.unscaledTime * 2.4f) * 4f;
			float canvasScale = ((canvas != null) ? canvas.scaleFactor : 1f);
			for (int i = 0; i < 2; i++)
			{
				RectTransform rectTransform = tags[i];
				if (!(rectTransform == null))
				{
					Vector2 vector = default;
					bool flag = tagShown[i] && stage != null && stage.TagPoint(i, canvasScale, out vector);
					if (rectTransform.gameObject.activeSelf != flag)
					{
						rectTransform.gameObject.SetActive(flag);
					}
					if (flag)
					{
						rectTransform.anchoredPosition = new Vector2(vector.x, vector.y + num);
					}
				}
			}
		}

		private void UpdateColumns(float dt)
		{
			if (Shown != Pantalla.Robots)
			{
				return;
			}
			if (stage != null)
			{
				stage.SafeMargin = 464f / Mathf.Max(1f, UIKit.CanvasSize(canvas).x);
			}
			if (selectView != null)
			{
				selectView.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
			}
		}

		private static string DummyName(int i)
		{
			return i switch
			{
				3 => "Ejercicio de un minuto", 
				2 => "Peleando", 
				0 => "Quieto", 
				_ => "En guardia", 
			};
		}

		private void BuildArenaRows()
		{
			arenaList.Clear();
			int num = 0;
			if (mode == MatchMode.VersusIA)
			{
				arenaList.AddValue("Dificultad de la IA", () => SettingsScreen.DifficultyName(SettingsStore.Data.dificultad), AdjustDifficulty, "Fácil deja huecos y reacciona tarde; Difícil castiga cada fallo. Se guarda en los ajustes.");
				arenaRows[num++] = -1;
			}
			else if (mode == MatchMode.Entrenamiento)
			{
				arenaList.AddValue("Muñeco", () => DummyName(dummyChoice), (int x) =>
				{
					dummyChoice = (dummyChoice + x + 4) % 4;
				}, "Quieto, en guardia, peleando o el ejercicio guiado de un minuto. En la arena se cambia con el menú de pausa.");
				arenaRows[num++] = -1;
			}
			GameCatalog i = GameCatalog.I;
			int index = num;
			if (i != null)
			{
				for (int num2 = 0; num2 < i.arenas.Length; num2++)
				{
					if (num >= arenaRows.Length)
					{
						break;
					}
					ArenaDef arenaDef = i.arenas[num2];
					if (arenaDef != null)
					{
						string id = arenaDef.id;
						arenaList.Add((arenaDef.nombre != null) ? arenaDef.nombre.ToUpperInvariant() : id, () =>
						{
							Launch(id);
						}, arenaDef.descripcion);
						if (id == Session.ArenaId)
						{
							index = num;
						}
						arenaRows[num++] = num2;
					}
				}
			}
			arenaList.index = index;
			arenaHover = Mathf.Max(0, (i != null) ? i.IndexOfArena(Session.ArenaId) : 0);
		}

		private void AdjustDifficulty(int x)
		{
			SettingsData data = SettingsStore.Data;
			data.dificultad = (data.dificultad + x + 3) % 3;
			Session.Difficulty = (AIDifficulty)data.dificultad;
			SettingsStore.Save();
		}

		private void OnArenaHover()
		{
			GameCatalog i = GameCatalog.I;
			if (!(i == null) && i.arenas.Length != 0)
			{
				int index = arenaList.index;
				int num = ((index >= 0 && index < arenaList.items.Count && index < arenaRows.Length) ? arenaRows[index] : (-1));
				if (num >= 0)
				{
					arenaHover = num;
				}
				ArenaDef arenaDef = i.arenas[Mathf.Clamp(arenaHover, 0, i.arenas.Length - 1)];
				if (arenaDef != null)
				{
					arenaName.text = arenaDef.nombre;
					arenaInfo.text = ((num >= 0) ? arenaDef.descripcion : (arenaList.Selected?.help ?? arenaDef.descripcion));
					arenaImage.texture = arenaDef.vista;
					arenaImage.color = ((arenaDef.vista != null) ? Color.white : new Color(0.1f, 0.1f, 0.1f));
				}
			}
		}

		private void BackFromArena()
		{
			if (mode == MatchMode.VersusLocal)
			{
				ShowRobots();
			}
			else
			{
				ShowRivalStep();
			}
		}

		private void LaunchQuick()
		{
			GameCatalog i = GameCatalog.I;
			SettingsData data = SettingsStore.Data;
			ArenaDef arenaDef = ((i != null) ? i.ArenaAt(data.arenaRapida) : null);
			int num = ((!(i != null)) ? 1 : Mathf.Max(1, i.arenas.Length));
			data.arenaRapida = (Mathf.Max(0, data.arenaRapida) + 1) % num;
			Launch((arenaDef != null) ? arenaDef.id : "astillero");
		}

		public void Launch(string arenaId)
		{
			if (launching || SceneLoader.Busy)
			{
				return;
			}
			launching = true;
			SettingsData data = SettingsStore.Data;
			Session.Mode = mode;
			Session.Robots = new string[2]
			{
				picks[0],
				picks[1]
			};
			Session.Difficulty = (quick ? AIDifficulty.Normal : ((AIDifficulty)Mathf.Clamp(data.dificultad, 0, 2)));
			Session.ShowIntro = !quick;
			Session.QuickFight = quick;
			if (mode == MatchMode.Entrenamiento)
			{
				Session.Dummy = ((dummyChoice == 3) ? TrainingDummy.EnGuardia : ((TrainingDummy)Mathf.Clamp(dummyChoice, 0, 2)));
				Session.StartDrill = dummyChoice == 3;
			}
			InputHub i = InputHub.I;
			if (mode == MatchMode.VersusLocal)
			{
				if (joined[0] != null && joined[1] != null)
				{
					i.SetupVersus(joined[0], joined[1]);
				}
				else if (!i.VersusMode)
				{
					i.SetupVersus(null, null);
				}
			}
			else
			{
				i.SetupSingle();
			}
			data.ultimoRobot = picks[0];
			SettingsStore.Save();
			AudioHub.I.Play2D("UI_Partida", 0.8f);
			GameRoot.LoadArena(arenaId);
		}

		public void Configure(MatchMode m, string p1, string p2)
		{
			mode = m;
			quick = false;
			picks[0] = p1;
			picks[1] = p2;
		}

		private void Update()
		{
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			if (fadeGroup != null && fadeGroup.alpha < 1f)
			{
				fadeGroup.alpha = Mathf.MoveTowards(fadeGroup.alpha, 1f, unscaledDeltaTime / 0.2f);
			}
			UpdateColumns(unscaledDeltaTime);
			if (SceneLoader.Busy || launching)
			{
				if (Shown == Pantalla.Principal)
				{
					mainList.Refresh();
				}
				else if (Shown == Pantalla.Arena)
				{
					arenaList.Refresh();
				}
				return;
			}
			if (Time.frameCount != openedFrame)
			{
				switch (Shown)
				{
				case Pantalla.Principal:
					mainList.Tick();
					break;
				case Pantalla.Union:
					TickJoin();
					break;
				case Pantalla.Robots:
					TickRobots();
					break;
				case Pantalla.Arena:
					arenaList.Tick();
					break;
				case Pantalla.Ajustes:
					settings.Tick();
					break;
				}
			}
			UpdateHints();
		}

		private void LateUpdate()
		{
			if (Shown == Pantalla.Robots)
			{
				PlaceTags();
			}
			else if (Shown == Pantalla.Principal)
			{
				PlaceNamePlates();
			}
		}

		private void UpdateHints()
		{
			InputHub i = InputHub.I;
			bool flag = mode == MatchMode.VersusLocal && Shown == Pantalla.Robots;
			string text = i.SchemeFor(0);
			string text2 = (flag ? i.SchemeFor(1) : null);
			int num = (int)Shown * 1000 + ((text == "Mando") ? 100 : 0) + ((text2 == "Mando") ? 200 : 0) + step * 10 + (confirmed[0] ? 1 : 0) + (confirmed[1] ? 2 : 0) + (flag ? 4 : 0);
			if (num == hintKey)
			{
				return;
			}
			hintKey = num;
			string text3 = i.Label(0, "Aceptar");
			string text4 = i.Label(0, "Volver");
			string text5 = ((text == "Mando") ? "Cruceta o stick" : "Flechas");
			string text6 = "";
			string text7 = "";
			switch (Shown)
			{
			case Pantalla.Principal:
				text6 = text5 + " moverse   ·   " + text3 + " aceptar   ·   " + text4 + " ir a Salir";
				break;
			case Pantalla.Robots:
				if (flag)
				{
					text6 = PlayerHint(0);
					text7 = PlayerHint(1);
					break;
				}
				text6 = text5 + " cambiar de robot   ·   " + text3 + " elegir   ·   " + text4 + " volver";
				break;
			case Pantalla.Arena:
				text6 = text3 + " pelear   ·   " + text4 + " volver" + ((mode != MatchMode.VersusLocal) ? "   ·   izquierda/derecha cambia la opción" : "");
				break;
			}
			hintLeft.text = text6;
			hintRight.text = text7;
			hintLeft.rectTransform.sizeDelta = new Vector2(string.IsNullOrEmpty(text7) ? 1500f : 860f, 44f);
		}

		private string PlayerHint(int slot)
		{
			InputHub i = InputHub.I;
			string text = ((slot == 0) ? "J1 · " : "J2 · ") + BindingLabels.DeviceName((joined[slot] != null) ? joined[slot] : i.DeviceFor(slot));
			string text2 = i.Label(slot, "Aceptar");
			string text3 = i.Label(slot, "Volver");
			if (!confirmed[slot])
			{
				return text + "   ·   " + text2 + " elegir   ·   " + text3 + " volver";
			}
			return text + "   <color=#99DB61>LISTO</color>   ·   " + text3 + " cambiar";
		}
	}
}
