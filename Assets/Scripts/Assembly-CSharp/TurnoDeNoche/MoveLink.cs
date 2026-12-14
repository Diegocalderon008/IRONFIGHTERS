using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct MoveLink
	{
		public MoveInput entrada;

		public MoveData destino;

		[Tooltip("Segundos desde el inicio del movimiento en que se abre la ventana.")]
		public float desde;

		public float hasta;

		[Tooltip("Solo si el golpe actual conectó o fue bloqueado.")]
		public bool soloSiToca;

		[TextArea(1, 3)]
		public string funcion;
	}
}
