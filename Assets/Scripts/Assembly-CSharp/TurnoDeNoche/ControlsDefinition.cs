using UnityEngine;
using UnityEngine.InputSystem;

namespace TurnoDeNoche
{
	public static class ControlsDefinition
	{
		public const string Teclado = "Teclado";

		public const string Mando = "Mando";

		public const string MapCombate = "Combate";

		public const string MapMenu = "Menu";

		public static readonly string[] CombatButtons = new string[10] { "Ligero", "Pesado", "Patada", "Tecnica", "Super", "Bloqueo", "Esquiva", "Pausa", "Reiniciar", "Zonas" };

		public static string ActionLabel(string action)
		{
			return action switch
			{
				"Ligero" => "Golpe ligero", 
				"Pesado" => "Golpe pesado", 
				"Patada" => "Patada", 
				"Tecnica" => "Técnica", 
				"Super" => "Súper", 
				"Bloqueo" => "Bloqueo (mantener)", 
				"Esquiva" => "Esquiva (+ dirección)", 
				"Pausa" => "Pausa", 
				"Reiniciar" => "Reiniciar (entrenamiento)", 
				"Zonas" => "Zonas de impacto", 
				"Mover" => "Moverse", 
				"Navegar" => "Navegar", 
				"Aceptar" => "Aceptar", 
				"Volver" => "Volver", 
				_ => action, 
			};
		}

		public static InputActionAsset Build()
		{
			InputActionAsset inputActionAsset = ScriptableObject.CreateInstance<InputActionAsset>();
			inputActionAsset.name = "Controles";
			inputActionAsset.AddControlScheme("Teclado").WithBindingGroup("Teclado").WithRequiredDevice("<Keyboard>")
				.WithOptionalDevice("<Mouse>");
			inputActionAsset.AddControlScheme("Mando").WithBindingGroup("Mando").WithRequiredDevice("<Gamepad>");
			InputActionMap map = new InputActionMap("Combate");
			InputAction action = map.AddAction("Mover", InputActionType.Value, null, null, null, null, "Vector2");
			action.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w", "Teclado").With("Down", "<Keyboard>/s", "Teclado")
				.With("Left", "<Keyboard>/a", "Teclado")
				.With("Right", "<Keyboard>/d", "Teclado");
			action.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow", "Teclado").With("Down", "<Keyboard>/downArrow", "Teclado")
				.With("Left", "<Keyboard>/leftArrow", "Teclado")
				.With("Right", "<Keyboard>/rightArrow", "Teclado");
			action.AddBinding("<Gamepad>/leftStick", null, "StickDeadzone(min=0.2,max=0.95)", "Mando");
			action.AddBinding("<Gamepad>/dpad", null, null, "Mando");
			Button(map, "Ligero", "<Keyboard>/j", "<Gamepad>/buttonWest");
			Button(map, "Pesado", "<Keyboard>/k", "<Gamepad>/buttonNorth");
			Button(map, "Patada", "<Keyboard>/l", "<Gamepad>/buttonSouth");
			Button(map, "Tecnica", "<Keyboard>/i", "<Gamepad>/buttonEast");
			Button(map, "Super", "<Keyboard>/o", "<Gamepad>/rightTrigger");
			Button(map, "Bloqueo", "<Keyboard>/leftShift", "<Gamepad>/rightShoulder").AddBinding("<Gamepad>/leftTrigger", null, null, "Mando");
			Button(map, "Esquiva", "<Keyboard>/space", "<Gamepad>/leftShoulder");
			Button(map, "Pausa", "<Keyboard>/escape", "<Gamepad>/start");
			Button(map, "Reiniciar", "<Keyboard>/r", "<Gamepad>/select");
			Button(map, "Zonas", "<Keyboard>/f2", "<Gamepad>/rightStickPress");
			inputActionAsset.AddActionMap(map);
			InputActionMap map2 = new InputActionMap("Menu");
			InputAction action2 = map2.AddAction("Navegar", InputActionType.Value, null, null, null, null, "Vector2");
			action2.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w", "Teclado").With("Down", "<Keyboard>/s", "Teclado")
				.With("Left", "<Keyboard>/a", "Teclado")
				.With("Right", "<Keyboard>/d", "Teclado");
			action2.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow", "Teclado").With("Down", "<Keyboard>/downArrow", "Teclado")
				.With("Left", "<Keyboard>/leftArrow", "Teclado")
				.With("Right", "<Keyboard>/rightArrow", "Teclado");
			action2.AddBinding("<Gamepad>/leftStick", null, "StickDeadzone(min=0.35,max=0.95)", "Mando");
			action2.AddBinding("<Gamepad>/dpad", null, null, "Mando");
			InputAction action3 = Button(map2, "Aceptar", "<Keyboard>/enter", "<Gamepad>/buttonSouth");
			action3.AddBinding("<Keyboard>/numpadEnter", null, null, "Teclado");
			action3.AddBinding("<Keyboard>/j", null, null, "Teclado");
			action3.AddBinding("<Keyboard>/space", null, null, "Teclado");
			Button(map2, "Volver", "<Keyboard>/escape", "<Gamepad>/buttonEast").AddBinding("<Keyboard>/backspace", null, null, "Teclado");
			inputActionAsset.AddActionMap(map2);
			return inputActionAsset;
		}

		private static InputAction Button(InputActionMap map, string name, string key, string pad)
		{
			InputAction inputAction = map.AddAction(name, InputActionType.Button);
			inputAction.AddBinding(key, null, null, "Teclado");
			inputAction.AddBinding(pad, null, null, "Mando");
			return inputAction;
		}
	}
}
