using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct SuperImpact
	{
		[Tooltip("Tiempo dentro de la secuencia (s).")]
		public float t;

		public int danio;

		[Tooltip("Hueso del atacante que golpea (para el punto exacto y la estela).")]
		public string huesoAtacante;

		[Tooltip("Hueso de la víctima donde se ancla el efecto y que retrocede (p. ej. \"Torso\", \"Hombro.L\").")]
		public string huesoVictima;

		[Tooltip("Dirección del golpe en espacio ancla (para chispas y retroceso de la pieza).")]
		public Vector3 direccion;

		[Tooltip("Pausa de impacto (ticks de 60 Hz) que congela la secuencia en ese instante.")]
		public int pausa;

		[Tooltip("Último golpe, lanza o derriba a la víctima.")]
		public bool remate;

		[Tooltip("Sonido del impacto (grupo de AudioHub).")]
		public string sonido;

		[Tooltip("Fuerza de la sacudida de cámara 0..1.")]
		public float sacudida;
	}
}
