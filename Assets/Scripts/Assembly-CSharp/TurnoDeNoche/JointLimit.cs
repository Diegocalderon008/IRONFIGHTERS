using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct JointLimit
	{
		public string hueso;

		public Vector3 min;

		public Vector3 max;
	}
}
