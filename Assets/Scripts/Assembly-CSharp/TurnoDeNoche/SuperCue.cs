using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct SuperCue
	{
		public float t;

		public string nombre;

		[Tooltip("\"atacante\" o \"victima\" (vacío = punto del ancla).")]
		public string quien;

		[Tooltip("Hueso (RobotRig.Bone) donde se ancla; \"SalidaVapor\" es la salida del brazo prensa.")]
		public string hueso;

		public float duracion;

		[Tooltip("Volumen o intensidad relativa (0 = 1).")]
		public float intensidad;
	}
}
