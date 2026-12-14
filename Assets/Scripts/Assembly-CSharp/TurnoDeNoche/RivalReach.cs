using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct RivalReach
	{
		[Tooltip("RobotData.id del rival.")]
		public string rival;

		public float alcance;
	}
}
