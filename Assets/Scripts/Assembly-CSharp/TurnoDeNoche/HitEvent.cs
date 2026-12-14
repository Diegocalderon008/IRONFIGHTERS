using UnityEngine;

namespace TurnoDeNoche
{
	public struct HitEvent
	{
		public Fighter attacker;

		public Fighter defender;

		public MoveData move;

		public HitOutcome outcome;

		public WhiffReason whiff;

		public Vector3 point;

		public Vector3 direction;

		public string part;

		public int damage;

		public bool counter;

		public bool edge;

		public bool knockdown;

		public bool knockout;

		public bool flank;

		public string bone;

		public int zone;

		public Vector3 sweepDir;

		public float contactFrac;

		public string attackerBone;

		public bool dodgeCounter;

		public bool super;

		public int superIndex;

		public bool superFinisher;
	}
}
