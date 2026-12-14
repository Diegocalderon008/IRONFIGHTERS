using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class VersusDeviceNotice : MonoBehaviour
	{
		private Canvas canvas;

		private RectTransform toastPlate;

		private RectTransform waitPlate;

		private Text toastText;

		private Text waitText;

		private float toastUntil;

		private int waitKey = int.MinValue;

		private CombatDirector pausedDirector;

		public static string LastNotice { get; private set; } = "";

		public static bool HoldingPause { get; private set; }

		private void Start()
		{
			InputHub.I.SlotDeviceChanged += OnSlotDeviceChanged;
		}

		private void OnDestroy()
		{
			InputHub existing = InputHub.Existing;
			if (existing != null)
			{
				existing.SlotDeviceChanged -= OnSlotDeviceChanged;
			}
			HoldingPause = false;
		}

		private void Build()
		{
			if (!(canvas != null))
			{
				canvas = UIKit.MakeCanvas("Avisos_Mandos", 60, base.transform);
				toastPlate = UIKit.Plate(canvas.transform, "Aviso", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(900f, 84f), UIKit.Panel, UIKit.Ochre);
				toastText = UIKit.Txt(toastPlate, "Texto", "", 32, UIKit.Ink, TextAnchor.MiddleCenter, heading: true);
				UIKit.Fill(toastText.rectTransform);
				toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
				toastPlate.gameObject.SetActive(value: false);
				waitPlate = UIKit.Plate(canvas.transform, "Esperando", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(1000f, 200f), UIKit.PanelLight, UIKit.Danger);
				waitText = UIKit.Txt(waitPlate, "Texto", "", 30, UIKit.Ink, TextAnchor.MiddleCenter);
				UIKit.Place(waitText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 180f));
				waitText.horizontalOverflow = HorizontalWrapMode.Wrap;
				waitText.lineSpacing = 1.15f;
				waitPlate.gameObject.SetActive(value: false);
			}
		}

		private void OnSlotDeviceChanged(int slot, InputDevice device, bool connected)
		{
			string text = "JUGADOR " + (slot + 1);
			string text2 = BindingLabels.DeviceTitle(device);
			Show(connected ? ("<color=#99DB61>" + text + ": " + text2 + " CONECTADO</color>") : ("<color=#EB4729>" + text + ": " + text2 + " DESCONECTADO</color>"));
			AudioHub.I.Play2D(connected ? "UI_Aceptar" : "UI_Alerta", 0.9f, connected ? 1.1f : 1f);
		}

		public void Show(string text)
		{
			Build();
			LastNotice = text;
			toastText.text = text;
			toastPlate.gameObject.SetActive(value: true);
			toastUntil = Time.unscaledTime + 3f;
			Debug.Log("[Entrada] Aviso: " + text);
		}

		private void Update()
		{
			InputHub i = InputHub.I;
			if (toastPlate != null && toastPlate.gameObject.activeSelf && Time.unscaledTime >= toastUntil)
			{
				toastPlate.gameObject.SetActive(value: false);
			}
			bool anyWaiting = i.AnyWaiting;
			MatchSetup current = MatchSetup.Current;
			CombatDirector combatDirector = ((current != null) ? current.Director : null);
			bool flag = anyWaiting && combatDirector != null && Session.Mode == MatchMode.VersusLocal && combatDirector.Phase != RoundPhase.FinPartida && (current.Results == null || !current.Results.IsOpen);
			bool flag2 = current != null && current.Pause != null && current.Pause.IsOpen;
			UpdateWaitBanner(i, anyWaiting && !flag2, flag);
			if (flag && !flag2)
			{
				if (!combatDirector.Paused)
				{
					combatDirector.SetPaused(paused: true);
				}
				pausedDirector = combatDirector;
			}
			else if (pausedDirector != null && (!anyWaiting || pausedDirector != combatDirector))
			{
				if (pausedDirector == combatDirector && combatDirector != null && combatDirector.Paused && !flag2)
				{
					combatDirector.SetPaused(paused: false);
					AudioHub.I.Play2D("UI_Reanudar", 0.8f);
					ICommandSource[] sources = combatDirector.Sources;
					foreach (ICommandSource commandSource in sources)
					{
						if (commandSource is PlayerCommandSource)
						{
							commandSource.ResetSource();
						}
					}
				}
				pausedDirector = null;
			}
			HoldingPause = pausedDirector != null;
		}

		private void UpdateWaitBanner(InputHub hub, bool waiting, bool fight)
		{
			bool flag = MenuFlow.Current != null && MenuFlow.Current.Shown == MenuFlow.Pantalla.Union;
			bool flag2 = waiting && !flag;
			int num = (flag2 ? ((hub.IsWaiting(0) ? 1 : 0) + (hub.IsWaiting(1) ? 2 : 0) + (fight ? 4 : 0) + Gamepad.all.Count * 8) : (-1));
			if (num == waitKey)
			{
				return;
			}
			waitKey = num;
			if (!flag2)
			{
				if (waitPlate != null)
				{
					waitPlate.gameObject.SetActive(value: false);
				}
				return;
			}
			Build();
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < 2; i++)
			{
				if (hub.IsWaiting(i))
				{
					InputHub.Slot slot = hub.Slots[i];
					string value = ((slot.lostDevice != null) ? BindingLabels.DeviceTitle(slot.lostDevice) : "MANDO");
					stringBuilder.Append("<b>JUGADOR ").Append(i + 1).Append(": <color=#EB4729>")
						.Append(value)
						.Append(" DESCONECTADO</color></b>\n");
				}
			}
			stringBuilder.Append("Vuelve a conectar el mando o pulsa cualquier botón en otro mando libre.");
			if (fight)
			{
				stringBuilder.Append("\n<color=#9A968C>Combate en pausa hasta que vuelva.</color>");
			}
			waitText.text = stringBuilder.ToString();
			waitPlate.gameObject.SetActive(value: true);
		}
	}
}
