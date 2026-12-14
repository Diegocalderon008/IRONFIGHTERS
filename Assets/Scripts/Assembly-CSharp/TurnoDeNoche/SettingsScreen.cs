using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class SettingsScreen
	{
		private const float PanelW = 1000f;

		private const float PanelH = 900f;

		private const float Margin = 48f;

		private const float ListW = 904f;

		private const float ListTop = -132f;

		private const float TableTop = -156f;

		private const float HelpBottom = 26f;

		private const float HelpHeight = 104f;

		private const float BottomSpace = 160f;

		private const float KeyColumn = 400f;

		private readonly RectTransform panel;

		private readonly Text title;

		private readonly Text help;

		private readonly MenuList cats;

		private MenuList sub;

		private MenuList current;

		private RectTransform subExtra;

		private Action onClose;

		private InputActionRebindingExtensions.RebindingOperation op;

		private string rebindLabel;

		private InputAction rebindAction;

		private int rebindIndex = -1;

		private string rebindOldPath;

		private InputActionMap rebindMap;

		private bool rebindMapWasEnabled;

		private InputAction pendingAction;

		private int pendingIndex;

		private string pendingLabel;

		private float pendingSince;

		private string notice;

		private float noticeUntil;

		private int ctrlSlot;

		private string ctrlScheme = "Teclado";

		private readonly List<Vector2Int> resolutions = new List<Vector2Int>();

		private static readonly int[] FpsLimits = new int[5] { 0, 30, 60, 120, 144 };

		private static readonly string[] MoveParts = new string[4] { "up", "down", "left", "right" };

		private static readonly string[] MovePartNames = new string[4] { "Movimiento · arriba", "Movimiento · abajo", "Movimiento · izquierda", "Movimiento · derecha" };

		private const string RebindHelp = "Aceptar y pulsa la nueva tecla o botón (Esc o Menú cancela); si ya estaba en uso, las dos acciones se intercambian.";

		private bool cancelSilently;

		public bool IsOpen => panel.gameObject.activeSelf;

		public SettingsScreen(Transform canvasRoot)
			: this(canvasRoot, credits: false, leftAligned: false)
		{
		}

		public SettingsScreen(Transform canvasRoot, bool credits, bool leftAligned)
		{
			if (leftAligned)
			{
				panel = UIKit.Plate(canvasRoot, "Ajustes", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(1000f, 900f), MenuArt.Fondo, UIKit.Ochre);
			}
			else
			{
				panel = UIKit.Plate(canvasRoot, "Ajustes", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 900f), MenuArt.Fondo, UIKit.Ochre);
			}
			MenuArt.Frame(panel, UIKit.Ochre, hazard: true, 94f);
			title = UIKit.Row(panel, "Titulo", "AJUSTES", 52, UIKit.Ink, TextAnchor.MiddleCenter, -26f, 66f, 48f, heading: true);
			UIKit.Fit(title, 34);
			UIKit.RuleH(panel, "FileteTitulo", -104f, 48f, new Color(UIKit.Ochre.r, UIKit.Ochre.g, UIKit.Ochre.b, 0.55f));
			RectTransform rectTransform = UIKit.Img(panel, "FileteAyuda", new Color(1f, 1f, 1f, 0.12f)).rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(1f, 0f);
			rectTransform.pivot = new Vector2(0.5f, 0f);
			rectTransform.offsetMin = new Vector2(48f, 142f);
			rectTransform.offsetMax = new Vector2(-48f, 144f);
			help = UIKit.Txt(panel, "Ayuda", "", 23, UIKit.Dim, TextAnchor.UpperLeft);
			RectTransform rectTransform2 = help.rectTransform;
			rectTransform2.anchorMin = new Vector2(0f, 0f);
			rectTransform2.anchorMax = new Vector2(1f, 0f);
			rectTransform2.pivot = new Vector2(0.5f, 0f);
			rectTransform2.offsetMin = new Vector2(48f, 26f);
			rectTransform2.offsetMax = new Vector2(-48f, 130f);
			help.lineSpacing = 1.05f;
			UIKit.Fit(help, 16);
			cats = new MenuList(panel, 904f, 62f);
			UIKit.Place(cats.root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), cats.root.sizeDelta);
			cats.Add("Audio", () =>
			{
				OpenSub(BuildAudio);
			}, "Volumen general, música, ambiente, efectos de combate, sonidos de robots, interfaz y silencio total.");
			cats.Add("Pantalla y gráficos", () =>
			{
				OpenSub(BuildDisplay);
			}, "Modo de pantalla, resolución, perfil gráfico, escala de resolución, límite de FPS y sincronía vertical.");
			cats.Add("Accesibilidad y juego", () =>
			{
				OpenSub(BuildAccess);
			}, "Sacudida de cámara, destellos, vibración, lecturas de golpe y dificultad de la IA.");
			cats.Add("Controles · Jugador 1", () =>
			{
				ctrlSlot = 0;
				ctrlScheme = "Teclado";
				OpenSub(BuildControls);
			}, "Tabla de controles del jugador 1: consulta y reasigna teclas y botones.");
			cats.Add("Controles · Jugador 2", () =>
			{
				ctrlSlot = 1;
				ctrlScheme = "Mando";
				OpenSub(BuildControls);
			}, "Tabla de controles del jugador 2 (versus local): consulta y reasigna.");
			if (credits)
			{
				cats.Add("Créditos y fuentes", () =>
				{
					OpenSub(BuildCredits, -678f);
				}, "Origen de modelos, texturas, sonidos y tecnología.");
			}
			cats.Add("Volver", Close, "Guarda los cambios y vuelve.");
			cats.back = Close;
			panel.gameObject.SetActive(value: false);
		}

		public void Open(Action closed)
		{
			onClose = closed;
			panel.gameObject.SetActive(value: true);
			panel.SetAsLastSibling();
			cats.index = 0;
			ShowCats();
		}

		public void Close()
		{
			pendingAction = null;
			CancelRebind(silent: true);
			SettingsStore.Save();
			DestroySub();
			panel.gameObject.SetActive(value: false);
			Action action = onClose;
			onClose = null;
			action?.Invoke();
		}

		private void DestroySub()
		{
			if (sub != null)
			{
				sub.Clear();
				UnityEngine.Object.Destroy(sub.root.gameObject);
				sub = null;
			}
			if (subExtra != null)
			{
				UnityEngine.Object.Destroy(subExtra.gameObject);
				subExtra = null;
			}
		}

		private void ShowCats()
		{
			DestroySub();
			cats.root.gameObject.SetActive(value: true);
			cats.MarkOpened();
			current = cats;
			title.text = "AJUSTES";
		}

		private void OpenSub(Action<MenuList> build)
		{
			OpenSub(build, -132f);
		}

		private void OpenSub(Action<MenuList> build, float listY)
		{
			cats.root.gameObject.SetActive(value: false);
			DestroySub();
			subExtra = UIKit.Stretch(panel, "Extra");
			sub = new MenuList(panel, 904f, 56f, 32);
			UIKit.Place(sub.root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, listY), sub.root.sizeDelta);
			sub.back = ShowCats;
			build(sub);
			sub.MarkOpened();
			current = sub;
		}

		public void Tick()
		{
			if (!IsOpen)
			{
				return;
			}
			if (pendingAction != null)
			{
				if (!AcceptHeld() && Time.unscaledTime - pendingSince > 0.06f)
				{
					InputAction action = pendingAction;
					pendingAction = null;
					StartRebind(action, pendingIndex, pendingLabel);
				}
			}
			else if (op != null)
			{
				help.text = rebindLabel;
				if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
				{
					CancelRebind();
				}
				else
				{
					if (rebindAction == null || !(rebindAction.name != "Pausa"))
					{
						return;
					}
					ReadOnlyArray<Gamepad> all = Gamepad.all;
					for (int i = 0; i < all.Count; i++)
					{
						if (all[i].startButton.wasPressedThisFrame)
						{
							CancelRebind();
							break;
						}
					}
				}
			}
			else
			{
				current?.Tick();
				if (Time.unscaledTime < noticeUntil)
				{
					help.text = notice;
				}
				else if (current != null && current.Selected != null)
				{
					help.text = current.Selected.help ?? "";
				}
			}
		}

		private static bool AcceptHeld()
		{
			InputHub i = InputHub.I;
			if (i.IsHeld(0, "Aceptar") || i.IsHeld(1, "Aceptar"))
			{
				return true;
			}
			return Mouse.current?.leftButton.isPressed ?? false;
		}

		private static string Pct(float v)
		{
			return Mathf.RoundToInt(v * 100f) + " %";
		}

		private static float Step(float v, int dir)
		{
			return Mathf.Clamp01(Mathf.Round((v + (float)dir * 0.1f) * 10f) / 10f);
		}

		private static string YesNo(bool v)
		{
			if (!v)
			{
				return "No";
			}
			return "Sí";
		}

		private void BuildAudio(MenuList m)
		{
			title.text = "AUDIO";
			SettingsData d = SettingsStore.Data;
			m.AddValue("Volumen general", () => Pct(d.volGeneral), (int x) =>
			{
				d.volGeneral = Step(d.volGeneral, x);
				SettingsStore.Save();
			}, "Multiplica todas las categorías.");
			m.AddValue("Música", () => Pct(d.volMusica), (int x) =>
			{
				d.volMusica = Step(d.volMusica, x);
				SettingsStore.Save();
			}, "La música se atenúa sola cuando un rival carga un golpe.");
			m.AddValue("Ambiente", () => Pct(d.volAmbiente), (int x) =>
			{
				d.volAmbiente = Step(d.volAmbiente, x);
				SettingsStore.Save();
			}, "Grúas, soldadura, agua, prensas y trenes de cada arena.");
			m.AddValue("Efectos de combate", () => Pct(d.volEfectos), (int x) =>
			{
				d.volEfectos = Step(d.volEfectos, x);
				SettingsStore.Save();
				AudioHub.I.Play2D("Golpe_Metal_Ligero", 0.6f, 1f, SoundCat.Efectos);
			}, "Golpes, impactos, bloqueos y efectos de los superataques.");
			m.AddValue("Sonidos de robots", () => Pct(d.volRobots), (int x) =>
			{
				d.volRobots = Step(d.volRobots, x);
				SettingsStore.Save();
			}, "Pasos, servos, hidráulica y motores de los robots.");
			m.AddValue("Interfaz", () => Pct(d.volInterfaz), (int x) =>
			{
				d.volInterfaz = Step(d.volInterfaz, x);
				SettingsStore.Save();
			}, "Sonidos de los menús.");
			m.AddValue("Silenciar todo", () => YesNo(d.silencio), (int x) =>
			{
				d.silencio = !d.silencio;
				SettingsStore.Save();
			}, "Silencia todo el juego sin perder los volúmenes elegidos.");
			m.Add("Volver", ShowCats, "Vuelve a las categorías de ajustes.");
		}

		private void CollectResolutions()
		{
			resolutions.Clear();
			HashSet<Vector2Int> hashSet = new HashSet<Vector2Int>();
			Resolution[] array = Screen.resolutions;
			for (int i = 0; i < array.Length; i++)
			{
				Resolution resolution = array[i];
				Vector2Int item = new Vector2Int(resolution.width, resolution.height);
				if (item.x >= 1024 && item.y >= 576 && hashSet.Add(item))
				{
					resolutions.Add(item);
				}
			}
			Vector2Int[] array2 = new Vector2Int[4]
			{
				new Vector2Int(1280, 720),
				new Vector2Int(1600, 900),
				new Vector2Int(1920, 1080),
				new Vector2Int(2560, 1440)
			};
			for (int i = 0; i < array2.Length; i++)
			{
				Vector2Int item2 = array2[i];
				if (Screen.currentResolution.width >= item2.x && Screen.currentResolution.height >= item2.y && hashSet.Add(item2))
				{
					resolutions.Add(item2);
				}
			}
			resolutions.Sort((Vector2Int a, Vector2Int b) => (a.x == b.x) ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
			if (resolutions.Count == 0)
			{
				resolutions.Add(new Vector2Int(1920, 1080));
			}
		}

		private static string ProfileName(int p)
		{
			string[] names = GraphicsProfiles.Names;
			if (names == null || names.Length == 0)
			{
				return p.ToString();
			}
			return names[Mathf.Clamp(p, 0, names.Length - 1)];
		}

		private static string FpsName(int f)
		{
			if (f > 0)
			{
				return f + " FPS";
			}
			return "Sin límite";
		}

		private static void ApplyGraphics()
		{
			SettingsStore.Save();
			SettingsStore.ApplyGraphics();
		}

		private void BuildDisplay(MenuList m)
		{
			title.text = "PANTALLA Y GRÁFICOS";
			SettingsData d = SettingsStore.Data;
			CollectResolutions();
			m.AddValue("Modo de pantalla", () => (!d.pantallaCompleta) ? "Ventana" : "Pantalla completa", (int x) =>
			{
				d.pantallaCompleta = !d.pantallaCompleta;
				SettingsStore.Save();
				SettingsStore.ApplyDisplay();
			}, "Pantalla completa sin bordes o ventana.");
			m.AddValue("Resolución", () => d.ancho + " × " + d.alto, (int x) =>
			{
				int num = resolutions.FindIndex((Vector2Int r) => r.x == d.ancho && r.y == d.alto);
				num = ((num < 0) ? (resolutions.Count - 1) : ((num + x + resolutions.Count) % resolutions.Count));
				d.ancho = resolutions[num].x;
				d.alto = resolutions[num].y;
				SettingsStore.Save();
				SettingsStore.ApplyDisplay();
			}, "Resolución de salida. La interfaz se adapta a 16:9, 16:10, 21:9 y 4:3.");
			m.AddValue("Perfil gráfico", () => ProfileName(d.perfil), (int x) =>
			{
				int num = Mathf.Max(1, GraphicsProfiles.Names.Length);
				d.perfil = ((d.perfil + x) % num + num) % num;
				ApplyGraphics();
			}, "Bajo: máximo rendimiento. Medio: equilibrado para 60 FPS. Alto: reflejos en pantalla y niebla volumétrica. Ultra: máxima calidad para equipos potentes.");
			m.AddValue("Escala de resolución", () => Mathf.RoundToInt(d.escalaRender * 100f) + " %", (int x) =>
			{
				int num = Mathf.Clamp(Mathf.RoundToInt(d.escalaRender * 20f) * 5 + x * 5, 50, 100);
				d.escalaRender = (float)num / 100f;
				ApplyGraphics();
			}, "Resolución interna de la imagen 3D, del 50 al 100 %. Por debajo de 100 % se gana rendimiento a cambio de nitidez.");
			m.AddValue("Límite de FPS", () => FpsName(d.limiteFps), (int x) =>
			{
				int num = Array.IndexOf(FpsLimits, d.limiteFps);
				if (num < 0)
				{
					num = 2;
				}
				num = (num + x + FpsLimits.Length) % FpsLimits.Length;
				d.limiteFps = FpsLimits[num];
				ApplyGraphics();
			}, "Máximo de fotogramas por segundo: 30, 60, 120, 144 o sin límite. Un tope estable reduce el calor y el ruido del equipo.");
			m.AddValue("Sincronía vertical", () => YesNo(d.vsync), (int x) =>
			{
				d.vsync = !d.vsync;
				ApplyGraphics();
			}, "Sincroniza con el monitor y evita el desgarro de imagen.");
			m.AddValue("Mostrar FPS", () => YesNo(d.mostrarFps), (int x) =>
			{
				d.mostrarFps = !d.mostrarFps;
				SettingsStore.Save();
			}, "Contador de fotogramas y milisegundos en el combate.");
			m.Add("Volver", ShowCats, "Vuelve a las categorías de ajustes.");
		}

		private void BuildAccess(MenuList m)
		{
			title.text = "ACCESIBILIDAD Y JUEGO";
			SettingsData d = SettingsStore.Data;
			m.AddValue("Sacudida de cámara", () => Pct(d.sacudida), (int x) =>
			{
				d.sacudida = Step(d.sacudida, x);
				SettingsStore.Save();
			}, "Intensidad del temblor de cámara en los impactos. 0 % la desactiva.");
			m.AddValue("Destellos", () => Pct(d.destellos), (int x) =>
			{
				d.destellos = Step(d.destellos, x);
				SettingsStore.Save();
			}, "Intensidad de los fogonazos de luz de los impactos y la soldadura.");
			m.AddValue("Vibración del mando", () => YesNo(d.vibracion), (int x) =>
			{
				d.vibracion = !d.vibracion;
				SettingsStore.Save();
				if (d.vibracion)
				{
					InputHub.I.Rumble(0, 0.4f, 0.3f, 0.15f);
				}
			}, "Vibración breve al golpear y recibir golpes.");
			m.AddValue("Lectura de golpes", () => YesNo(d.lecturaGolpes), (int x) =>
			{
				d.lecturaGolpes = !d.lecturaGolpes;
				SettingsStore.Save();
			}, "Muestra bajo la barra si un golpe falló, fue bloqueado o conectó, y por qué.");
			m.AddValue("Dificultad de la IA", () => DifficultyName(d.dificultad), (int x) =>
			{
				d.dificultad = (d.dificultad + x + 3) % 3;
				Session.Difficulty = (AIDifficulty)d.dificultad;
				SettingsStore.Save();
			}, "Fácil reacciona tarde y se deja castigar a menudo. Difícil bloquea y castiga más. (Pelea rápida siempre es Normal.)");
			m.Add("Volver", ShowCats, "Vuelve a las categorías de ajustes.");
		}

		public static string DifficultyName(int i)
		{
			return i switch
			{
				2 => "Difícil", 
				0 => "Fácil", 
				_ => "Normal", 
			};
		}

		private void BuildCredits(MenuList m)
		{
			title.text = "CRÉDITOS Y FUENTES";
			float num = 678f;
			Text text = UIKit.Row(subExtra, "Creditos", "", 22, UIKit.Ink, TextAnchor.UpperLeft, -124f, num + -124f - 14f, 54f);
			text.lineSpacing = 1.06f;
			UIKit.Fit(text, 15);
			text.text = "<b>IRON FIGHTERS</b>\n\n<color=#E69A2A>Modelos, rigs y animaciones</color>\nGenerados por código propio del juego: geometría original de Remache y Vértice, jerarquías con pivotes y límites mecánicos, clips con curvas de apoyo de pies. Copias editables en OBJ en la carpeta Fuentes.\n\n<color=#E69A2A>Texturas y materiales</color>\nSintetizados por el proyecto: acero, pintura gastada, cerámica, goma, hormigón y grasa. Materiales físicos HDRP.\n\n<color=#E69A2A>Sonido y música</color>\nSíntesis procedural original (motores, servos, pasos, impactos, ambientes y música). Sin muestras de terceros. Detalle en Audio/FUENTES_AUDIO.txt.\n\n<color=#E69A2A>Tipografía</color>\nBahnschrift, fuente del sistema Windows (no se distribuye con el juego).\n\n<color=#E69A2A>Tecnología</color>\nUnity 6 · HDRP · Input System";
			m.Add("Volver", ShowCats, "Vuelve a las categorías de ajustes.");
		}

		public static string ActionName(string action)
		{
			return action switch
			{
				"Ligero" => "Golpe ligero", 
				"Pesado" => "Golpe pesado", 
				"Patada" => "Patada", 
				"Tecnica" => "Técnica", 
				"Super" => "Súper", 
				"Bloqueo" => "Bloqueo", 
				"Esquiva" => "Esquiva", 
				"Pausa" => "Pausa", 
				"Reiniciar" => "Reiniciar entrenamiento", 
				"Zonas" => "Zonas de impacto", 
				"Mover" => "Movimiento", 
				_ => ControlsDefinition.ActionLabel(action), 
			};
		}

		public static string ActionHelp(string action)
		{
			return action switch
			{
				"Ligero" => "Golpe rápido y corto: el más fácil de encadenar.", 
				"Pesado" => "Más lento y con más daño; si falla, deja hueco al rival.", 
				"Patada" => "Patada del robot; su alcance y su ritmo dependen del modelo.", 
				"Tecnica" => "Golpe propio de cada robot; gasta energía.", 
				"Super" => "Con la barra de súper llena lanza el superataque del robot.", 
				"Bloqueo" => "Mantener de frente al rival: el antebrazo absorbe el golpe. Los golpes por el flanco lo atraviesan.", 
				"Esquiva" => "Con una dirección sale de lado o hacia atrás; gasta energía.", 
				"Pausa" => "Abre el menú de pausa en cualquier momento del combate.", 
				"Reiniciar" => "Solo en entrenamiento: devuelve los robots a su sitio con vida y energía completas.", 
				"Zonas" => "Solo en entrenamiento: muestra u oculta las zonas de impacto.", 
				_ => "", 
			};
		}

		private void TableHeader(bool pad)
		{
			Color ochre = UIKit.Ochre;
			UIKit.Place(UIKit.Txt(subExtra, "CabeceraAccion", "ACCIÓN", 18, ochre, TextAnchor.LowerLeft, heading: true).rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(74f, -112f), new Vector2(360f, 30f));
			UIKit.Place(UIKit.Txt(subExtra, "CabeceraTecla", pad ? "BOTÓN" : "TECLA", 18, ochre, TextAnchor.LowerLeft, heading: true).rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(448f, -112f), new Vector2(504f, 30f));
			UIKit.RuleH(subExtra, "FileteCabecera", -146f, 48f, new Color(1f, 1f, 1f, 0.14f));
		}

		private void BuildControls(MenuList m)
		{
			title.text = "CONTROLES · JUGADOR " + (ctrlSlot + 1);
			InputHub.Slot slot = InputHub.I.Slots[ctrlSlot];
			bool pad = ctrlScheme == "Mando";
			m.valueColumn = 400f;
			m.valueIdle = UIKit.Ochre;
			m.root.anchoredPosition = new Vector2(0f, -156f);
			TableHeader(pad);
			m.AddValue("Dispositivo", () => (!pad) ? "Teclado" : "Mando", (int x) =>
			{
				ctrlScheme = ((ctrlScheme == "Teclado") ? "Mando" : "Teclado");
				OpenSub(BuildControls);
				sub.index = 0;
			}, "Cambia entre las asignaciones de teclado y de mando.");
			if (!pad)
			{
				InputAction mover = slot.combat.FindAction("Mover");
				if (mover != null)
				{
					for (int num = 0; num < 4; num++)
					{
						int num2 = FindCompositePart(mover, MoveParts[num]);
						if (num2 >= 0)
						{
							int bi = num2;
							string partName = MovePartNames[num];
							m.AddAction(partName, () => BindingLabels.PathLabel(mover.bindings[bi].effectivePath, Keyboard.current) ?? "—", () =>
							{
								RequestRebind(mover, bi, partName);
							}, "Mueve el robot. Las flechas siguen funcionando como alternativa. Aceptar y pulsa la nueva tecla o botón (Esc o Menú cancela); si ya estaba en uso, las dos acciones se intercambian.");
						}
					}
				}
			}
			else
			{
				m.AddAction("Movimiento", () => "Stick izquierdo · Cruceta", () =>
				{
					ShowNotice("El movimiento con el mando no se reasigna: stick izquierdo o cruceta.");
				}, "Mueve el robot con el stick izquierdo o la cruceta (no se reasigna).");
			}
			string[] combatButtons = ControlsDefinition.CombatButtons;
			foreach (string text in combatButtons)
			{
				InputAction a = slot.combat.FindAction(text);
				if (a == null)
				{
					continue;
				}
				string text2 = ActionName(text);
				string text3 = ActionHelp(text);
				int num4 = 0;
				ReadOnlyArray<InputBinding> bindings = a.bindings;
				for (int num5 = 0; num5 < bindings.Count; num5++)
				{
					InputBinding inputBinding = bindings[num5];
					if (!inputBinding.isComposite && !inputBinding.isPartOfComposite && inputBinding.groups != null && inputBinding.groups.Contains(ctrlScheme))
					{
						int bi2 = num5;
						string label = ((num4 == 0) ? text2 : (text2 + " (alternativa)"));
						m.AddAction(label, () => BindingText(slot, a, bi2), () =>
						{
							RequestRebind(a, bi2, label);
						}, string.IsNullOrEmpty(text3) ? "Aceptar y pulsa la nueva tecla o botón (Esc o Menú cancela); si ya estaba en uso, las dos acciones se intercambian." : (text3 + " Aceptar y pulsa la nueva tecla o botón (Esc o Menú cancela); si ya estaba en uso, las dos acciones se intercambian."));
						num4++;
					}
				}
			}
			m.Add("Restablecer controles", () =>
			{
				slot.actions.RemoveAllBindingOverrides();
				InputHub.I.SaveOverrides();
				OpenSub(BuildControls);
				ShowNotice("Controles de fábrica restablecidos.");
			}, "Vuelve a las asignaciones de fábrica de este jugador.");
			m.Add("Volver", ShowCats, "Vuelve a las categorías de ajustes.");
			float num6 = 584f;
			float num7 = Mathf.Min(48f, Mathf.Floor(num6 / (float)Mathf.Max(1, m.items.Count)));
			m.Relayout(num7, Mathf.Clamp(Mathf.RoundToInt(num7 * 0.64f), 18, 28));
		}

		private string BindingText(InputHub.Slot slot, InputAction a, int bi)
		{
			string effectivePath = a.bindings[bi].effectivePath;
			InputDevice device = ((ctrlScheme == "Mando") ? ((InputDevice)((slot.device as Gamepad) ?? Gamepad.current)) : ((InputDevice)Keyboard.current));
			string text = BindingLabels.PathLabel(effectivePath, device) ?? "—";
			ReadOnlyArray<InputAction> actions = slot.combat.actions;
			for (int i = 0; i < actions.Count; i++)
			{
				InputAction inputAction = actions[i];
				if (inputAction == a || inputAction.name == "Mover")
				{
					continue;
				}
				ReadOnlyArray<InputBinding> bindings = inputAction.bindings;
				for (int j = 0; j < bindings.Count; j++)
				{
					InputBinding inputBinding = bindings[j];
					if (!inputBinding.isComposite && SamePath(inputBinding.effectivePath, effectivePath) && inputBinding.groups != null && inputBinding.groups.Contains(ctrlScheme))
					{
						return text + "  <color=#E0482A>(también " + ActionName(inputAction.name) + ")</color>";
					}
				}
			}
			return text;
		}

		private static bool SamePath(string a, string b)
		{
			if (!string.IsNullOrEmpty(a))
			{
				return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}

		private static int FindCompositePart(InputAction a, string part)
		{
			for (int i = 0; i < a.bindings.Count; i++)
			{
				InputBinding inputBinding = a.bindings[i];
				if (inputBinding.isPartOfComposite && string.Equals(inputBinding.name, part, StringComparison.OrdinalIgnoreCase))
				{
					return i;
				}
			}
			return -1;
		}

		private void RequestRebind(InputAction action, int bindingIndex, string label)
		{
			CancelRebind(silent: true);
			pendingAction = action;
			pendingIndex = bindingIndex;
			pendingLabel = label;
			pendingSince = Time.unscaledTime;
			bool flag = ctrlScheme == "Mando";
			help.text = (flag ? "Suelta el botón y pulsa el nuevo para «" : "Suelta la tecla y pulsa la nueva para «") + label + "».";
		}

		private void StartRebind(InputAction action, int bindingIndex, string label)
		{
			CancelRebind(silent: true);
			bool flag = ctrlScheme == "Mando";
			rebindLabel = (flag ? "Pulsa un botón del mando para «" : "Pulsa una tecla para «") + label + "».  " + (flag ? "Menú o Esc cancela." : "Esc cancela.");
			rebindAction = action;
			rebindIndex = bindingIndex;
			rebindOldPath = action.bindings[bindingIndex].effectivePath;
			rebindMap = action.actionMap;
			rebindMapWasEnabled = rebindMap.enabled;
			rebindMap.Disable();
			InputActionRebindingExtensions.RebindingOperation rebindingOperation = action.PerformInteractiveRebinding(bindingIndex).WithControlsHavingToMatchPath(flag ? "<Gamepad>" : "<Keyboard>").WithControlsExcluding("<Keyboard>/escape")
				.WithControlsExcluding("<Keyboard>/anyKey")
				.WithControlsExcluding("<Gamepad>/leftStick")
				.WithControlsExcluding("<Gamepad>/rightStick")
				.WithControlsExcluding("<Gamepad>/dpad")
				.WithTimeout(8f)
				.OnMatchWaitForAnother(0.08f)
				.OnComplete((InputActionRebindingExtensions.RebindingOperation o) =>
				{
					FinishRebind(saved: true);
				})
				.OnCancel((InputActionRebindingExtensions.RebindingOperation o) =>
				{
					FinishRebind(saved: false);
				});
			if (action.name != "Pausa")
			{
				rebindingOperation.WithControlsExcluding("<Gamepad>/start");
			}
			op = rebindingOperation.Start();
		}

		private void FinishRebind(bool saved)
		{
			InputActionRebindingExtensions.RebindingOperation rebindingOperation = op;
			op = null;
			rebindingOperation?.Dispose();
			string text = null;
			if (saved && rebindAction != null && rebindIndex >= 0)
			{
				text = ResolveConflicts(rebindAction, rebindIndex, rebindOldPath);
			}
			if (rebindMap != null && rebindMapWasEnabled)
			{
				rebindMap.Enable();
			}
			rebindMap = null;
			rebindAction = null;
			rebindIndex = -1;
			if (saved)
			{
				InputHub.I.SaveOverrides();
				AudioHub.I.Play2D("UI_Aceptar", 0.8f);
				if (text != null)
				{
					ShowNotice("Intercambiado con «" + text + "».");
				}
			}
			else if (!cancelSilently)
			{
				AudioHub.I.Play2D("UI_Volver", 0.8f);
			}
			cancelSilently = false;
			sub?.MarkOpened();
		}

		private string ResolveConflicts(InputAction action, int index, string oldPath)
		{
			string effectivePath = action.bindings[index].effectivePath;
			if (string.IsNullOrEmpty(effectivePath) || SamePath(effectivePath, oldPath) || string.IsNullOrEmpty(oldPath))
			{
				return null;
			}
			string text = null;
			ReadOnlyArray<InputAction> actions = action.actionMap.actions;
			for (int i = 0; i < actions.Count; i++)
			{
				InputAction inputAction = actions[i];
				ReadOnlyArray<InputBinding> bindings = inputAction.bindings;
				for (int j = 0; j < bindings.Count; j++)
				{
					if (inputAction == action && j == index)
					{
						continue;
					}
					InputBinding inputBinding = bindings[j];
					if (!inputBinding.isComposite && inputBinding.groups != null && inputBinding.groups.Contains(ctrlScheme) && SamePath(inputBinding.effectivePath, effectivePath))
					{
						inputAction.ApplyBindingOverride(j, oldPath);
						if (inputAction != action && text == null)
						{
							text = ((inputAction.name == "Mover") ? "Movimiento" : ActionName(inputAction.name));
						}
					}
				}
			}
			return text;
		}

		private void ShowNotice(string text)
		{
			notice = text;
			noticeUntil = Time.unscaledTime + 2.5f;
			help.text = text;
		}

		private void CancelRebind(bool silent = false)
		{
			if (op != null)
			{
				InputActionRebindingExtensions.RebindingOperation rebindingOperation = op;
				cancelSilently = silent;
				rebindingOperation.Cancel();
			}
		}
	}
}
