using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class PauseMenu : MonoBehaviour
	{
		private const float TitleSpace = 132f;

		private const float HelpSpace = 128f;

		private const float PanelW = 760f;

		private static readonly string[] SheetActions = new string[11]
		{
			"Mover", "Ligero", "Pesado", "Patada", "Tecnica", "Super", "Bloqueo", "Esquiva", "Pausa", "Reiniciar",
			"Zonas"
		};

		private const float SheetW = 1040f;

		private const float SheetRow = 44f;

		private const float SheetTop = -178f;

		private const float SheetMargin = 48f;

		private const float ColAction = 74f;

		private const float ColKey = 450f;

		private const float ColNote = 780f;

		private MatchSetup m;

		private Canvas canvas;

		private RectTransform panel;

		private RectTransform controlsPanel;

		private RectTransform confirmPanel;

		private Text controlsTitle;

		private Text controlsDevice;

		private Text controlsKeyHeader;

		private Text controlsNotes;

		private Text title;

		private Text help;

		private readonly Text[] sheetKeys = new Text[SheetActions.Length];

		private readonly Text[] sheetNotes = new Text[SheetActions.Length];

		private MenuList list;

		private MenuList confirm;

		private SettingsScreen settings;

		private bool open;

		private int openedFrame = -1;

		private int pauser;

		private int helpIndex = -1;

		public bool IsOpen => open;

		public void Init(MatchSetup setup)
		{
			m = setup;
			canvas = UIKit.MakeCanvas("Pausa", 40, base.transform);
			UIKit.Fill(UIKit.Img(canvas.transform, "Oscuro", new Color(0f, 0f, 0f, 0.55f)).rectTransform);
			bool flag = Session.Mode == MatchMode.Entrenamiento;
			float num = (flag ? 56f : 60f);
			panel = UIKit.Plate(canvas.transform, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, flag ? (-40f) : 0f), new Vector2(760f, 720f), MenuArt.Fondo, UIKit.Ochre);
			MenuArt.Frame(panel, UIKit.Ochre, hazard: true, 98f);
			title = UIKit.Row(panel, "Titulo", "PAUSA", 56, UIKit.Ink, TextAnchor.MiddleCenter, -26f, 70f, 48f, heading: true);
			UIKit.Fit(title, 36);
			UIKit.RuleH(panel, "FileteTitulo", -108f, 48f, new Color(UIKit.Ochre.r, UIKit.Ochre.g, UIKit.Ochre.b, 0.55f));
			list = new MenuList(panel, 664f, num, flag ? 30 : 32);
			UIKit.Place(list.root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), list.root.sizeDelta);
			list.Add("Continuar", Close, "Vuelve al combate justo donde estaba.").silent = true;
			if (flag)
			{
				list.Add("Reiniciar posiciones", () =>
				{
					Close(sonido: false);
					if (m.Training != null)
					{
						m.Training.ResetNow();
					}
				}, "Cada robot a su sitio, con vida y energía completas.");
				list.AddValue("Muñeco", () => (!(m.Training != null)) ? "—" : TrainingDirector.DummyName(m.Training.Dummy), (int x) =>
				{
					if (m.Training != null)
					{
						m.Training.CycleDummy(x);
					}
				}, "Quieto, en guardia permanente o peleando con la IA.");
				list.Add("Ejercicio de 1 minuto", () =>
				{
					Close(sonido: false);
					if (m.Training != null)
					{
						m.Training.StartDrill();
					}
				}, "Bloquear, esquivar y contraatacar contra un rival que avisa sus golpes.");
				list.Add("Lección de súper", () =>
				{
					Close(sonido: false);
					if (m.Training != null)
					{
						m.Training.StartSuperLesson();
					}
				}, "Cómo se llena la barra de súper y cómo se lanza el superataque.");
				list.AddValue("Súper infinito", () => (!(m.Training != null) || !m.Training.SuperInfinito) ? "No" : "Sí", (int x) =>
				{
					if (m.Training != null)
					{
						m.Training.SuperInfinito = !m.Training.SuperInfinito;
					}
				}, "La barra de súper se vuelve a llenar un segundo después de usarla.");
				list.AddValue("Zonas de impacto", () => (!(m.Zones != null) || !m.Zones.Visible) ? "No" : "Sí", (int x) =>
				{
					if (m.Zones != null)
					{
						m.Zones.Visible = !m.Zones.Visible;
					}
				}, "Muestra las cápsulas que reciben golpes y la esfera que golpea.");
			}
			else
			{
				list.Add("Reiniciar combate", () =>
				{
					Close(sonido: false);
					m.Rematch();
				}, "Empieza la partida de nuevo con los mismos robots y la misma arena.");
			}
			list.Add("Ver controles", ShowControls, "Teclas y botones asignados ahora mismo.");
			list.Add("Ajustes", () =>
			{
				panel.gameObject.SetActive(value: false);
				ShowHud(on: false);
				settings.Open(() =>
				{
					ShowHud(on: true);
					panel.gameObject.SetActive(value: true);
					list.MarkOpened();
					helpIndex = -1;
				});
			}, "Sonido, imagen, accesibilidad y controles.");
			list.Add("Abandonar y volver al menú", () =>
			{
				confirmPanel.gameObject.SetActive(value: true);
				confirm.index = 1;
				confirm.MarkOpened();
				list.active = false;
			}, "Termina el combate y vuelve al menú principal.");
			list.back = Close;
			list.silentBack = true;
			panel.sizeDelta = new Vector2(760f, 132f + (float)list.items.Count * num + 128f);
			UIKit.Place(UIKit.Img(panel, "FileteAyuda", new Color(1f, 1f, 1f, 0.12f)).rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(664f, 2f));
			help = UIKit.Txt(panel, "Ayuda", "", 22, UIKit.Dim, TextAnchor.MiddleCenter);
			UIKit.Place(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(664f, 78f));
			UIKit.Fit(help, 16);
			BuildControlsSheet();
			confirmPanel = UIKit.Plate(canvas.transform, "Confirmar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 300f), MenuArt.Fondo, UIKit.Danger);
			MenuArt.Frame(confirmPanel, UIKit.Danger, hazard: true, 90f);
			UIKit.Fit(UIKit.Row(confirmPanel, "Pregunta", "¿Abandonar el combate?", 38, UIKit.Ink, TextAnchor.MiddleCenter, -30f, 56f, 30f, heading: true), 26);
			confirm = new MenuList(confirmPanel, 440f, 58f, 30)
			{
				accent = UIKit.Danger
			};
			UIKit.Place(confirm.root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), confirm.root.sizeDelta);
			confirm.Add("Sí, volver al menú", () =>
			{
				open = false;
				if (settings.IsOpen)
				{
					settings.Close();
				}
				canvas.gameObject.SetActive(value: false);
				GameRoot.LoadMenu();
			});
			confirm.Add("No, seguir", CloseConfirm);
			confirm.back = CloseConfirm;
			confirmPanel.gameObject.SetActive(value: false);
			settings = new SettingsScreen(canvas.transform);
			canvas.gameObject.SetActive(value: false);
		}

		public void Open(int slot)
		{
			if (!open)
			{
				open = true;
				pauser = Mathf.Clamp(slot, 0, 1);
				openedFrame = Time.frameCount;
				m.Director.SetPaused(paused: true);
				canvas.gameObject.SetActive(value: true);
				panel.gameObject.SetActive(value: true);
				controlsPanel.gameObject.SetActive(value: false);
				confirmPanel.gameObject.SetActive(value: false);
				list.active = true;
				list.index = 0;
				list.slot = ((Session.Mode == MatchMode.VersusLocal && !InputHub.I.IsWaiting(pauser)) ? pauser : (-1));
				confirm.slot = list.slot;
				title.text = ((Session.Mode == MatchMode.VersusLocal) ? ("PAUSA · J" + (pauser + 1)) : "PAUSA");
				list.MarkOpened();
				helpIndex = -1;
				InputHub.I.StopAllRumble();
				AudioHub.I.Play2D("UI_Pausa", 0.8f);
			}
		}

		public void Close()
		{
			Close(sonido: true);
		}

		private void Close(bool sonido)
		{
			if (!open)
			{
				return;
			}
			open = false;
			bool flag = !VersusDeviceNotice.HoldingPause && (Session.Mode != MatchMode.VersusLocal || !InputHub.I.AnyWaiting);
			if (sonido)
			{
				AudioHub.I.Play2D(flag ? "UI_Reanudar" : "UI_Aceptar", 0.8f);
			}
			if (settings.IsOpen)
			{
				settings.Close();
			}
			ShowHud(on: true);
			canvas.gameObject.SetActive(value: false);
			if (!VersusDeviceNotice.HoldingPause)
			{
				m.Director.SetPaused(paused: false);
			}
			ICommandSource[] sources = m.Director.Sources;
			foreach (ICommandSource commandSource in sources)
			{
				if (commandSource is PlayerCommandSource)
				{
					commandSource.ResetSource();
				}
			}
		}

		private void ShowHud(bool on)
		{
			if (m != null && m.Hud != null)
			{
				m.Hud.SetVisible(on);
			}
		}

		private void CloseConfirm()
		{
			confirmPanel.gameObject.SetActive(value: false);
			list.active = true;
			list.MarkOpened();
		}

		private static string SheetNote(string action)
		{
			switch (action)
			{
			case "Super":
				return "con la barra llena";
			case "Bloqueo":
				return "mantener";
			case "Esquiva":
				return "+ dirección";
			case "Reiniciar":
			case "Zonas":
				return "solo entrenamiento";
			default:
				return "";
			}
		}

		private void BuildControlsSheet()
		{
			float y = 178f + (float)SheetActions.Length * 44f + 206f;
			controlsPanel = UIKit.Plate(canvas.transform, "Controles", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, y), MenuArt.Fondo, UIKit.Ochre);
			MenuArt.Frame(controlsPanel, UIKit.Ochre, hazard: true, 118f);
			controlsTitle = UIKit.Row(controlsPanel, "Titulo", "CONTROLES", 52, UIKit.Ink, TextAnchor.MiddleCenter, -24f, 64f, 48f, heading: true);
			UIKit.Fit(controlsTitle, 34);
			controlsDevice = UIKit.Row(controlsPanel, "Dispositivo", "", 22, UIKit.Dim, TextAnchor.MiddleCenter, -88f, 30f, 48f);
			UIKit.Fit(controlsDevice, 16);
			UIKit.RuleH(controlsPanel, "FileteTitulo", -128f, 48f, new Color(UIKit.Ochre.r, UIKit.Ochre.g, UIKit.Ochre.b, 0.55f));
			RectTransform parent = UIKit.Rect(controlsPanel, "Cabecera", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(1040f, 36f));
			Cell(parent, "Accion", "ACCIÓN", 18, UIKit.Ochre, 74f, 356f, head: true);
			controlsKeyHeader = Cell(parent, "Tecla", "TECLA", 18, UIKit.Ochre, 450f, 310f, head: true);
			Cell(parent, "Nota", "NOTA", 18, UIKit.Ochre, 780f, 210f, head: true);
			for (int i = 0; i < SheetActions.Length; i++)
			{
				RectTransform rectTransform = UIKit.Rect(controlsPanel, "Fila" + i, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -178f - (float)i * 44f), new Vector2(944f, 40f));
				MenuList.Skin(rectTransform);
				float num = -48f;
				Cell(rectTransform, "Accion", SettingsScreen.ActionName(SheetActions[i]), 24, UIKit.Ink, 74f + num, 356f, head: true);
				sheetKeys[i] = Cell(rectTransform, "Tecla", "", 24, UIKit.Ochre, 450f + num, 310f, head: true);
				sheetNotes[i] = Cell(rectTransform, "Nota", SheetNote(SheetActions[i]), 20, UIKit.Dim, 780f + num, 210f, head: false);
			}
			float num2 = -178f - (float)SheetActions.Length * 44f - 12f;
			UIKit.RuleH(controlsPanel, "FileteNotas", num2, 48f, new Color(1f, 1f, 1f, 0.12f));
			controlsNotes = UIKit.Row(controlsPanel, "Notas", "", 21, UIKit.Dim, TextAnchor.UpperLeft, num2 - 14f, 118f, 60f);
			controlsNotes.lineSpacing = 1.05f;
			UIKit.Fit(controlsNotes, 15);
			UIKit.Place(UIKit.Txt(controlsPanel, "Cerrar", "Aceptar o Volver: cerrar", 22, UIKit.Ink, TextAnchor.MiddleCenter, heading: true).rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(944f, 30f));
			controlsPanel.gameObject.SetActive(value: false);
			static Text Cell(Transform parent2, string name, string text, int size, Color c, float x, float w, bool head)
			{
				Text text2 = UIKit.Txt(parent2, name, text, size, c, TextAnchor.MiddleLeft, head);
				UIKit.Place(text2.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(w, 44f));
				UIKit.Fit(text2, Mathf.Max(14, size - 8));
				return text2;
			}
		}

		private static string Clean(string label)
		{
			if (!string.IsNullOrEmpty(label) && !(label == "?"))
			{
				return label;
			}
			return "—";
		}

		private void ShowControls()
		{
			int num = pauser;
			InputHub i = InputHub.I;
			bool flag = i.SchemeFor(num) == "Mando";
			controlsTitle.text = ((Session.Mode == MatchMode.VersusLocal) ? ("CONTROLES · J" + (num + 1)) : "CONTROLES");
			controlsDevice.text = BindingLabels.DeviceName(i.DeviceFor(num));
			controlsKeyHeader.text = (flag ? "BOTÓN" : "TECLA");
			for (int j = 0; j < SheetActions.Length; j++)
			{
				string text = SheetActions[j];
				string text2 = Clean(i.Label(num, text));
				if (text == "Mover")
				{
					text2 += (flag ? " · Cruceta" : " · Flechas");
				}
				sheetKeys[j].text = text2;
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("Esquiva + izquierda o derecha rodea al rival. Mantén el bloqueo de frente para absorber golpes: los golpes por el flanco o la técnica imparable lo atraviesan.");
			string text3 = i.Label(num, "Super");
			if (!string.IsNullOrEmpty(text3) && text3 != "?" && text3 != "—")
			{
				stringBuilder.Append(" Con la barra de súper llena, ").Append(text3).Append(" lanza el superataque; la barra se carga golpeando, recibiendo, bloqueando y esquivando.");
			}
			controlsNotes.text = stringBuilder.ToString();
			panel.gameObject.SetActive(value: false);
			controlsPanel.gameObject.SetActive(value: true);
			ShowHud(on: false);
			list.active = false;
		}

		private void UpdateHelp()
		{
			if (list.index != helpIndex)
			{
				helpIndex = list.index;
				MenuList.Item selected = list.Selected;
				help.text = ((selected != null && selected.help != null) ? selected.help : "");
			}
		}

		private void Update()
		{
			if (m == null || m.Director == null || GameRoot.Mode == GameRoot.RunMode.Captura || GameRoot.Mode == GameRoot.RunMode.Rendimiento)
			{
				return;
			}
			if (!open)
			{
				if (!SceneLoader.Busy && m.Director.Phase != RoundPhase.FinPartida && (!(m.Results != null) || !m.Results.IsOpen) && InputHub.I.AnyPausePressed(out var slot))
				{
					Open(slot);
				}
			}
			else
			{
				if (Time.frameCount == openedFrame)
				{
					return;
				}
				int slot2;
				if (settings.IsOpen)
				{
					settings.Tick();
				}
				else if (controlsPanel.gameObject.activeSelf)
				{
					if (InputHub.I.WasPressed(pauser, "Aceptar") || InputHub.I.WasPressed(pauser, "Volver") || InputHub.I.AnyPausePressed(out slot2))
					{
						AudioHub.I.Play2D("UI_Volver", 0.8f);
						controlsPanel.gameObject.SetActive(value: false);
						ShowHud(on: true);
						panel.gameObject.SetActive(value: true);
						list.active = true;
						list.MarkOpened();
					}
				}
				else if (confirmPanel.gameObject.activeSelf)
				{
					confirm.Tick();
				}
				else
				{
					list.Tick();
					if (open)
					{
						UpdateHelp();
					}
					if (open && InputHub.I.AnyPausePressed(out slot2) && Time.frameCount != openedFrame && !InputHub.I.WasPressed(0, "Volver") && !InputHub.I.WasPressed(1, "Volver"))
					{
						Close();
					}
				}
			}
		}
	}
}
