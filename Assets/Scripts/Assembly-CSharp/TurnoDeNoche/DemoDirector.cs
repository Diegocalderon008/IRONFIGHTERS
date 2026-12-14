using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TurnoDeNoche
{
	public sealed class DemoDirector : MonoBehaviour
	{
		private sealed class Src : ICommandSource
		{
			public DemoDirector owner;

			public int slot;

			public void ResetSource()
			{
			}

			public FighterCommand Read(Fighter self, float dt)
			{
				return owner.Command(slot, self, dt);
			}
		}

		public struct Beat
		{
			public float t;

			public string what;
		}

		private enum Fase
		{
			Movimiento = 0,
			Combo = 1,
			Recolocar = 2,
			Bloqueo = 3,
			Esquiva = 4,
			SuperRival = 5,
			SuperJugador = 6,
			Cierre = 7,
			Fin = 8
		}

		private static readonly Fase[] Guion = new Fase[12]
		{
			Fase.Movimiento,
			Fase.Combo,
			Fase.Recolocar,
			Fase.Bloqueo,
			Fase.Recolocar,
			Fase.Esquiva,
			Fase.Recolocar,
			Fase.SuperRival,
			Fase.Recolocar,
			Fase.SuperJugador,
			Fase.Cierre,
			Fase.Fin
		};

		private const float DodgeLead = 0.15f;

		private MatchSetup m;

		private CombatDirector director;

		private Fighter a;

		private Fighter b;

		private bool subscribed;

		private bool started;

		private int index;

		private float phaseT;

		private float t;

		private readonly List<Beat> log = new List<Beat>(96);

		private int stepA;

		private int stepB;

		private float stepTA;

		private float stepTB;

		private int markA;

		private int markB;

		private int dodgedSerial;

		private int triesA;

		private int triesB;

		private bool rePressed;

		private float settle;

		private bool skipHere;

		private bool blockedHere;

		private bool dodgedHere;

		private bool superStartedHere;

		private bool sequenceHere;

		private bool sequenceEndedHere;

		private int comboHits;

		private bool sawCombo;

		private bool sawBlock;

		private bool sawPunish;

		private bool sawDodge;

		private bool sawCounter;

		private bool sawSuperB;

		private bool sawSuperA;

		private bool skipSuperB;

		private bool skipSuperA;

		public float Length = 48f;

		public bool Looping;

		public float T => t;

		public bool Finished
		{
			get
			{
				if (index < Guion.Length - 1)
				{
					return t >= Length;
				}
				return true;
			}
		}

		public IReadOnlyList<Beat> Log => log;

		public bool OrderOk
		{
			get
			{
				if (sawCombo && sawBlock && sawPunish && sawDodge && sawCounter && (sawSuperB || skipSuperB))
				{
					if (!sawSuperA)
					{
						return skipSuperA;
					}
					return true;
				}
				return false;
			}
		}

		private Fase Phase => Guion[Mathf.Clamp(index, 0, Guion.Length - 1)];

		public event Action<string> Event;

		public void Init(MatchSetup setup)
		{
			m = setup;
			director = m.Director;
			a = m.Fighters[0];
			b = m.Fighters[1];
			director.SetSource(0, new Src
			{
				owner = this,
				slot = 0
			});
			director.SetSource(1, new Src
			{
				owner = this,
				slot = 1
			});
			director.HitResolved += OnHit;
			director.Whiffed += OnWhiff;
			director.SuperStarted += OnSuperStarted;
			director.SuperSequenceStarted += OnSequenceStarted;
			director.SuperSequenceEnded += OnSequenceEnded;
			subscribed = true;
			director.InfiniteTime = true;
			index = 0;
			EnterPhase();
		}

		private void OnDestroy()
		{
			if (subscribed)
			{
				subscribed = false;
				if ((object)director != null)
				{
					director.HitResolved -= OnHit;
					director.Whiffed -= OnWhiff;
					director.SuperStarted -= OnSuperStarted;
					director.SuperSequenceStarted -= OnSequenceStarted;
					director.SuperSequenceEnded -= OnSequenceEnded;
				}
			}
		}

		public void Restart()
		{
			if (m == null || director == null)
			{
				return;
			}
			director.AbortSuper();
			director.ResetPositions();
			Fighter[] fighters = m.Fighters;
			foreach (Fighter fighter in fighters)
			{
				if (!(fighter == null))
				{
					fighter.RestoreHealth();
					fighter.SetSuper(0f);
				}
			}
			t = 0f;
			index = 0;
			sawCombo = (sawBlock = (sawPunish = (sawDodge = (sawCounter = (sawSuperB = (sawSuperA = false))))));
			skipSuperB = (skipSuperA = false);
			log.Clear();
			EnterPhase();
		}

		private void Note(string what)
		{
			log.Add(new Beat
			{
				t = t,
				what = what
			});
			Event?.Invoke(what);
		}

		private static string Name(Fighter f)
		{
			if (!(f != null) || !(f.data != null))
			{
				return "?";
			}
			return f.data.nombre;
		}

		private static string SuperName(SuperData sd)
		{
			if (!(sd != null) || string.IsNullOrEmpty(sd.nombre))
			{
				return "súper";
			}
			return sd.nombre;
		}

		private void FixedUpdate()
		{
			if (director == null || a == null || b == null || director.Paused)
			{
				return;
			}
			if (!started)
			{
				if (director.Phase != RoundPhase.Combate)
				{
					return;
				}
				started = true;
			}
			if (!Finished)
			{
				float fixedDeltaTime = Time.fixedDeltaTime;
				t += fixedDeltaTime;
				phaseT += fixedDeltaTime;
				if (director.Phase == RoundPhase.Combate)
				{
					Advance(fixedDeltaTime);
				}
			}
		}

		private void Next()
		{
			index = Mathf.Min(index + 1, Guion.Length - 1);
			EnterPhase();
		}

		private void EnterPhase()
		{
			phaseT = 0f;
			stepA = (stepB = 0);
			stepTA = (stepTB = 0f);
			markA = ((a != null) ? a.MoveSerial : 0);
			markB = ((b != null) ? b.MoveSerial : 0);
			dodgedSerial = -1;
			triesA = (triesB = 0);
			rePressed = false;
			settle = 0f;
			skipHere = false;
			blockedHere = (dodgedHere = false);
			superStartedHere = (sequenceHere = (sequenceEndedHere = false));
			comboHits = 0;
			switch (Phase)
			{
			case Fase.Movimiento:
				Note("GUION · movimiento");
				break;
			case Fase.Combo:
				Note("GUION · combo de " + Name(a));
				break;
			case Fase.Bloqueo:
				Note("GUION · " + Name(a) + " bloquea y castiga");
				break;
			case Fase.Esquiva:
				Note("GUION · " + Name(a) + " esquiva y contraataca");
				break;
			case Fase.SuperRival:
				PrepareSuper(b, a);
				break;
			case Fase.SuperJugador:
				PrepareSuper(a, b);
				break;
			case Fase.Cierre:
				Note("GUION · cierre");
				break;
			case Fase.Fin:
				Note("GUION · fin");
				break;
			case Fase.Recolocar:
				break;
			}
		}

		private void PrepareSuper(Fighter atk, Fighter vic)
		{
			if (atk == null || vic == null || !atk.HasSuper)
			{
				skipHere = true;
				if (atk == b)
				{
					skipSuperB = true;
				}
				else
				{
					skipSuperA = true;
				}
				Note("GUION · súper de " + Name(atk) + ": no disponible");
			}
			else
			{
				Note("GUION · súper de " + Name(atk));
				TopUp(atk, 0.75f);
				TopUp(vic, 0.75f);
				atk.FillSuper();
			}
		}

		private static void TopUp(Fighter f, float frac)
		{
			float num = (float)f.MaxHealth * frac;
			if (f.Health < num)
			{
				f.DebugSetHealth(num);
			}
		}

		private void Advance(float dt)
		{
			stepTA += dt;
			stepTB += dt;
			switch (Phase)
			{
			case Fase.Movimiento:
				if (phaseT >= 4.2f)
				{
					Next();
				}
				break;
			case Fase.Combo:
				if (stepA >= 6 && a.CanAct)
				{
					settle += dt;
					if (settle >= 0.35f)
					{
						Next();
					}
				}
				else if (phaseT >= 4.5f)
				{
					Next();
				}
				break;
			case Fase.Recolocar:
			{
				float distanceToOpponent = a.DistanceToOpponent;
				bool flag = a.CanAct && b.CanAct && distanceToOpponent >= 1.8f && distanceToOpponent <= 3.2f;
				if (((phaseT >= 1.1f) & flag) || phaseT >= 3f)
				{
					Next();
				}
				break;
			}
			case Fase.Bloqueo:
				if (stepA >= 3 && a.CanAct)
				{
					settle += dt;
					if (settle >= 0.4f)
					{
						Next();
					}
				}
				else if (phaseT >= 5f)
				{
					Next();
				}
				break;
			case Fase.Esquiva:
				if (stepA >= 5 && a.CanAct)
				{
					settle += dt;
					if (settle >= 0.4f)
					{
						Next();
					}
				}
				else if (phaseT >= 5.5f)
				{
					Next();
				}
				break;
			case Fase.SuperRival:
				AdvanceSuper(b, a, dt);
				break;
			case Fase.SuperJugador:
				AdvanceSuper(a, b, dt);
				break;
			case Fase.Cierre:
				if (phaseT >= 2.2f)
				{
					Next();
				}
				break;
			}
		}

		private void AdvanceSuper(Fighter atk, Fighter vic, float dt)
		{
			if (skipHere)
			{
				Next();
				return;
			}
			switch (stepA)
			{
			case 1:
				if (superStartedHere || (atk.IsAttacking && atk.Move != null && atk.Move.IsSuper))
				{
					SetStepA(2);
				}
				else if (stepTA > 0.5f)
				{
					RetrySuper(atk, 3);
				}
				break;
			case 2:
				if (sequenceHere || atk.InSuperSequence)
				{
					SetStepA(3);
				}
				else if (atk.CanAct && stepTA > 0.2f)
				{
					RetrySuper(atk, 1);
				}
				break;
			case 3:
				if (sequenceEndedHere || (!director.SuperSequenceActive && !atk.InSuperSequence && !vic.InSuperSequence && stepTA > 0.3f))
				{
					SetStepA(4);
				}
				break;
			case 4:
			case 9:
				if (atk.CanAct && (vic.CanAct || stepA == 9))
				{
					settle += dt;
					if (settle >= 0.5f)
					{
						Next();
						return;
					}
				}
				break;
			}
			if (phaseT >= 11f && (stepA != 3 || phaseT >= 14f))
			{
				Next();
			}
		}

		private void RetrySuper(Fighter atk, int max)
		{
			if (triesA < max)
			{
				triesA++;
				atk.FillSuper();
				superStartedHere = false;
				SetStepA(0);
			}
			else
			{
				SetStepA(9);
			}
		}

		private void SetStepA(int s)
		{
			stepA = s;
			stepTA = 0f;
		}

		private void SetStepB(int s)
		{
			stepB = s;
			stepTB = 0f;
		}

		private FighterCommand Command(int slot, Fighter self, float dt)
		{
			if (a == null || b == null || self == null)
			{
				return default;
			}
			if (Looping && Finished)
			{
				return default;
			}
			if (a.InSuperSequence || b.InSuperSequence || (director != null && director.SuperSequenceActive))
			{
				return default;
			}
			Vector3 vector = Flat(((slot == 0) ? b : a).Position - self.Position);
			Vector3 side = Vector3.Cross(Vector3.up, vector);
			float distanceToOpponent = self.DistanceToOpponent;
			FighterCommand c = default;
			if (slot == 0)
			{
				ReadA(ref c, vector, side, distanceToOpponent);
			}
			else
			{
				ReadB(ref c, vector, distanceToOpponent);
			}
			return c;
		}

		private static Vector3 Flat(Vector3 d)
		{
			d.y = 0f;
			if (!(d.sqrMagnitude > 1E-06f))
			{
				return Vector3.forward;
			}
			return d.normalized;
		}

		private static float Reach(MoveData mv, Fighter target)
		{
			if (!(mv != null) || !(target.data != null))
			{
				return 1.5f;
			}
			return mv.AlcanceContra(target.data);
		}

		private static float MinGap(Fighter x, Fighter y)
		{
			return Mathf.Max(1f, x.data.radioCuerpo + y.data.radioCuerpo);
		}

		private static bool InReach(float dist, float reach, float gap)
		{
			if (!(dist <= reach - 0.04f))
			{
				return dist <= gap + 0.1f;
			}
			return true;
		}

		private static void Press(ref FighterCommand c, MoveData mv)
		{
			switch ((!(mv != null)) ? MoveInput.Ligero : mv.entrada)
			{
			case MoveInput.Tecnica:
				c.tecnica = true;
				break;
			case MoveInput.Pesado:
				c.pesado = true;
				break;
			case MoveInput.Patada:
				c.patada = true;
				break;
			case MoveInput.Super:
				c.super = true;
				break;
			default:
				c.ligero = true;
				break;
			}
		}

		private static Vector3 KeepInside(Fighter f, Vector3 move)
		{
			if (!f.NearEdge)
			{
				return move;
			}
			Vector3 vector = Flat(f.Arena.centro - f.Position);
			return Vector3.ClampMagnitude(move + vector * 0.6f, 1f);
		}

		private static MoveData HeavyFor(Fighter f)
		{
			RobotData data = f.data;
			MoveData tecnica = data.tecnica;
			if (tecnica != null && !tecnica.IsDodge && !tecnica.IsSuper && f.Energy >= tecnica.costeEnergia)
			{
				return tecnica;
			}
			if (!(data.pesado != null))
			{
				return data.ligero;
			}
			return data.pesado;
		}

		private static float SuperDistance(Fighter atk, Fighter vic, float max)
		{
			MoveData mv = atk.data.MoveFor(MoveInput.Super);
			return Mathf.Clamp(min: MinGap(atk, vic) + 0.25f, value: Reach(mv, vic) - 0.35f, max: max);
		}

		private void ReadA(ref FighterCommand c, Vector3 to, Vector3 side, float dist)
		{
			float gap = MinGap(a, b);
			switch (Phase)
			{
			case Fase.Movimiento:
				if (phaseT > 0.6f && phaseT < 1.5f)
				{
					c.move = side * 0.55f;
				}
				else if (phaseT > 2f && phaseT < 2.7f)
				{
					c.move = -side * 0.45f - to * 0.2f;
				}
				else if (phaseT > 3f && phaseT < 3.8f && dist > 2.3f)
				{
					c.move = to * 0.6f;
				}
				c.move = KeepInside(a, c.move);
				break;
			case Fase.Combo:
				ComboA(ref c, to, dist, gap);
				break;
			case Fase.Recolocar:
				if (dist < 2.1f)
				{
					c.move = -to * 0.7f;
				}
				c.move = KeepInside(a, c.move);
				break;
			case Fase.Bloqueo:
				BlockA(ref c, to, dist, gap);
				break;
			case Fase.Esquiva:
				DodgeA(ref c, to, side, dist, gap);
				break;
			case Fase.SuperJugador:
				SuperAttacker(a, b, ref c, to, dist, 2f);
				break;
			case Fase.Cierre:
				if (phaseT > 0.3f && phaseT < 1.2f)
				{
					c.move = side * 0.5f;
				}
				c.move = KeepInside(a, c.move);
				break;
			case Fase.SuperRival:
				break;
			}
		}

		private void ComboA(ref FighterCommand c, Vector3 to, float dist, float gap)
		{
			RobotData data = a.data;
			switch (stepA)
			{
			case 0:
				if (!InReach(dist, Reach(data.ligero, b), gap))
				{
					c.move = to * 0.8f;
				}
				else if (a.CanAct)
				{
					markA = a.MoveSerial;
					c.ligero = true;
					SetStepA(1);
				}
				break;
			case 1:
				if (a.MoveSerial != markA)
				{
					markA = a.MoveSerial;
					SetStepA(2);
				}
				else if (stepTA > 0.35f)
				{
					SetStepA(0);
				}
				break;
			case 2:
				if (a.IsAttacking && a.MoveSerial == markA && a.MoveOutcome == HitOutcome.Impacto)
				{
					c.ligero = true;
					SetStepA(3);
				}
				else if (!a.IsAttacking)
				{
					triesA++;
					SetStepA((triesA >= 3) ? 6 : 0);
				}
				break;
			case 3:
				if (a.MoveSerial != markA)
				{
					markA = a.MoveSerial;
					SetStepA(4);
				}
				else if (a.CanAct)
				{
					c.pesado = true;
					SetStepA(5);
				}
				break;
			case 4:
				if (a.IsAttacking && a.MoveSerial == markA && a.MoveOutcome == HitOutcome.Impacto)
				{
					c.pesado = true;
					SetStepA(5);
				}
				else if (!a.IsAttacking)
				{
					SetStepA(6);
				}
				break;
			case 5:
				if (a.MoveSerial != markA)
				{
					if (a.CanAct)
					{
						SetStepA(6);
					}
				}
				else if (a.CanAct && stepTA > 0.25f)
				{
					if (!rePressed && InReach(dist, Reach(data.pesado, b), gap))
					{
						rePressed = true;
						c.pesado = true;
						stepTA = 0f;
					}
					else
					{
						SetStepA(6);
					}
				}
				break;
			}
		}

		private void BlockA(ref FighterCommand c, Vector3 to, float dist, float gap)
		{
			RobotData data = a.data;
			switch (stepA)
			{
			case 0:
				c.block = true;
				if (blockedHere && !a.IsStunned && (!b.IsAttacking || b.Move == null || b.StateTime >= b.Move.ActiveEnd))
				{
					SetStepA(1);
				}
				break;
			case 1:
			{
				MoveData mv = (InReach(dist, Reach(data.pesado, b), gap) ? data.pesado : data.ligero);
				if (!InReach(dist, Reach(mv, b), gap) && stepTA < 0.8f)
				{
					c.move = to;
				}
				else if (a.CanAct)
				{
					markA = a.MoveSerial;
					Press(ref c, mv);
					SetStepA(2);
				}
				break;
			}
			case 2:
				if (a.MoveSerial != markA)
				{
					if (a.CanAct)
					{
						SetStepA(3);
					}
				}
				else if (stepTA > 0.5f)
				{
					SetStepA(3);
				}
				break;
			}
		}

		private void DodgeA(ref FighterCommand c, Vector3 to, Vector3 side, float dist, float gap)
		{
			RobotData data = a.data;
			switch (stepA)
			{
			case 0:
			{
				MoveData move2 = b.Move;
				if (b.IsAttacking && !(move2 == null) && !move2.IsDodge && b.MoveSerial != dodgedSerial && a.CanAct && !(b.StateTime < Mathf.Max(0.08f, move2.ActiveStart - 0.15f)))
				{
					float num2 = a.Arena.FreeDistance(a.Position, side, data.radioCuerpo);
					float num3 = a.Arena.FreeDistance(a.Position, -side, data.radioCuerpo);
					c.move = ((num2 >= num3) ? side : (-side));
					MoveData tecnica = data.tecnica;
					if (tecnica != null && tecnica.IsDodge && a.Energy >= tecnica.costeEnergia)
					{
						c.tecnica = true;
					}
					else
					{
						c.esquiva = true;
					}
					dodgedSerial = b.MoveSerial;
					SetStepA(1);
				}
				break;
			}
			case 1:
			{
				MoveData move = b.Move;
				bool num = dodgedHere || (b.IsAttacking && move != null && b.StateTime >= move.ActiveEnd && !a.IsStunned);
				bool flag = a.CanAct || (a.IsDodging && a.Move != null && a.StateTime >= Mathf.Max(0.15f, a.Move.ActiveEnd));
				if (num & flag)
				{
					SetStepA(2);
				}
				else if (a.IsStunned || (!b.IsAttacking && a.CanAct && !dodgedHere && stepTA > 0.3f))
				{
					SetStepA(0);
				}
				break;
			}
			case 2:
				if (!InReach(dist, Reach(data.ligero, b), gap) && stepTA < 0.6f)
				{
					c.move = to;
					break;
				}
				markA = a.MoveSerial;
				c.ligero = true;
				SetStepA(3);
				break;
			case 3:
				if (a.MoveSerial == markA)
				{
					if (stepTA > 0.4f)
					{
						SetStepA(5);
					}
				}
				else if (a.IsAttacking && a.MoveOutcome == HitOutcome.Impacto)
				{
					c.ligero = true;
					SetStepA(4);
				}
				else if (!a.IsAttacking && a.CanAct)
				{
					SetStepA(5);
				}
				break;
			case 4:
				if (stepTA > 0.15f && a.CanAct)
				{
					SetStepA(5);
				}
				break;
			}
		}

		private void SuperAttacker(Fighter atk, Fighter vic, ref FighterCommand c, Vector3 to, float dist, float max)
		{
			if (skipHere || stepA != 0)
			{
				return;
			}
			float num = SuperDistance(atk, vic, max);
			if (dist > num + 0.12f)
			{
				c.move = to * 0.85f;
				return;
			}
			if (dist < MinGap(atk, vic) + 0.1f)
			{
				c.move = -to * 0.5f;
			}
			if (atk.CanAct)
			{
				if (!atk.SuperReady)
				{
					atk.FillSuper();
				}
				markA = atk.MoveSerial;
				c.super = true;
				superStartedHere = false;
				SetStepA(1);
			}
		}

		private void ReadB(ref FighterCommand c, Vector3 to, float dist)
		{
			float gap = MinGap(b, a);
			switch (Phase)
			{
			case Fase.Movimiento:
				if (dist > 2.7f)
				{
					c.move = to * 0.85f;
				}
				c.move = KeepInside(b, c.move);
				break;
			case Fase.Recolocar:
				if (dist > 2.8f)
				{
					c.move = to * 0.6f;
				}
				c.move = KeepInside(b, c.move);
				break;
			case Fase.Cierre:
				if (phaseT > 0.6f && dist > 2.5f)
				{
					c.move = to * 0.5f;
				}
				c.move = KeepInside(b, c.move);
				break;
			case Fase.Bloqueo:
				AttackB(ref c, to, dist, gap, heavyForDodge: false);
				break;
			case Fase.Esquiva:
				AttackB(ref c, to, dist, gap, heavyForDodge: true);
				break;
			case Fase.SuperRival:
				SuperAttacker(b, a, ref c, to, dist, 1.9f);
				break;
			case Fase.Combo:
			case Fase.SuperJugador:
				break;
			}
		}

		private void AttackB(ref FighterCommand c, Vector3 to, float dist, float gap, bool heavyForDodge)
		{
			switch (stepB)
			{
			case 0:
				if (!heavyForDodge || a.CanAct)
				{
					MoveData moveData = (heavyForDodge ? HeavyFor(b) : b.data.pesado);
					if (moveData == null)
					{
						SetStepB(3);
					}
					else if (!InReach(dist, Reach(moveData, a), gap))
					{
						c.move = to * 0.85f;
					}
					else if (b.CanAct && !(stepTB < 0.35f))
					{
						markB = b.MoveSerial;
						Press(ref c, moveData);
						SetStepB(1);
					}
				}
				break;
			case 1:
				if (b.MoveSerial != markB)
				{
					markB = b.MoveSerial;
					SetStepB(2);
				}
				else if (stepTB > 0.35f)
				{
					SetStepB(0);
				}
				break;
			case 2:
				if (!b.IsAttacking || b.MoveSerial != markB)
				{
					if (!(heavyForDodge ? dodgedHere : blockedHere) && triesB < 2 && phaseT < 3.8f)
					{
						triesB++;
						SetStepB(0);
					}
					else
					{
						SetStepB(3);
					}
				}
				break;
			}
		}

		private void OnHit(HitEvent e)
		{
			if (e.attacker == null || e.defender == null || e.move == null)
			{
				return;
			}
			if (e.super)
			{
				Note(string.Format("SÚPER · impacto {0}{1} de {2} (daño {3})", e.superIndex + 1, e.superFinisher ? " (remate)" : "", Name(e.attacker), e.damage));
			}
			else if (e.outcome == HitOutcome.Bloqueo)
			{
				Note($"BLOQUEO: {Name(e.defender)} bloquea {e.move.nombre} de {Name(e.attacker)} (daño {e.damage})");
				if (Phase == Fase.Bloqueo && e.defender == a)
				{
					blockedHere = true;
					sawBlock = true;
				}
			}
			else
			{
				if (e.outcome != HitOutcome.Impacto)
				{
					return;
				}
				Note(string.Format("IMPACTO: {0} de {1} en {2} (daño {3}{4})", e.move.nombre, Name(e.attacker), e.part, e.damage, e.dodgeCounter ? ", CONTRA" : (e.counter ? ", contragolpe" : "")));
				if (e.attacker != a)
				{
					return;
				}
				switch (Phase)
				{
				case Fase.Combo:
					if (++comboHits >= 2)
					{
						sawCombo = true;
					}
					break;
				case Fase.Bloqueo:
					if (blockedHere)
					{
						sawPunish = true;
					}
					break;
				case Fase.Esquiva:
					if (dodgedHere || e.dodgeCounter)
					{
						sawCounter = true;
						if (e.dodgeCounter)
						{
							sawDodge = true;
						}
					}
					break;
				case Fase.Recolocar:
					break;
				}
			}
		}

		private void OnWhiff(Fighter f, MoveData mv, WhiffReason reason)
		{
			if (!(f == null) && !(mv == null))
			{
				Note("FALLO: " + mv.nombre + " de " + Name(f) + " (" + ReasonText(reason) + ")");
				if (Phase == Fase.Esquiva && f == b && reason == WhiffReason.Esquivado)
				{
					dodgedHere = true;
					sawDodge = true;
				}
			}
		}

		private static string ReasonText(WhiffReason r)
		{
			return r switch
			{
				WhiffReason.FueraDeAlcance => "fuera de alcance", 
				WhiffReason.Esquivado => "esquivado", 
				WhiffReason.Interrumpido => "interrumpido", 
				_ => "sin contacto", 
			};
		}

		private bool IsSuperPhaseOf(Fighter f)
		{
			if (Phase != Fase.SuperRival || !(f == b))
			{
				if (Phase == Fase.SuperJugador)
				{
					return f == a;
				}
				return false;
			}
			return true;
		}

		private void OnSuperStarted(Fighter f, SuperData sd)
		{
			if (!(f == null))
			{
				Note("SÚPER: " + Name(f) + " lanza " + SuperName(sd));
				if (IsSuperPhaseOf(f))
				{
					superStartedHere = true;
				}
			}
		}

		private void OnSequenceStarted(Fighter atk, Fighter vic, SuperData sd)
		{
			if (!(atk == null))
			{
				Note("SECUENCIA: " + SuperName(sd) + " de " + Name(atk) + " conecta en " + Name(vic));
				if (atk == b)
				{
					sawSuperB = true;
				}
				else if (atk == a)
				{
					sawSuperA = true;
				}
				if (IsSuperPhaseOf(atk))
				{
					sequenceHere = true;
				}
			}
		}

		private void OnSequenceEnded(Fighter atk, Fighter vic, SuperData sd, bool ko)
		{
			if (!(atk == null))
			{
				Note("FIN DE SECUENCIA: " + SuperName(sd) + (ko ? " · KO" : ""));
				if (IsSuperPhaseOf(atk))
				{
					sequenceEndedHere = true;
				}
			}
		}

		public string Report()
		{
			StringBuilder stringBuilder = new StringBuilder(2048);
			foreach (Beat item in log)
			{
				stringBuilder.Append(item.t.ToString("00.00")).Append(" s  ").Append(item.what)
					.Append('\n');
			}
			stringBuilder.Append("Movimiento → combo → bloqueo y castigo → esquiva y contra → súper de ").Append(Name(b)).Append(" → súper de ")
				.Append(Name(a))
				.Append(": ")
				.Append(OrderOk ? "SÍ" : "NO")
				.Append('\n');
			Check(stringBuilder, "Combo de " + Name(a) + " (dos impactos o más)", sawCombo);
			Check(stringBuilder, "Bloqueo de " + Name(a), sawBlock);
			Check(stringBuilder, "Castigo tras el bloqueo", sawPunish);
			Check(stringBuilder, "Esquiva (golpe de " + Name(b) + " esquivado)", sawDodge);
			Check(stringBuilder, "Contra tras la esquiva", sawCounter);
			if (skipSuperB)
			{
				stringBuilder.Append("  Súper de ").Append(Name(b)).Append(": no disponible\n");
			}
			else
			{
				Check(stringBuilder, "Súper de " + Name(b) + " (secuencia)", sawSuperB);
			}
			if (skipSuperA)
			{
				stringBuilder.Append("  Súper de ").Append(Name(a)).Append(": no disponible\n");
			}
			else
			{
				Check(stringBuilder, "Súper de " + Name(a) + " (secuencia)", sawSuperA);
			}
			stringBuilder.Append("Duración del guion: ").Append(t.ToString("0.00")).Append(" s\n");
			return stringBuilder.ToString();
		}

		private static void Check(StringBuilder sb, string what, bool ok)
		{
			sb.Append("  ").Append(what).Append(": ")
				.Append(ok ? "SÍ" : "NO")
				.Append('\n');
		}
	}
}
