using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace TurnoDeNoche
{
	public static class BindingLabels
	{
		private static readonly Dictionary<string, string> Keys = new Dictionary<string, string>
		{
			{ "space", "Espacio" },
			{ "leftShift", "Mayús izq." },
			{ "rightShift", "Mayús der." },
			{ "leftCtrl", "Ctrl izq." },
			{ "rightCtrl", "Ctrl der." },
			{ "leftAlt", "Alt" },
			{ "rightAlt", "Alt Gr" },
			{ "escape", "Esc" },
			{ "enter", "Intro" },
			{ "numpadEnter", "Intro (num.)" },
			{ "backspace", "Retroceso" },
			{ "tab", "Tab" },
			{ "capsLock", "Bloq Mayús" },
			{ "upArrow", "↑" },
			{ "downArrow", "↓" },
			{ "leftArrow", "←" },
			{ "rightArrow", "→" },
			{ "delete", "Supr" },
			{ "insert", "Insert" },
			{ "home", "Inicio" },
			{ "end", "Fin" },
			{ "pageUp", "Re Pág" },
			{ "pageDown", "Av Pág" },
			{ "comma", "," },
			{ "period", "." },
			{ "slash", "-" },
			{ "semicolon", "Ñ" },
			{ "quote", "\u00b4" },
			{ "leftBracket", "`" },
			{ "rightBracket", "+" },
			{ "backslash", "Ç" },
			{ "minus", "'" },
			{ "equals", "¡" }
		};

		public static PadFamily Family(InputDevice device)
		{
			if (device == null)
			{
				return PadFamily.Generico;
			}
			string text = device.layout + " " + device.description.manufacturer + " " + device.description.product;
			text = text.ToLowerInvariant();
			if (text.Contains("dualshock") || text.Contains("dualsense") || text.Contains("sony") || text.Contains("playstation"))
			{
				return PadFamily.PlayStation;
			}
			if (text.Contains("xinput") || text.Contains("xbox") || text.Contains("microsoft"))
			{
				return PadFamily.Xbox;
			}
			if (text.Contains("switch") || text.Contains("nintendo"))
			{
				return PadFamily.Switch;
			}
			return PadFamily.Generico;
		}

		public static string DeviceName(InputDevice device)
		{
			if (device == null)
			{
				return "—";
			}
			if (device is Keyboard)
			{
				return "Teclado";
			}
			return Family(device) switch
			{
				PadFamily.Xbox => "Mando Xbox", 
				PadFamily.PlayStation => "Mando PlayStation", 
				PadFamily.Switch => "Mando Switch Pro", 
				_ => "Mando", 
			};
		}

		public static string DeviceTitle(InputDevice device)
		{
			if (device == null)
			{
				return "—";
			}
			if (device is Keyboard)
			{
				return "TECLADO";
			}
			if (!(device is Gamepad))
			{
				if (device.displayName == null)
				{
					return "DISPOSITIVO";
				}
				return device.displayName.ToUpperInvariant();
			}
			int num = InputHub.I.PadNumber(device);
			return string.Concat(str1: Family(device) switch
			{
				PadFamily.Xbox => " (Xbox)", 
				PadFamily.PlayStation => " (PlayStation)", 
				PadFamily.Switch => " (Switch Pro)", 
				_ => "", 
			}, str0: (num > 0) ? ("MANDO " + num) : "MANDO");
		}

		public static string AcceptKey(InputDevice device)
		{
			if (!(device is Gamepad))
			{
				return "Intro";
			}
			return Pad("buttonSouth", Family(device));
		}

		public static string BackKey(InputDevice device)
		{
			if (!(device is Gamepad))
			{
				return "Esc";
			}
			return Pad("buttonEast", Family(device));
		}

		public static string Pad(string control, PadFamily f)
		{
			bool flag = f == PadFamily.PlayStation;
			bool flag2 = f == PadFamily.Switch;
			bool flag3 = f == PadFamily.Generico;
			switch (control)
			{
			case "buttonSouth":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "A";
						}
						return "A / Cruz";
					}
					return "B";
				}
				return "Cruz";
			case "buttonEast":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "B";
						}
						return "B / Círculo";
					}
					return "A";
				}
				return "Círculo";
			case "buttonWest":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "X";
						}
						return "X / Cuadrado";
					}
					return "Y";
				}
				return "Cuadrado";
			case "buttonNorth":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "Y";
						}
						return "Y / Triángulo";
					}
					return "X";
				}
				return "Triángulo";
			case "leftShoulder":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "LB";
						}
						return "LB / L1";
					}
					return "L";
				}
				return "L1";
			case "rightShoulder":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "RB";
						}
						return "RB / R1";
					}
					return "R";
				}
				return "R1";
			case "leftTrigger":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "LT";
						}
						return "LT / L2";
					}
					return "ZL";
				}
				return "L2";
			case "rightTrigger":
				if (!flag)
				{
					if (!flag2)
					{
						if (!flag3)
						{
							return "RT";
						}
						return "RT / R2";
					}
					return "ZR";
				}
				return "R2";
			case "start":
				if (!flag)
				{
					if (!flag2)
					{
						return "Menú";
					}
					return "+";
				}
				return "Options";
			case "select":
				if (!flag)
				{
					if (!flag2)
					{
						return "Vista";
					}
					return "−";
				}
				return "Share";
			case "leftStickPress":
				if (!flag)
				{
					return "Stick izq. (pulsar)";
				}
				return "L3";
			case "rightStickPress":
				if (!flag)
				{
					return "Stick der. (pulsar)";
				}
				return "R3";
			case "leftStick":
				return "Stick izquierdo";
			case "rightStick":
				return "Stick derecho";
			case "dpad":
				return "Cruceta";
			default:
				return control;
			}
		}

		public static string For(InputAction action, string scheme, InputDevice device)
		{
			if (action == null)
			{
				return "?";
			}
			List<string> list = new List<string>();
			ReadOnlyArray<InputBinding> bindings = action.bindings;
			int num = ((action.name == "Aceptar" || action.name == "Volver") ? 1 : 2);
			for (int i = 0; i < bindings.Count; i++)
			{
				InputBinding inputBinding = bindings[i];
				if (inputBinding.isComposite || inputBinding.isPartOfComposite || (!string.IsNullOrEmpty(scheme) && (inputBinding.groups == null || !inputBinding.groups.Contains(scheme))))
				{
					continue;
				}
				string effectivePath = inputBinding.effectivePath;
				if (!(effectivePath == "<Keyboard>/numpadEnter") || !list.Contains(Keys["enter"]))
				{
					string text = PathLabel(effectivePath, device);
					if (!string.IsNullOrEmpty(text) && !list.Contains(text))
					{
						list.Add(text);
					}
					if (list.Count >= num)
					{
						break;
					}
				}
			}
			if (list.Count == 0)
			{
				if (action.name == "Mover" || action.name == "Navegar")
				{
					if (!(scheme == "Mando"))
					{
						return CompositeLabel(action, scheme);
					}
					return "Stick izquierdo";
				}
				return "—";
			}
			return string.Join(" / ", list);
		}

		private static string CompositeLabel(InputAction action, string scheme)
		{
			ReadOnlyArray<InputBinding> bindings = action.bindings;
			List<string> list = new List<string>();
			for (int i = 0; i < bindings.Count; i++)
			{
				InputBinding inputBinding = bindings[i];
				if (!inputBinding.isPartOfComposite)
				{
					if (list.Count >= 4)
					{
						break;
					}
				}
				else if (inputBinding.groups != null && inputBinding.groups.Contains(scheme))
				{
					list.Add(PathLabel(inputBinding.effectivePath, null));
					if (list.Count >= 4)
					{
						break;
					}
				}
			}
			if (list.Count != 4)
			{
				return "WASD";
			}
			return list[0] + list[2] + list[1] + list[3];
		}

		public static string PathLabel(string path, InputDevice device)
		{
			if (string.IsNullOrEmpty(path))
			{
				return null;
			}
			int num = path.LastIndexOf('/');
			string text = ((num >= 0) ? path.Substring(num + 1) : path);
			if (path.StartsWith("<Keyboard>"))
			{
				if (Keys.TryGetValue(text, out var value))
				{
					return value;
				}
				if (text.StartsWith("numpad"))
				{
					return "Num " + text.Substring(6);
				}
				if (text.Length == 1)
				{
					return text.ToUpperInvariant();
				}
				if (text.StartsWith("f") && text.Length <= 3)
				{
					return text.ToUpperInvariant();
				}
				if (text.StartsWith("digit"))
				{
					return text.Substring(5);
				}
				return text;
			}
			if (path.StartsWith("<Gamepad>") || path.StartsWith("<XInputController>") || path.StartsWith("<DualShockGamepad>"))
			{
				return Pad(text, Family(device));
			}
			if (path.StartsWith("<Mouse>"))
			{
				if (!(text == "leftButton"))
				{
					if (!(text == "rightButton"))
					{
						return text;
					}
					return "Clic der.";
				}
				return "Clic izq.";
			}
			return text;
		}
	}
}
