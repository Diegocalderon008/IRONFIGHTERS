using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	public sealed class PoseSignals : MonoBehaviour
	{
		[Range(0f, 1f)]
		public float apoyoL = 1f;

		[Range(0f, 1f)]
		public float apoyoR = 1f;

		[Range(0f, 1f)]
		public float piston;

		[Range(0f, 1f)]
		public float presion;

		[Range(0f, 1f)]
		public float ojos = 1f;

		[Tooltip("Remache: apertura de los seguros del antebrazo (0 cerrados, 1 abiertos). Lo animan los clips del súper.")]
		[Range(0f, 1f)]
		public float seguros;

		[Tooltip("Vértice: brillo de las articulaciones (0 apagadas, 1 encendidas). Lo animan los clips del súper.")]
		[Range(0f, 1f)]
		public float articulaciones;

		[Tooltip("Estela del súper (>0.5 emite). Lo animan los clips del súper.")]
		[Range(0f, 1f)]
		public float estela;
	}
}
