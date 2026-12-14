using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct SuperRootKey
	{
		public float t;

		public Vector3 pos;

		[Tooltip("Yaw en grados en espacio ancla (0 = mirando +Z, 180 = mirando al atacante).")]
		public float yaw;

		[Tooltip("Suavizado entre la clave anterior y esta.")]
		public bool suave;
	}
}
