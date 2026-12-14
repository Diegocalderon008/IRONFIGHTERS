using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TurnoDeNoche
{
	public static class TestInput
	{
		public static Keyboard Kb => Keyboard.current;

		public static void Hold(params Key[] keys)
		{
			if (Kb != null)
			{
				InputSystem.QueueStateEvent(Kb, new KeyboardState(keys));
			}
		}

		public static void ReleaseKeys()
		{
			if (Kb != null)
			{
				InputSystem.QueueStateEvent<KeyboardState>(Kb, default);
			}
		}

		public static IEnumerator Tap(params Key[] keys)
		{
			Hold(keys);
			yield return null;
			yield return null;
			ReleaseKeys();
			yield return null;
			yield return null;
		}

		public static IEnumerator TapWhileHolding(Key[] held, params Key[] keys)
		{
			Key[] array = new Key[held.Length + keys.Length];
			held.CopyTo(array, 0);
			keys.CopyTo(array, held.Length);
			Hold(array);
			yield return null;
			yield return null;
			Hold(held);
			yield return null;
			yield return null;
		}

		public static void PadState(Gamepad g, Vector2 stick, float rightTrigger = 0f, float leftTrigger = 0f, params GamepadButton[] buttons)
		{
			if (g != null)
			{
				GamepadState state = new GamepadState
				{
					leftStick = stick,
					rightTrigger = rightTrigger,
					leftTrigger = leftTrigger
				};
				foreach (GamepadButton button in buttons)
				{
					state = state.WithButton(button);
				}
				InputSystem.QueueStateEvent(g, state);
			}
		}

		public static IEnumerator TapPad(Gamepad g, GamepadButton b)
		{
			InputSystem.QueueStateEvent(g, default(GamepadState).WithButton(b));
			yield return null;
			yield return null;
			InputSystem.QueueStateEvent<GamepadState>(g, default);
			yield return null;
			yield return null;
		}

		public static IEnumerator TapTrigger(Gamepad g, bool right)
		{
			InputSystem.QueueStateEvent(g, right ? new GamepadState
			{
				rightTrigger = 1f
			} : new GamepadState
			{
				leftTrigger = 1f
			});
			yield return null;
			yield return null;
			InputSystem.QueueStateEvent<GamepadState>(g, default);
			yield return null;
			yield return null;
		}
	}
}
