using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct SuperShot
	{
		public float t;

		public Vector3 posicion;

		public Vector3 mira;

		public float fov;

		[Tooltip("Corte seco al empezar este plano (si no, transición suave desde el anterior).")]
		public bool corte;

		[Tooltip("Segundos de transición desde el plano anterior cuando no hay corte.")]
		public float mezcla;

		[Tooltip("Desplazamiento lento del plano mientras dura (espacio ancla, metros por segundo).")]
		public Vector3 deriva;
	}
}
