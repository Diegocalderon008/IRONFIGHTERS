using UnityEngine;

namespace TurnoDeNoche
{
	public struct SuperCueEvent
	{
		public SuperData super;

		public SuperCue cue;

		public bool sound;

		public Fighter owner;

		public Transform anchor;

		public Vector3 position;

		public Vector3 forward;
	}
}
