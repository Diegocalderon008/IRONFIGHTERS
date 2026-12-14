using UnityEngine;
using UnityEngine.InputSystem;

namespace TurnoDeNoche
{
	public sealed class PlayerCommandSource : ICommandSource
	{
		private readonly InputHub.Slot slot;

		private readonly InputAction mover;

		private readonly InputAction ligero;

		private readonly InputAction pesado;

		private readonly InputAction patada;

		private readonly InputAction tecnica;

		private readonly InputAction bloqueo;

		private readonly InputAction esquiva;

		private readonly InputAction super;

		private FighterCommand pending;

		public PlayerCommandSource(InputHub.Slot s)
		{
			slot = s;
			mover = s.combat.FindAction("Mover", throwIfNotFound: true);
			ligero = s.combat.FindAction("Ligero", throwIfNotFound: true);
			pesado = s.combat.FindAction("Pesado", throwIfNotFound: true);
			patada = s.combat.FindAction("Patada", throwIfNotFound: true);
			tecnica = s.combat.FindAction("Tecnica", throwIfNotFound: true);
			bloqueo = s.combat.FindAction("Bloqueo", throwIfNotFound: true);
			esquiva = s.combat.FindAction("Esquiva", throwIfNotFound: true);
			super = s.combat.FindAction("Super");
		}

		public void ResetSource()
		{
			pending = default;
		}

		public void Poll()
		{
			if (ligero != null && ligero.WasPressedThisFrame())
			{
				pending.ligero = true;
			}
			if (pesado != null && pesado.WasPressedThisFrame())
			{
				pending.pesado = true;
			}
			if (patada != null && patada.WasPressedThisFrame())
			{
				pending.patada = true;
			}
			if (tecnica != null && tecnica.WasPressedThisFrame())
			{
				pending.tecnica = true;
			}
			if (esquiva != null && esquiva.WasPressedThisFrame())
			{
				pending.esquiva = true;
			}
			if (super != null && super.WasPressedThisFrame())
			{
				pending.super = true;
			}
		}

		public FighterCommand Read(Fighter self, float dt)
		{
			Vector2 vector = ((mover != null) ? mover.ReadValue<Vector2>() : Vector2.zero);
			if (vector.sqrMagnitude > 1f)
			{
				vector.Normalize();
			}
			Vector3 vector2;
			Vector3 vector3;
			if (InputHub.CameraForwardOverride != null)
			{
				vector2 = InputHub.CameraForwardOverride();
				vector2.y = 0f;
				vector2 = ((vector2.sqrMagnitude > 1E-06f) ? vector2.normalized : Vector3.forward);
				vector3 = Vector3.Cross(Vector3.up, vector2);
			}
			else if (FightCamera.Current != null)
			{
				vector2 = FightCamera.Current.InputForward;
				vector3 = FightCamera.Current.InputRight;
			}
			else
			{
				vector2 = Vector3.forward;
				vector3 = Vector3.right;
			}
			FighterCommand result = pending;
			result.move = vector3 * vector.x + vector2 * vector.y;
			result.block = bloqueo != null && bloqueo.IsPressed();
			pending = default;
			return result;
		}
	}
}
