using System;
using UnityEngine;

namespace TurnoDeNoche
{
	public sealed class AIBrain : ICommandSource
	{
		private struct Seen
		{
			public float time;

			public bool valid;

			public bool attacking;

			public bool startup;

			public bool recovery;

			public bool dodging;

			public bool blocking;

			public bool down;

			public bool neutral;

			public HitOutcome outcome;

			public MoveData move;

			public int serial;

			public float stateTime;
		}

		private struct Habit
		{
			public MoveData move;

			public float time;
		}

		private enum Intent
		{
			Acercarse = 0,
			Mantener = 1,
			Retirarse = 2,
			Rodear = 3,
			Esperar = 4
		}

		private enum Kind
		{
			Normal = 0,
			Combo = 1,
			Castigo = 2,
			Contra = 3,
			Abertura = 4,
			Super = 5
		}

		private enum Persona
		{
			Remache = 0,
			Vertice = 1
		}

		private const int RingSize = 64;

		private const int HabitSize = 24;

		private const float HabitWindow = 8f;

		private const float DodgeLead = 0.17f;

		private readonly AIDifficulty difficulty;

		private readonly float blockChance;

		private readonly float dodgeChance;

		private readonly float punishChance;

		private readonly float chainL2;

		private readonly float linkHeavy;

		private readonly float superCancel;

		private readonly float superUse;

		private readonly float superCooldown;

		private readonly float confirmDelay;

		private readonly float openingEvery;

		private readonly float standoff;

		private readonly float telegraph;

		private readonly float rhythmMin;

		private readonly float rhythmMax;

		private readonly float decisionMin;

		private readonly float decisionMax;

		private readonly float misjudgeChance;

		private readonly float backstepChance;

		private readonly float moveSpeed;

		private readonly int memory;

		private readonly int seed;

		private readonly System.Random master;

		private System.Random rng;

		private int resets;

		private readonly Seen[] ring = new Seen[64];

		private int ringHead = -1;

		private int ringCount;

		private readonly Habit[] habits = new Habit[24];

		private int habitHead;

		private int habitSerial = int.MinValue;

		private float clock;

		private RobotData personaData;

		private Persona persona;

		private bool ownKnown;

		private bool wasAttacking;

		private int ownSerial;

		private Kind ownKind;

		private Kind pressedKind;

		private float pressedClock = -99f;

		private float lastAttackClock;

		private float nextAttackAllowed;

		private float hesitateUntil;

		private int contactSerial = int.MinValue;

		private float contactClock;

		private bool followDecided;

		private MoveInput followUp;

		private float lastSuperClock = -99f;

		private float superReadySince = -1f;

		private int reactedSerial = int.MinValue;

		private int punishedSerial = int.MinValue;

		private int blockSerial = int.MinValue;

		private int dodgedSerial = int.MinValue;

		private int readSerial = int.MinValue;

		private int counterDoneSerial = int.MinValue;

		private int counterWindowSerial = int.MinValue;

		private int oppCounterSerial = int.MinValue;

		private float blockHold;

		private float dodgeCooldown;

		private bool counterRoll;

		private MoveInput afterDodge;

		private bool pending;

		private bool pendingDodge;

		private bool pendingTecnica;

		private float pendingAt;

		private MoveInput pendingInput;

		private Kind pendingKind;

		private Vector3 pendingDir;

		private MoveData planMove;

		private Kind planKind;

		private float planDeadline;

		private float planMargin;

		private float planTelegraph;

		private bool planForced;

		private Intent intent;

		private float intentTimer;

		private float intentDist;

		private float decisionTimer;

		private float retreatTimer;

		private int sideSign = 1;

		private float sideFlipAllowed;

		private bool approaching;

		private float openingTimer;

		private float openingSetupUntil = -1f;

		private MoveData openingMove;

		private int pistonUses;

		private bool oppWasDown;

		private bool okiDone;

		private MoveData okiMove;

		private float oppBlockingSince = -1f;

		public float Reaction { get; private set; }

		public AIDifficulty Difficulty => difficulty;

		public AIBrain(AIDifficulty d, int seed)
		{
			difficulty = d;
			this.seed = seed;
			switch (d)
			{
			case AIDifficulty.Facil:
				Reaction = 0.4f;
				blockChance = 0.25f;
				dodgeChance = 0.1f;
				punishChance = 0.35f;
				chainL2 = 0f;
				linkHeavy = 0f;
				superCancel = 0f;
				superUse = 0.3f;
				superCooldown = 20f;
				confirmDelay = 0.12f;
				openingEvery = 6f;
				standoff = 1.8f;
				telegraph = 0.32f;
				rhythmMin = 0.55f;
				rhythmMax = 0.7f;
				decisionMin = 0.3f;
				decisionMax = 0.3f;
				misjudgeChance = 0.22f;
				backstepChance = 0.05f;
				moveSpeed = 0.8f;
				memory = 0;
				break;
			case AIDifficulty.Dificil:
				Reaction = 0.18f;
				blockChance = 0.75f;
				dodgeChance = 0.55f;
				punishChance = 0.92f;
				chainL2 = 0.5f;
				linkHeavy = 0.8f;
				superCancel = 0.85f;
				superUse = 0.85f;
				superCooldown = 5f;
				confirmDelay = 0.03f;
				openingEvery = 26f;
				standoff = 1.2f;
				telegraph = 0f;
				rhythmMin = 0.08f;
				rhythmMax = 0.28f;
				decisionMin = 0.08f;
				decisionMax = 0.16f;
				misjudgeChance = 0.04f;
				backstepChance = 0.3f;
				moveSpeed = 1f;
				memory = 2;
				break;
			default:
				Reaction = 0.28f;
				blockChance = 0.5f;
				dodgeChance = 0.3f;
				punishChance = 0.7f;
				chainL2 = 0.6f;
				linkHeavy = 0.45f;
				superCancel = 0f;
				superUse = 0.6f;
				superCooldown = 8f;
				confirmDelay = 0.07f;
				openingEvery = 9f;
				standoff = 1.2f;
				telegraph = 0f;
				rhythmMin = 0.18f;
				rhythmMax = 0.45f;
				decisionMin = 0.14f;
				decisionMax = 0.26f;
				misjudgeChance = 0.12f;
				backstepChance = 0.15f;
				moveSpeed = 1f;
				memory = 1;
				break;
			}
			master = new System.Random(seed * 7919 + Environment.TickCount);
			Reseed();
			openingTimer = NextOpening();
		}

		public void ResetSource()
		{
			Reseed();
			ringCount = 0;
			ringHead = -1;
			ownKnown = false;
			wasAttacking = false;
			ownKind = (pressedKind = Kind.Normal);
			contactSerial = int.MinValue;
			followDecided = false;
			followUp = MoveInput.Ninguno;
			reactedSerial = (punishedSerial = (blockSerial = (dodgedSerial = (readSerial = int.MinValue))));
			counterDoneSerial = (counterWindowSerial = (oppCounterSerial = int.MinValue));
			blockHold = (dodgeCooldown = 0f);
			counterRoll = false;
			afterDodge = MoveInput.Ninguno;
			pending = false;
			ClearPlan();
			intent = Intent.Acercarse;
			intentTimer = (retreatTimer = 0f);
			approaching = false;
			decisionTimer = Range(0.1f, 0.35f);
			lastAttackClock = clock;
			nextAttackAllowed = clock;
			hesitateUntil = 0f;
			openingTimer = NextOpening();
			openingSetupUntil = -1f;
			openingMove = null;
			pistonUses = 0;
			oppWasDown = (okiDone = false);
			okiMove = null;
			oppBlockingSince = -1f;
			sideSign = ((R() < 0.5f) ? 1 : (-1));
			sideFlipAllowed = clock;
		}

		private void Reseed()
		{
			resets++;
			rng = new System.Random(master.Next() ^ (resets * 486187739) ^ seed);
		}

		private float R()
		{
			return (float)rng.NextDouble();
		}

		private float Range(float a, float b)
		{
			return a + (b - a) * R();
		}

		private float NextOpening()
		{
			return openingEvery * Range(0.8f, 1.2f);
		}

		public FighterCommand Read(Fighter self, float dt)
		{
			FighterCommand cmd = default;
			if (self == null || self.data == null)
			{
				return cmd;
			}
			Fighter opponent = self.Opponent;
			if (opponent == null || opponent.data == null)
			{
				return cmd;
			}
			clock += dt;
			if ((object)personaData != self.data)
			{
				personaData = self.data;
				persona = ((!ExpansionRoster.HeavyPersona(self.data.id)) ? Persona.Vertice : Persona.Remache);
			}
			CombatDirector instance = CombatDirector.Instance;
			if (self.InSuperSequence || opponent.InSuperSequence || (instance != null && instance.SuperSequenceActive))
			{
				DropPlans();
				return cmd;
			}
			Record(opponent);
			Seen seen = Perceive(Reaction);
			TrackOwn(self);
			TrackHabits(in seen);
			TickTimers(dt);
			if (self.IsKO || opponent.IsKO)
			{
				return cmd;
			}
			float distanceToOpponent = self.DistanceToOpponent;
			Vector3 toOpponent = self.ToOpponent;
			if (self.IsAttacking)
			{
				WhileAttacking(self, opponent, ref cmd);
				return cmd;
			}
			if (self.IsDodging)
			{
				WhileDodging(self, opponent, distanceToOpponent, ref cmd);
				return cmd;
			}
			if (!self.CanAct)
			{
				pending = false;
				if (blockHold > 0f || (difficulty != AIDifficulty.Facil && self.State == FighterState.BloqueoImpacto && opponent.IsAttacking))
				{
					cmd.block = true;
				}
				return cmd;
			}
			if (clock < hesitateUntil)
			{
				return cmd;
			}
			if (pending)
			{
				RunPending(self, opponent, ref cmd);
				return cmd;
			}
			if (CounterChance(self, opponent, distanceToOpponent, ref cmd))
			{
				return cmd;
			}
			if (React(self, opponent, in seen, distanceToOpponent, ref cmd))
			{
				return cmd;
			}
			if (Punish(self, opponent, in seen, distanceToOpponent, ref cmd))
			{
				return cmd;
			}
			if (HoldBlock(opponent, dt, ref cmd))
			{
				return cmd;
			}
			if (DefendCounterWindow(opponent, ref cmd))
			{
				return cmd;
			}
			if (Oki(self, opponent, distanceToOpponent, toOpponent, ref cmd))
			{
				return cmd;
			}
			TrackOppBlocking(in seen);
			if (clock - lastAttackClock > standoff)
			{
				ForceEngage(self, opponent, distanceToOpponent);
			}
			if (Opening(self, opponent, in seen, distanceToOpponent, toOpponent, ref cmd))
			{
				return cmd;
			}
			if (RunPlan(self, opponent, distanceToOpponent, toOpponent, ref cmd))
			{
				return cmd;
			}
			bool flag = intent == Intent.Acercarse || intentTimer <= 0f;
			if ((decisionTimer <= 0f) & flag)
			{
				decisionTimer = Range(decisionMin, decisionMax);
				Decide(self, opponent, in seen, distanceToOpponent, ref cmd);
				if (cmd.AnyPress)
				{
					return cmd;
				}
				if (blockHold > 0f)
				{
					cmd.block = true;
					return cmd;
				}
				if (RunPlan(self, opponent, distanceToOpponent, toOpponent, ref cmd))
				{
					return cmd;
				}
			}
			Steer(self, opponent, distanceToOpponent, toOpponent, ref cmd);
			return cmd;
		}

		private void TickTimers(float dt)
		{
			intentTimer -= dt;
			decisionTimer -= dt;
			blockHold -= dt;
			retreatTimer -= dt;
			dodgeCooldown -= dt;
			openingTimer -= dt;
		}

		private void DropPlans()
		{
			ClearPlan();
			pending = false;
			blockHold = 0f;
			followUp = MoveInput.Ninguno;
			followDecided = true;
			afterDodge = MoveInput.Ninguno;
			ringCount = 0;
			ringHead = -1;
			approaching = false;
			intent = Intent.Acercarse;
			intentTimer = 0f;
			lastAttackClock = clock;
		}

		private void Record(Fighter opp)
		{
			ringHead = (ringHead + 1) % 64;
			if (ringCount < 64)
			{
				ringCount++;
			}
			ref Seen reference = ref ring[ringHead];
			reference.time = clock;
			reference.valid = true;
			reference.attacking = opp.IsAttacking;
			reference.startup = opp.InStartup;
			reference.recovery = opp.IsAttacking && opp.InRecovery;
			reference.dodging = opp.IsDodging;
			reference.blocking = opp.IsBlocking;
			reference.down = opp.IsDown;
			reference.neutral = opp.CanAct;
			reference.outcome = opp.MoveOutcome;
			reference.move = opp.Move;
			reference.serial = opp.MoveSerial;
			reference.stateTime = opp.StateTime;
		}

		private Seen Perceive(float delay)
		{
			float num = clock - delay + 0.0001f;
			for (int i = 0; i < ringCount; i++)
			{
				int num2 = (ringHead - i + 64) % 64;
				if (ring[num2].time <= num)
				{
					return ring[num2];
				}
			}
			return default;
		}

		private void TrackHabits(in Seen seen)
		{
			if (memory != 0 && seen.valid && seen.serial != habitSerial)
			{
				habitSerial = seen.serial;
				if (seen.attacking && !(seen.move == null) && !seen.move.IsSuper)
				{
					habits[habitHead].move = seen.move;
					habits[habitHead].time = clock;
					habitHead = (habitHead + 1) % 24;
				}
			}
		}

		private int HabitCount(MoveData move)
		{
			if (move == null)
			{
				return 0;
			}
			int num = 0;
			for (int i = 0; i < 24; i++)
			{
				if ((object)habits[i].move == move && clock - habits[i].time <= 8f)
				{
					num++;
				}
			}
			return num;
		}

		private bool IsHabit(MoveData move, int threshold)
		{
			if (memory > 0)
			{
				return HabitCount(move) >= threshold;
			}
			return false;
		}

		private MoveData TopHabit(int threshold)
		{
			MoveData result = null;
			int num = threshold - 1;
			for (int i = 0; i < 24; i++)
			{
				MoveData move = habits[i].move;
				if (!(move == null) && !(clock - habits[i].time > 8f))
				{
					int num2 = HabitCount(move);
					if (num2 > num)
					{
						num = num2;
						result = move;
					}
				}
			}
			return result;
		}

		private void TrackOppBlocking(in Seen seen)
		{
			if (seen.valid && seen.blocking)
			{
				if (oppBlockingSince < 0f)
				{
					oppBlockingSince = clock;
				}
			}
			else
			{
				oppBlockingSince = -1f;
			}
		}

		private void TrackOwn(Fighter self)
		{
			if (!ownKnown)
			{
				ownKnown = true;
				ownSerial = self.MoveSerial;
				wasAttacking = self.IsAttacking;
				return;
			}
			if (clock - pressedClock > 0.35f)
			{
				pressedKind = Kind.Normal;
			}
			if (self.MoveSerial != ownSerial)
			{
				ownSerial = self.MoveSerial;
				contactSerial = int.MinValue;
				followDecided = false;
				followUp = MoveInput.Ninguno;
				if (self.IsAttacking)
				{
					lastAttackClock = clock;
					ownKind = pressedKind;
					if (self.Move != null && self.Move.IsSuper)
					{
						ownKind = Kind.Super;
						lastSuperClock = clock;
					}
				}
				else
				{
					ownKind = Kind.Normal;
				}
				pressedKind = Kind.Normal;
			}
			if (wasAttacking && !self.IsAttacking)
			{
				OnOwnAttackEnded();
			}
			wasAttacking = self.IsAttacking;
		}

		private void OnOwnAttackEnded()
		{
			nextAttackAllowed = clock + Range(rhythmMin, rhythmMax);
			if (ownKind == Kind.Abertura)
			{
				hesitateUntil = clock + ((difficulty == AIDifficulty.Dificil) ? 0.15f : 0.3f);
				nextAttackAllowed += 0.3f;
				intent = Intent.Acercarse;
			}
			else if (difficulty == AIDifficulty.Facil)
			{
				retreatTimer = 0.45f;
				intent = Intent.Retirarse;
				intentTimer = retreatTimer;
			}
			else if (persona == Persona.Vertice && ownKind != Kind.Super && R() < 0.55f)
			{
				retreatTimer = Range(0.3f, 0.55f);
				intent = Intent.Retirarse;
				intentTimer = retreatTimer;
			}
		}

		private void WhileAttacking(Fighter self, Fighter opp, ref FighterCommand cmd)
		{
			MoveData move = self.Move;
			if (move == null || move.IsSuper || ownKind == Kind.Abertura)
			{
				return;
			}
			HitOutcome moveOutcome = self.MoveOutcome;
			if (moveOutcome != HitOutcome.Impacto && moveOutcome != HitOutcome.Bloqueo)
			{
				return;
			}
			if (contactSerial != self.MoveSerial)
			{
				contactSerial = self.MoveSerial;
				contactClock = clock;
				followDecided = false;
				followUp = MoveInput.Ninguno;
			}
			if (clock - contactClock < confirmDelay)
			{
				return;
			}
			if (!followDecided)
			{
				followDecided = true;
				followUp = ChooseFollowUp(self, move, moveOutcome == HitOutcome.Impacto);
			}
			if (followUp == MoveInput.Ninguno)
			{
				return;
			}
			if (followUp == MoveInput.Super)
			{
				float num = ((self.data.cancelSuperVentana > 0f) ? self.data.cancelSuperVentana : 0.25f);
				if (!self.SuperReady || self.StateTime > move.ActiveEnd + num)
				{
					followUp = MoveInput.Ninguno;
				}
				else if (!(self.StateTime < move.ActiveEnd - 0.05f))
				{
					Press(ref cmd, MoveInput.Super, Kind.Super);
					followUp = MoveInput.Ninguno;
				}
			}
			else
			{
				Press(ref cmd, followUp, Kind.Combo);
				followUp = MoveInput.Ninguno;
			}
		}

		private MoveInput ChooseFollowUp(Fighter self, MoveData m, bool hit)
		{
			if (difficulty == AIDifficulty.Facil)
			{
				return MoveInput.Ninguno;
			}
			RobotData data = self.data;
			bool flag = (object)m == data.ligero;
			bool flag2 = !flag && m.entrada == MoveInput.Ligero;
			bool flag3 = m.pesado || (object)m == data.pesado;
			bool flag4 = data.pesado != null && self.Energy >= data.pesado.costeEnergia;
			float num = R();
			if (hit && superCancel > 0f && self.SuperReady)
			{
				bool num2;
				if (!flag3)
				{
					if (!flag2)
					{
						goto IL_00b2;
					}
					num2 = num < superCancel * 0.35f;
				}
				else
				{
					num2 = num < superCancel;
				}
				if (num2)
				{
					return MoveInput.Super;
				}
			}
			goto IL_00b2;
			IL_00b2:
			if (flag3)
			{
				return MoveInput.Ninguno;
			}
			float num3 = (hit ? 1f : 0.65f);
			if (flag)
			{
				if (difficulty == AIDifficulty.Dificil)
				{
					if (num < 0.48f)
					{
						return MoveInput.Ligero;
					}
					if (flag4 && num < 0.48f + 0.44f * num3)
					{
						return MoveInput.Pesado;
					}
					return MoveInput.Ninguno;
				}
				if (num < chainL2 * num3)
				{
					return MoveInput.Ligero;
				}
				if (flag4 && R() < linkHeavy * num3)
				{
					return MoveInput.Pesado;
				}
				return MoveInput.Ninguno;
			}
			if ((flag2 & flag4) && num < linkHeavy * num3)
			{
				return MoveInput.Pesado;
			}
			return MoveInput.Ninguno;
		}

		private void WhileDodging(Fighter self, Fighter opp, float dist, ref FighterCommand cmd)
		{
			MoveData move = self.Move;
			if (move == null || counterDoneSerial == self.MoveSerial || self.StateTime < move.ActiveEnd - 0.15f)
			{
				return;
			}
			if (self.CounterWindow || (dodgedSerial == opp.MoveSerial && opp.IsAttacking && opp.MoveOutcome == HitOutcome.Fallo))
			{
				if (counterRoll)
				{
					MoveData moveData = BestCounter(self, opp, dist);
					if (moveData != null)
					{
						Press(ref cmd, moveData.entrada, moveData.IsSuper ? Kind.Super : Kind.Contra);
						counterDoneSerial = self.MoveSerial;
						afterDodge = MoveInput.Ninguno;
					}
				}
			}
			else if (afterDodge != MoveInput.Ninguno)
			{
				MoveData moveData2 = self.data.MoveFor(afterDodge);
				if (moveData2 != null && !moveData2.IsDodge && dist <= Reach(moveData2, opp) + 0.15f && self.Energy >= moveData2.costeEnergia)
				{
					Press(ref cmd, afterDodge, Kind.Normal);
					counterDoneSerial = self.MoveSerial;
				}
				afterDodge = MoveInput.Ninguno;
			}
		}

		private bool CounterChance(Fighter self, Fighter opp, float dist, ref FighterCommand cmd)
		{
			if (!self.CounterWindow || counterWindowSerial == ownSerial)
			{
				return false;
			}
			counterWindowSerial = ownSerial;
			if (counterDoneSerial == ownSerial || !counterRoll)
			{
				return false;
			}
			MoveData moveData = BestCounter(self, opp, dist);
			if (moveData != null)
			{
				Press(ref cmd, moveData.entrada, moveData.IsSuper ? Kind.Super : Kind.Contra);
				counterDoneSerial = ownSerial;
				return true;
			}
			if (self.data.ligero != null)
			{
				SetPlan(self.data.ligero, Kind.Contra, 0.55f, 0.06f, 0f);
				planForced = true;
			}
			return false;
		}

		private MoveData BestCounter(Fighter self, Fighter opp, float dist)
		{
			float b = ((opp.IsAttacking && opp.Move != null) ? (opp.Move.Total + opp.ExtraRecovery - opp.StateTime) : 0.25f);
			return BestPunish(self, opp, dist, Mathf.Max(0.2f, b), allowSuper: true);
		}

		private bool React(Fighter self, Fighter opp, in Seen seen, float dist, ref FighterCommand cmd)
		{
			bool flag = false;
			MoveData move;
			int num;
			float num2;
			if (memory >= 2 && opp.IsAttacking && opp.InStartup && opp.MoveSerial != reactedSerial && opp.StateTime >= 0.03f && IsHabit(opp.Move, 3))
			{
				move = opp.Move;
				num = opp.MoveSerial;
				num2 = opp.StateTime;
				flag = true;
			}
			else
			{
				if (!seen.valid || !seen.attacking || !seen.startup || !(seen.move != null) || seen.serial == reactedSerial)
				{
					return false;
				}
				move = seen.move;
				num = seen.serial;
				num2 = seen.stateTime + (clock - seen.time);
			}
			reactedSerial = num;
			if (!opp.IsAttacking || opp.MoveSerial != num || move == null)
			{
				return false;
			}
			if (num2 >= move.ActiveEnd)
			{
				return false;
			}
			float num3 = move.AlcanceContra(self.data) + Mathf.Max(0f, move.avance) + 0.3f;
			if (dist > num3)
			{
				return false;
			}
			bool flag2 = move.pesado || move.IsSuper || move.anticipacion >= 0.28f;
			float untilActive = move.anticipacion - num2;
			float num4 = (flag2 ? dodgeChance : 0f);
			float num5 = blockChance + (flag2 ? 0.1f : 0f);
			if (flag)
			{
				num4 = (flag2 ? 0.85f : 0f);
				num5 = 0.97f;
				readSerial = num;
			}
			else if (memory == 1 && IsHabit(move, 4))
			{
				num5 += 0.15f;
				if (flag2)
				{
					num4 += 0.15f;
				}
			}
			if (flag2 && self.Energy < move.desgasteGuardia + 4f)
			{
				num4 = Mathf.Max(num4, 0.5f);
			}
			bool flag3 = dodgeCooldown <= 0f && self.Energy >= self.data.costeEsquiva + 1f;
			if (flag3 && R() < num4)
			{
				ScheduleDodge(self, untilActive);
				dodgedSerial = num;
				counterRoll = flag || R() < punishChance;
				if (pending && clock >= pendingAt)
				{
					RunPending(self, opp, ref cmd);
				}
				else
				{
					cmd.block = true;
				}
				return true;
			}
			if (R() < num5)
			{
				blockSerial = num;
				blockHold = Mathf.Max(0.18f, move.ActiveEnd - num2 + 0.08f);
				cmd.block = true;
				return true;
			}
			if (((flag2 && persona == Persona.Vertice) & flag3) && CanBackHop(self) && R() < backstepChance)
			{
				cmd.esquiva = true;
				cmd.move = -self.ToOpponent;
				dodgedSerial = num;
				counterRoll = R() < punishChance;
				dodgeCooldown = 0.6f;
				return true;
			}
			return false;
		}

		private void ScheduleDodge(Fighter self, float untilActive)
		{
			MoveData tecnica = self.data.tecnica;
			bool flag = tecnica != null && tecnica.IsDodge && self.Energy >= tecnica.costeEnergia + 2f;
			pending = true;
			pendingDodge = true;
			pendingTecnica = flag && R() < 0.5f;
			pendingAt = clock + Mathf.Max(0f, untilActive - 0.17f);
			pendingDir = DodgeSide(self);
			pendingInput = MoveInput.Ninguno;
			pendingKind = Kind.Normal;
		}

		private void RunPending(Fighter self, Fighter opp, ref FighterCommand cmd)
		{
			if (pendingDodge)
			{
				if (!opp.IsAttacking || opp.MoveSerial != dodgedSerial)
				{
					pending = false;
					return;
				}
				if (clock < pendingAt)
				{
					cmd.block = true;
					return;
				}
				pending = false;
				if (pendingTecnica && self.data.tecnica != null && self.Energy >= self.data.tecnica.costeEnergia)
				{
					cmd.tecnica = true;
				}
				else
				{
					if (!(self.Energy >= self.data.costeEsquiva))
					{
						cmd.block = true;
						return;
					}
					cmd.esquiva = true;
				}
				cmd.move = pendingDir;
				dodgeCooldown = 0.6f;
			}
			else if (!(clock < pendingAt))
			{
				pending = false;
				MoveData m = self.data.MoveFor(pendingInput);
				if (CanAfford(self, m))
				{
					Press(ref cmd, pendingInput, pendingKind);
				}
			}
		}

		private void SetPending(MoveInput input, float delay, Kind kind)
		{
			pending = true;
			pendingDodge = false;
			pendingInput = input;
			pendingKind = kind;
			pendingAt = clock + delay;
		}

		private Vector3 DodgeSide(Fighter self)
		{
			Vector3 toOpponent = self.ToOpponent;
			Vector3 vector = Vector3.Cross(Vector3.up, toOpponent);
			float radioCuerpo = self.data.radioCuerpo;
			float num = self.Arena.FreeDistance(self.Position, vector, radioCuerpo);
			float num2 = self.Arena.FreeDistance(self.Position, -vector, radioCuerpo);
			if (!((Mathf.Abs(num - num2) > 0.6f) ? (num > num2) : (R() < 0.5f)))
			{
				return -vector;
			}
			return vector;
		}

		private bool HoldBlock(Fighter opp, float dt, ref FighterCommand cmd)
		{
			if (blockHold <= 0f)
			{
				return false;
			}
			if (blockSerial != int.MinValue && opp.IsAttacking && opp.MoveSerial == blockSerial && opp.Move != null && opp.StateTime < opp.Move.ActiveEnd + 0.05f)
			{
				blockHold = Mathf.Max(blockHold, 2f * dt);
			}
			cmd.block = true;
			return true;
		}

		private bool DefendCounterWindow(Fighter opp, ref FighterCommand cmd)
		{
			if (difficulty == AIDifficulty.Facil || !opp.CounterWindow || oppCounterSerial == ownSerial)
			{
				return false;
			}
			oppCounterSerial = ownSerial;
			if (R() >= blockChance)
			{
				return false;
			}
			blockHold = 0.3f;
			blockSerial = int.MinValue;
			cmd.block = true;
			return true;
		}

		private bool Punish(Fighter self, Fighter opp, in Seen seen, float dist, ref FighterCommand cmd)
		{
			int num;
			float num2;
			if (readSerial == opp.MoveSerial && opp.IsAttacking && opp.Move != null)
			{
				if (opp.StateTime < opp.Move.ActiveEnd || opp.MoveOutcome == HitOutcome.Impacto || opp.MoveSerial == punishedSerial)
				{
					return false;
				}
				num = opp.MoveSerial;
				num2 = 1f;
			}
			else
			{
				if (!seen.valid || !seen.attacking || !seen.recovery || seen.move == null || seen.serial == punishedSerial)
				{
					return false;
				}
				MoveData move = seen.move;
				if (seen.outcome != HitOutcome.Fallo && seen.outcome != HitOutcome.Bloqueo && !move.pesado && !move.IsSuper && !(move.recuperacion >= 0.34f))
				{
					return false;
				}
				num = seen.serial;
				num2 = punishChance * ((seen.outcome == HitOutcome.Bloqueo) ? 0.85f : 1f);
			}
			punishedSerial = num;
			if (!opp.IsAttacking || opp.MoveSerial != num || opp.Move == null)
			{
				return false;
			}
			float num3 = opp.Move.Total + opp.ExtraRecovery - opp.StateTime;
			if (num3 < 0.1f || R() >= num2)
			{
				return false;
			}
			MoveData moveData = BestPunish(self, opp, dist, num3, allowSuper: true);
			if (moveData != null)
			{
				Press(ref cmd, moveData.entrada, moveData.IsSuper ? Kind.Super : Kind.Castigo);
				return true;
			}
			if (num3 > 0.4f && self.data.ligero != null)
			{
				MoveData m = ((num3 > 0.7f && self.data.pesado != null && difficulty != AIDifficulty.Facil) ? self.data.pesado : self.data.ligero);
				SetPlan(m, Kind.Castigo, num3 - 0.1f, 0.05f, 0f);
				planForced = true;
			}
			return false;
		}

		private MoveData BestPunish(Fighter self, Fighter opp, float dist, float remaining, bool allowSuper)
		{
			RobotData data = self.data;
			MoveData best = null;
			float bestScore = -1f;
			if (allowSuper && superUse > 0f && self.SuperReady && clock - lastSuperClock > superCooldown && R() < superUse)
			{
				Consider(self, opp, data.MoveFor(MoveInput.Super), dist, remaining, ref best, ref bestScore);
			}
			Consider(self, opp, data.pesado, dist, remaining, ref best, ref bestScore);
			Consider(self, opp, data.patada, dist, remaining, ref best, ref bestScore);
			Consider(self, opp, data.ligero, dist, remaining, ref best, ref bestScore);
			Consider(self, opp, AttackTecnica(data), dist, remaining, ref best, ref bestScore);
			if (difficulty == AIDifficulty.Facil && best != null && !best.IsSuper && (object)best != data.ligero && R() < 0.6f)
			{
				MoveData best2 = null;
				float bestScore2 = -1f;
				Consider(self, opp, data.ligero, dist, remaining, ref best2, ref bestScore2);
				if (best2 != null)
				{
					best = best2;
				}
			}
			return best;
		}

		private void Consider(Fighter self, Fighter opp, MoveData m, float dist, float remaining, ref MoveData best, ref float bestScore)
		{
			if (!(m == null) && !m.IsDodge && CanAfford(self, m) && !(dist > Reach(m, opp) - 0.03f) && !(m.anticipacion + 0.02f > remaining))
			{
				float num = (m.IsSuper ? 100f : ((float)m.danio));
				if (num > bestScore)
				{
					bestScore = num;
					best = m;
				}
			}
		}

		private bool Oki(Fighter self, Fighter opp, float dist, Vector3 to, ref FighterCommand cmd)
		{
			if (!opp.IsDown || opp.IsKO)
			{
				oppWasDown = false;
				return false;
			}
			if (!oppWasDown)
			{
				oppWasDown = true;
				okiDone = false;
				okiMove = ChooseOkiMove(self);
			}
			ClearPlan();
			float num = ((opp.State == FighterState.Derribo) ? (1.05f - opp.StateTime + 0.75f) : ((opp.State == FighterState.Levantada) ? (0.75f - opp.StateTime) : 0f));
			if (okiMove != null && !okiDone)
			{
				float num2 = Mathf.Max(Reach(okiMove, opp) - 0.12f, MinGap(self, opp) + 0.05f);
				if (dist > num2 + 0.05f)
				{
					Approach(self, opp, dist, to, num2, deadBand: false, ref cmd);
				}
				else if (num <= okiMove.anticipacion + 0.01f)
				{
					if (CanAfford(self, okiMove))
					{
						Press(ref cmd, okiMove.entrada, okiMove.IsSuper ? Kind.Super : Kind.Normal);
					}
					okiDone = true;
				}
				return true;
			}
			HoldAt(self, dist, to, Reach(self.data.ligero, opp) + 0.35f, ref cmd);
			return true;
		}

		private MoveData ChooseOkiMove(Fighter self)
		{
			RobotData data = self.data;
			if (superUse > 0f && self.SuperReady && clock - lastSuperClock > superCooldown && R() < superUse * ((difficulty == AIDifficulty.Facil) ? 1f : 0.5f))
			{
				return data.MoveFor(MoveInput.Super);
			}
			if (difficulty == AIDifficulty.Facil)
			{
				return null;
			}
			float num = R();
			if (num < 0.45f)
			{
				return data.ligero;
			}
			if (num < 0.75f)
			{
				return data.pesado;
			}
			return null;
		}

		private void ForceEngage(Fighter self, Fighter opp, float dist)
		{
			nextAttackAllowed = Mathf.Min(nextAttackAllowed, clock);
			if (intent != Intent.Acercarse)
			{
				intent = Intent.Acercarse;
				intentTimer = 0f;
			}
			if (!(planMove != null) || (!planForced && planKind != Kind.Super))
			{
				RobotData data = self.data;
				MoveData moveData = AttackTecnica(data);
				MoveData moveData2 = data.ligero;
				float num = R();
				if (persona == Persona.Remache && moveData != null && pistonUses < 2 && self.Energy >= moveData.costeEnergia + 5f && dist > Reach(data.pesado, opp) + 0.3f && dist <= Reach(moveData, opp) - 0.05f && num < 0.35f)
				{
					moveData2 = moveData;
				}
				else if (data.patada != null && dist <= Reach(data.patada, opp) && num < 0.3f)
				{
					moveData2 = data.patada;
				}
				else if (difficulty != AIDifficulty.Facil && data.pesado != null && num > 0.8f)
				{
					moveData2 = data.pesado;
				}
				if (!(moveData2 == null))
				{
					SetPlan(moveData2, Kind.Normal, 2f, Range(0.06f, 0.14f), moveData2.pesado ? telegraph : 0f);
					planForced = true;
				}
			}
		}

		private bool Opening(Fighter self, Fighter opp, in Seen seen, float dist, Vector3 to, ref FighterCommand cmd)
		{
			if (openingTimer > 0f)
			{
				return false;
			}
			if (opp.IsDown || (seen.valid && seen.attacking))
			{
				return false;
			}
			RobotData data = self.data;
			if (openingMove == null)
			{
				MoveData moveData = AttackTecnica(data);
				openingMove = ((persona == Persona.Remache && moveData != null && pistonUses < 1 && self.Energy >= moveData.costeEnergia + 5f && R() < 0.5f) ? moveData : data.pesado);
				if (openingMove == null)
				{
					openingTimer = NextOpening();
					return false;
				}
				openingSetupUntil = clock + 1.2f;
			}
			float num = Reach(openingMove, opp);
			float num2 = num + 0.15f;
			float num3 = num + 0.6f;
			if (dist >= num2 && dist <= num3 && CanAfford(self, openingMove))
			{
				if (telegraph > 0f && openingMove.pesado)
				{
					SetPending(openingMove.entrada, telegraph, Kind.Abertura);
				}
				else
				{
					Press(ref cmd, openingMove.entrada, Kind.Abertura);
				}
				if ((object)openingMove == AttackTecnica(data))
				{
					pistonUses++;
				}
				openingMove = null;
				openingTimer = NextOpening();
				openingSetupUntil = -1f;
				return true;
			}
			if (clock > openingSetupUntil)
			{
				openingMove = null;
				openingTimer = 1.5f;
				openingSetupUntil = -1f;
				return false;
			}
			HoldAt(self, dist, to, (num2 + num3) * 0.5f, ref cmd);
			return true;
		}

		private bool RunPlan(Fighter self, Fighter opp, float dist, Vector3 to, ref FighterCommand cmd)
		{
			if (planMove == null)
			{
				return false;
			}
			if (clock > planDeadline || !CanAfford(self, planMove))
			{
				ClearPlan();
				return false;
			}
			float num = Mathf.Max(Reach(planMove, opp) - planMargin, MinGap(self, opp) + 0.03f);
			if (dist <= num)
			{
				bool flag = planForced || planKind == Kind.Castigo || planKind == Kind.Contra;
				if (clock < nextAttackAllowed && !flag)
				{
					return true;
				}
				if (planTelegraph > 0f)
				{
					SetPending(planMove.entrada, planTelegraph, planKind);
				}
				else
				{
					Press(ref cmd, planMove.entrada, planKind);
				}
				if (persona == Persona.Remache && (object)planMove == AttackTecnica(self.data))
				{
					pistonUses++;
				}
				ClearPlan();
				return true;
			}
			Approach(self, opp, dist, to, num - 0.03f, deadBand: false, ref cmd);
			return true;
		}

		private void SetPlan(MoveData m, Kind kind, float duration, float margin, float tele)
		{
			if (!(m == null))
			{
				planMove = m;
				planKind = kind;
				planDeadline = clock + duration;
				planMargin = margin;
				planTelegraph = tele;
				planForced = false;
				approaching = false;
			}
		}

		private void SetPlanJudged(MoveData m, float duration)
		{
			if (!(m == null))
			{
				float margin = ((R() < misjudgeChance) ? (0f - Range(0.15f, 0.4f)) : Range(0.06f, 0.16f));
				SetPlan(m, Kind.Normal, duration, margin, m.pesado ? telegraph : 0f);
			}
		}

		private void ClearPlan()
		{
			planMove = null;
			planForced = false;
			planTelegraph = 0f;
		}

		private void Decide(Fighter self, Fighter opp, in Seen seen, float dist, ref FighterCommand cmd)
		{
			if (TryStoredSuper(self, in seen))
			{
				return;
			}
			if (difficulty == AIDifficulty.Facil)
			{
				DecideFacil(self);
			}
			else if (!PreBlockHabit(self, opp, in seen, dist, ref cmd))
			{
				if (persona == Persona.Remache)
				{
					DecideRemache(self, opp, dist, ref cmd);
				}
				else
				{
					DecideVertice(self, opp, dist, ref cmd);
				}
			}
		}

		private static bool CanBackHop(Fighter self)
		{
			return self.Arena.FreeDistance(self.Position, -self.ToOpponent, self.data.radioCuerpo) > 0.3f;
		}

		private bool TryStoredSuper(Fighter self, in Seen seen)
		{
			if (!self.SuperReady)
			{
				superReadySince = -1f;
				return false;
			}
			if (superReadySince < 0f || superReadySince > clock)
			{
				superReadySince = clock;
			}
			bool flag = difficulty == AIDifficulty.Facil;
			if (!flag && (difficulty != AIDifficulty.Normal || persona != Persona.Vertice))
			{
				return false;
			}
			MoveData moveData = self.data.MoveFor(MoveInput.Super);
			if (moveData == null || superUse <= 0f || clock - superReadySince < 8f || clock - lastSuperClock <= superCooldown)
			{
				return false;
			}
			if (!seen.valid || seen.attacking || seen.down || R() >= superUse)
			{
				return false;
			}
			SetPlan(moveData, Kind.Super, 2.5f, 0.2f, flag ? 0.45f : 0f);
			return true;
		}

		private void DecideFacil(Fighter self)
		{
			RobotData data = self.data;
			if (retreatTimer > 0f)
			{
				intent = Intent.Retirarse;
				intentTimer = retreatTimer;
			}
			else
			{
				float num = R();
				MoveData m = ((num < 0.62f) ? data.ligero : ((num < 0.85f) ? (data.pesado ?? data.ligero) : (data.patada ?? data.ligero)));
				SetPlanJudged(m, 2.4f);
			}
		}

		private bool PreBlockHabit(Fighter self, Fighter opp, in Seen seen, float dist, ref FighterCommand cmd)
		{
			if (memory < 2 || !seen.valid || !seen.neutral)
			{
				return false;
			}
			MoveData moveData = TopHabit(3);
			if (moveData == null || moveData.pesado || moveData.IsSuper)
			{
				return false;
			}
			if (dist > moveData.AlcanceContra(self.data) + 0.3f || R() > 0.45f)
			{
				return false;
			}
			blockHold = Range(0.35f, 0.6f);
			blockSerial = int.MinValue;
			cmd.block = true;
			return true;
		}

		private void DecideRemache(Fighter self, Fighter opp, float dist, ref FighterCommand cmd)
		{
			RobotData data = self.data;
			float num = Reach(data.ligero, opp);
			float num2 = Reach(data.pesado, opp);
			MoveData moveData = AttackTecnica(data);
			float num3 = Reach(moveData, opp);
			float num4 = R();
			if (oppBlockingSince >= 0f && clock - oppBlockingSince > 0.5f && dist <= num2 + 0.3f)
			{
				if (num4 < 0.5f)
				{
					SetPlan(data.pesado, Kind.Normal, 1.2f, 0.1f, 0f);
					return;
				}
				if (difficulty == AIDifficulty.Dificil && TrySideStepAttack(self, ref cmd))
				{
					return;
				}
			}
			MoveData moveData2 = data.MoveFor(MoveInput.Super);
			if (moveData2 != null && superUse > 0f && self.SuperReady && clock - lastSuperClock > superCooldown && dist <= Reach(moveData2, opp) - 0.1f)
			{
				MoveData moveData3 = TopHabit((memory >= 2) ? 3 : 4);
				if (moveData3 != null && !moveData3.pesado && R() < superUse * 0.4f)
				{
					Press(ref cmd, MoveInput.Super, Kind.Super);
					return;
				}
			}
			if (dist <= num + 0.2f)
			{
				if (num4 < 0.42f)
				{
					SetPlanJudged(data.ligero, 1.2f);
				}
				else if (num4 < 0.56f && data.patada != null)
				{
					SetPlanJudged(data.patada, 1.2f);
				}
				else if (num4 < 0.74f)
				{
					SetPlanJudged(data.pesado, 1.2f);
				}
				else if (num4 < 0.86f)
				{
					blockHold = Range(0.28f, 0.42f);
					blockSerial = int.MinValue;
					cmd.block = true;
				}
				else
				{
					intent = Intent.Mantener;
					intentDist = num - 0.1f;
					intentTimer = Range(0.2f, 0.35f);
				}
			}
			else if (moveData != null && pistonUses < 2 && dist > num2 + 0.25f && dist <= num3 - 0.08f && self.Energy >= moveData.costeEnergia + 10f && num4 < 0.14f)
			{
				Press(ref cmd, moveData.entrada, Kind.Normal);
				pistonUses++;
			}
			else
			{
				num4 = R();
				SetPlanJudged((num4 < 0.6f) ? data.ligero : ((num4 < 0.85f) ? (data.pesado ?? data.ligero) : (data.patada ?? data.ligero)), 2.2f);
			}
		}

		private void DecideVertice(Fighter self, Fighter opp, float dist, ref FighterCommand cmd)
		{
			RobotData data = self.data;
			float num = Reach(data.ligero, opp);
			float b = ((opp.data.ligero != null) ? opp.data.ligero.AlcanceContra(self.data) : 1.6f);
			float num2 = Mathf.Max(num, b) + 0.3f;
			if (retreatTimer > 0f)
			{
				intent = Intent.Retirarse;
				intentTimer = retreatTimer;
				return;
			}
			float num3 = R();
			if (oppBlockingSince >= 0f && clock - oppBlockingSince > 0.4f && dist <= num + 0.3f && num3 < 0.5f && TrySideStepAttack(self, ref cmd))
			{
				return;
			}
			if (dist <= num + 0.1f)
			{
				if (num3 < 0.4f)
				{
					SetPlanJudged(data.ligero, 1f);
				}
				else if (num3 < 0.56f && data.patada != null)
				{
					SetPlanJudged(data.patada, 1f);
				}
				else if (num3 < 0.68f)
				{
					SetPlanJudged(data.pesado, 1f);
				}
				else if (num3 < 0.8f && dodgeCooldown <= 0f && self.Energy > data.costeEsquiva + 10f && CanBackHop(self))
				{
					cmd.esquiva = true;
					cmd.move = -self.ToOpponent;
					counterRoll = R() < punishChance;
					dodgeCooldown = 0.6f;
				}
				else if (!(num3 < 0.9f) || !TrySideStepAttack(self, ref cmd))
				{
					intent = Intent.Retirarse;
					intentTimer = Range(0.3f, 0.5f);
				}
			}
			else if (dist <= num2 + 0.5f)
			{
				if (num3 < 0.42f)
				{
					SetPlanJudged(data.ligero, 1.4f);
					return;
				}
				if (num3 < 0.6f && data.patada != null)
				{
					SetPlanJudged(data.patada, 1.4f);
					return;
				}
				intent = Intent.Rodear;
				intentDist = num2;
				intentTimer = Range(0.4f, 0.9f);
				MaybeFlipSide();
			}
			else if (num3 < 0.55f)
			{
				intent = Intent.Rodear;
				intentDist = num2;
				intentTimer = Range(0.4f, 0.8f);
				MaybeFlipSide();
			}
			else
			{
				SetPlanJudged((num3 < 0.85f) ? data.ligero : (data.patada ?? data.ligero), 2f);
			}
		}

		private bool TrySideStepAttack(Fighter self, ref FighterCommand cmd)
		{
			if (dodgeCooldown > 0f)
			{
				return false;
			}
			RobotData data = self.data;
			MoveData tecnica = data.tecnica;
			bool flag = tecnica != null && tecnica.IsDodge && self.Energy >= tecnica.costeEnergia + 5f;
			if (!flag && self.Energy < data.costeEsquiva + 8f)
			{
				return false;
			}
			if (flag && R() < 0.6f)
			{
				cmd.tecnica = true;
			}
			else
			{
				cmd.esquiva = true;
			}
			cmd.move = DodgeSide(self);
			afterDodge = MoveInput.Ligero;
			counterRoll = R() < punishChance;
			dodgeCooldown = 0.6f;
			return true;
		}

		private void MaybeFlipSide()
		{
			if (!(clock < sideFlipAllowed) && !(R() > 0.35f))
			{
				sideSign = -sideSign;
				sideFlipAllowed = clock + Range(1.2f, 2.4f);
			}
		}

		private void Steer(Fighter self, Fighter opp, float dist, Vector3 to, ref FighterCommand cmd)
		{
			if (intent != Intent.Acercarse && intentTimer <= 0f)
			{
				intent = Intent.Acercarse;
			}
			Vector3 side = Vector3.Cross(Vector3.up, to) * sideSign;
			switch (intent)
			{
			case Intent.Esperar:
				cmd.move = Vector3.zero;
				break;
			case Intent.Mantener:
				HoldAt(self, dist, to, intentDist, ref cmd);
				break;
			case Intent.Retirarse:
				Retreat(self, to, side, ref cmd);
				break;
			case Intent.Rodear:
				Circle(self, dist, to, side, intentDist, ref cmd);
				break;
			default:
			{
				float target = Mathf.Max(Reach(self.data.ligero, opp) - 0.1f, MinGap(self, opp) + 0.05f);
				Approach(self, opp, dist, to, target, deadBand: true, ref cmd);
				break;
			}
			}
		}

		private void Approach(Fighter self, Fighter opp, float dist, Vector3 to, float target, bool deadBand, ref FighterCommand cmd)
		{
			float num = ((approaching || !deadBand) ? 0f : 0.12f);
			if (dist <= target + num)
			{
				approaching = false;
				cmd.move = Vector3.zero;
				return;
			}
			approaching = true;
			Vector3 vector = to;
			if (dist > 2.2f)
			{
				if (persona == Persona.Remache)
				{
					ArenaBounds arena = self.Arena;
					Vector3 vector2 = arena.ToLocal(opp.Position);
					float num2 = Mathf.Max(0.1f, arena.mitad.x);
					float num3 = Mathf.Max(0.1f, arena.mitad.y);
					Vector3 vector3 = ((Mathf.Abs(vector2.x) / num2 > Mathf.Abs(vector2.z) / num3) ? (arena.ToWorld(new Vector3(Mathf.Sign(vector2.x), 0f, 0f)) - arena.centro) : (arena.ToWorld(new Vector3(0f, 0f, Mathf.Sign(vector2.z))) - arena.centro));
					vector3.y = 0f;
					Vector3 vector4 = opp.Position - vector3.normalized * 1.2f - self.Position;
					vector4.y = 0f;
					if (vector4.sqrMagnitude > 0.0001f)
					{
						vector = (to * 0.75f + vector4.normalized * 0.25f).normalized;
					}
				}
				else
				{
					Vector3 vector5 = Vector3.Cross(Vector3.up, to) * sideSign;
					vector = (to + vector5 * 0.3f).normalized;
				}
			}
			cmd.move = vector * moveSpeed;
		}

		private void HoldAt(Fighter self, float dist, Vector3 to, float target, ref FighterCommand cmd)
		{
			if (dist < target - 0.22f)
			{
				Vector3 vector = -to;
				if (self.Arena.FreeDistance(self.Position, vector, self.data.radioCuerpo) < 0.35f)
				{
					vector = (Vector3.Cross(Vector3.up, to) * sideSign + ToCenter(self) * 0.6f).normalized;
				}
				cmd.move = vector * 0.7f;
			}
			else if (dist > target + 0.28f)
			{
				cmd.move = to * 0.7f;
			}
			else
			{
				cmd.move = Vector3.zero;
			}
		}

		private void Retreat(Fighter self, Vector3 to, Vector3 side, ref FighterCommand cmd)
		{
			Vector3 vector = -to * 0.85f + side * 0.35f;
			if (self.Arena.FreeDistance(self.Position, -to, self.data.radioCuerpo) < 0.8f)
			{
				vector = side + ToCenter(self) * 0.6f;
			}
			float magnitude = vector.magnitude;
			cmd.move = ((magnitude > 0.001f) ? (vector / magnitude * Mathf.Min(1f, moveSpeed + 0.05f)) : Vector3.zero);
		}

		private void Circle(Fighter self, float dist, Vector3 to, Vector3 side, float target, ref FighterCommand cmd)
		{
			if (clock >= sideFlipAllowed && self.Arena.FreeDistance(self.Position, side, self.data.radioCuerpo) < 0.9f)
			{
				sideSign = -sideSign;
				side = -side;
				sideFlipAllowed = clock + 1f;
			}
			float num = Mathf.Clamp((dist - target) * 1.4f, -0.7f, 0.7f);
			Vector3 vector = side * 0.8f + to * num;
			if (self.NearEdge)
			{
				vector += ToCenter(self) * 0.7f;
			}
			float magnitude = vector.magnitude;
			cmd.move = ((magnitude > 0.001f) ? (vector / magnitude * (0.85f * moveSpeed)) : Vector3.zero);
		}

		private static Vector3 ToCenter(Fighter self)
		{
			Vector3 vector = self.Arena.centro - self.Position;
			vector.y = 0f;
			if (!(vector.sqrMagnitude > 0.0001f))
			{
				return Vector3.zero;
			}
			return vector.normalized;
		}

		private void Press(ref FighterCommand cmd, MoveInput input, Kind kind)
		{
			switch (input)
			{
			default:
				return;
			case MoveInput.Ligero:
				cmd.ligero = true;
				break;
			case MoveInput.Pesado:
				cmd.pesado = true;
				break;
			case MoveInput.Patada:
				cmd.patada = true;
				break;
			case MoveInput.Tecnica:
				cmd.tecnica = true;
				break;
			case MoveInput.Super:
				cmd.super = true;
				break;
			}
			pressedKind = kind;
			pressedClock = clock;
			if (input == MoveInput.Super)
			{
				lastSuperClock = clock;
			}
		}

		private static bool CanAfford(Fighter self, MoveData m)
		{
			if (m == null || m.IsDodge)
			{
				return false;
			}
			if (self.Energy < m.costeEnergia)
			{
				return false;
			}
			if (m.IsSuper)
			{
				return self.SuperReady;
			}
			return true;
		}

		private static MoveData AttackTecnica(RobotData d)
		{
			MoveData tecnica = d.tecnica;
			if (!(tecnica != null) || tecnica.IsDodge || tecnica.IsSuper)
			{
				return null;
			}
			return tecnica;
		}

		private static float Reach(MoveData m, Fighter opp)
		{
			if (!(m != null))
			{
				return 0f;
			}
			return m.AlcanceContra(opp.data);
		}

		private static float MinGap(Fighter self, Fighter opp)
		{
			return Mathf.Max(1f, self.data.radioCuerpo + opp.data.radioCuerpo);
		}
	}
}
