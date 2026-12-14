using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public sealed class ArmorPart
	{
		public string nombre;

		public Transform[] placas = Array.Empty<Transform>();

		[Tooltip("Si se desprende al acumular mucho daño.")]
		public bool desprendible;

		[NonSerialized]
		public float damage;

		[NonSerialized]
		public Vector3[] basePos;

		[NonSerialized]
		public Quaternion[] baseRot;

		[NonSerialized]
		public Transform[] baseParent;

		[NonSerialized]
		public Renderer[] renderers;

		[NonSerialized]
		public bool detached;

		[NonSerialized]
		public Vector3 dentAxis;

		[NonSerialized]
		public Vector3[] dentPos;

		[NonSerialized]
		public Color[] baseEmissive;

		[NonSerialized]
		public Vector3 pushDir;

		[NonSerialized]
		public float pushTime = -1f;

		[NonSerialized]
		public float pushAmp;

		[NonSerialized]
		public float flashTime = -1f;

		[NonSerialized]
		public float flashAmp;
	}
}
