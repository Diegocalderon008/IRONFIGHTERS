using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public sealed class CableSpec
	{
		public string nombre = "Cable";

		public Transform desde;

		public Vector3 offsetDesde;

		public Transform hasta;

		public Vector3 offsetHasta;

		public float radio = 0.018f;

		[Tooltip("Holgura: cuánto cuelga respecto a la distancia entre anclajes.")]
		public float holgura = 0.18f;

		public Material material;

		[NonSerialized]
		public Mesh mesh;

		[NonSerialized]
		public Spring3 sag;

		[NonSerialized]
		public bool init;

		[NonSerialized]
		public bool topologyReady;

		[NonSerialized]
		public GameObject view;
	}
}
