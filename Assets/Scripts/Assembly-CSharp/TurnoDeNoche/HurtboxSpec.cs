using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct HurtboxSpec
	{
		public string hueso;

		public Vector3 desde;

		public Vector3 hasta;

		public float radio;

		[Tooltip("Pieza de blindaje que recibe el daño visual y emite partículas.")]
		public string pieza;

		[Tooltip("Cuerpo: recibe cualquier golpe. Brazo: solo cuenta si el punto de contacto está cerca del torso. Pierna: solo patadas.")]
		public ZoneRole rol;
	}
}
