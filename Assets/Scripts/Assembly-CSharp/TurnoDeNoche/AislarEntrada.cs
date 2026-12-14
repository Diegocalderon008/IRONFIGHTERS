using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace TurnoDeNoche
{
	public sealed class AislarEntrada : MonoBehaviour
	{
		public static int Retirados { get; private set; }

		private void Awake()
		{
			InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
			Retirar();
		}

		private void Update()
		{
			Retirar();
		}

		private static void Retirar()
		{
			ReadOnlyArray<InputDevice> devices = InputSystem.devices;
			for (int num = devices.Count - 1; num >= 0; num--)
			{
				InputDevice inputDevice = devices[num];
				if (inputDevice.native)
				{
					if (inputDevice is Gamepad || inputDevice is Joystick)
					{
						InputSystem.RemoveDevice(inputDevice);
						Retirados++;
					}
					else if (inputDevice is Pointer && inputDevice.enabled)
					{
						InputSystem.DisableDevice(inputDevice);
					}
				}
			}
		}
	}
}
