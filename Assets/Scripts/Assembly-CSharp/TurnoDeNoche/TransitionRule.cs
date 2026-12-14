using System;

namespace TurnoDeNoche
{
	[Serializable]
	public struct TransitionRule
	{
		public string desde;

		public string hacia;

		public float segundos;
	}
}
