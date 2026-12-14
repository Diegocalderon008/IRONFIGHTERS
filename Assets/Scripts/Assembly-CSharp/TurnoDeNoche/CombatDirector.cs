using System;
using System.Collections;
using UnityEngine;

namespace TurnoDeNoche
{
	[DefaultExecutionOrder(-50)]
	public sealed class CombatDirector : MonoBehaviour
	{
		private struct CueTrack
		{
			public bool active;

			public SuperData super;

			public Fighter owner;

			public int serial;

			public float prev;

			public float time;

			public SuperCue[] sounds;
		}

		[Header("Reglas")]
		public float segundosRonda = 60f;

		[Range(1f, 3f)]
		public int rondasParaGanar = 2;

		public float duracionPreparados = 1.6f;

		public float duracionFinRonda = 2.6f;

		[Header("Pausa de impacto (ticks a 60 Hz)")]
		public int pausaLigero = 3;

		public int pausaPesado = 6;

		[Tooltip("Bloqueo de un golpe ligero; el de un pesado suma 1 tick.")]
		public int pausaBloqueo = 2;

		public int pausaKO = 10;

		[Header("Cuerpos")]
		[Tooltip("Distancia mínima entre las raíces de los dos robots (m).")]
		public float distanciaMinima = 1f;

		private readonly Vector3[] spawns = new Vector3[2];

		private readonly float[] spawnYaw = new float[2];

		private bool introSkipped;

		private readonly FighterStats[] matchStats = new FighterStats[2];

		private readonly int[] appliedSerial = new int[2] { -2147483648, -2147483648 };

		private readonly Fighter[] bound = new Fighter[2];

		private Coroutine victoryRoutine;

		private bool superTieToP1 = true;

		private const float MargenPistaSuper = 0.55f;

		private const float AsientoSecuencia = 0.02f;

		private const float VidaCuesFallo = 3f;

		private float superTimePrev;

		private float superYaw;

		private int superHold;

		private MoveData superMove;

		private readonly CueTrack[] startupCues = new CueTrack[2];

		private readonly CueTrack[] falloCues = new CueTrack[2];

		public static CombatDirector Instance { get; private set; }

		public Fighter[] Fighters { get; } = new Fighter[2];

		public ICommandSource[] Sources { get; } = new ICommandSource[2];

		public MatchMode Mode { get; private set; }

		public RoundPhase Phase { get; private set; }

		public float PhaseTime { get; private set; }

		public float Clock { get; private set; }

		public int Round { get; private set; }

		public int[] Wins { get; } = new int[2];

		public bool Paused { get; private set; }

		public bool InfiniteTime { get; set; }

		public ArenaBounds Bounds { get; private set; }

		public int LastRoundWinner { get; private set; } = -1;

		public RoundEndReason LastRoundReason { get; private set; }

		public MatchResult LastResult { get; private set; }

		public bool AutoAdvance { get; set; } = true;

		public bool SuperSequenceActive { get; private set; }

		public float SuperTime { get; private set; }

		public float SuperRenderTime
		{
			get
			{
				if (!SuperSequenceActive || Paused || Time.timeScale <= 0f || Time.fixedDeltaTime <= 0f)
				{
					return SuperTime;
				}
				float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
				return Mathf.Lerp(superTimePrev, SuperTime, t);
			}
		}

		public SuperData ActiveSuper { get; private set; }

		public Fighter SuperAttacker { get; private set; }

		public Fighter SuperVictim { get; private set; }

		public Vector3 SuperAnchorPos { get; private set; }

		public Quaternion SuperAnchorRot { get; private set; } = Quaternion.identity;

		public event Action<HitEvent> HitResolved;

		public event Action<Fighter, MoveData, WhiffReason> Whiffed;

		public event Action<Fighter, MoveData> MoveStarted;

		public event Action<Fighter, MoveData> MoveActive;

		public event Action<RoundPhase> PhaseChanged;

		public event Action<int, RoundEndReason> RoundEnded;

		public event Action<MatchResult> MatchEnded;

		public event Action<Fighter, bool, float, Vector3> Footstep;

		public event Action<HitEvent> HitstopStarted;

		public event Action<Fighter, SuperData> SuperStarted;

		public event Action<Fighter, Fighter, SuperData> SuperSequenceStarted;

		public event Action<Fighter, Fighter, SuperData, bool> SuperSequenceEnded;

		public event Action<SuperCueEvent> SuperCue;

		private void Awake()
		{
			Instance = this;
			Time.fixedDeltaTime = 1f / 60f;
		}

		private void OnDestroy()
		{
			AbortSuper(notify: false, restore: false);
			Unbind();
			if (Instance == this)
			{
				Instance = null;
			}
			Time.timeScale = 1f;
		}

		public void Configure(Fighter a, Fighter b, ArenaBounds bounds, Vector3 spawnA, Vector3 spawnB, MatchMode mode)
		{
			AbortSuper();
			Unbind();
			Fighters[0] = a;
			Fighters[1] = b;
			a.Opponent = b;
			b.Opponent = a;
			a.Arena = bounds;
			b.Arena = bounds;
			Bounds = bounds;
			spawns[0] = spawnA;
			spawns[1] = spawnB;
			Vector3 vector = spawnB - spawnA;
			spawnYaw[0] = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
			spawnYaw[1] = spawnYaw[0] + 180f;
			Mode = mode;
			InfiniteTime = mode == MatchMode.Entrenamiento;
			appliedSerial[0] = (appliedSerial[1] = int.MinValue);
			Bind();
		}

		private void Bind()
		{
			for (int i = 0; i < 2; i++)
			{
				Fighter fighter = Fighters[i];
				if ((object)fighter != null)
				{
					fighter.MoveStarted += OnMoveStarted;
					fighter.MoveActive += OnMoveActive;
					fighter.MoveWhiffed += OnMoveWhiffed;
					fighter.Footstep += OnFootstep;
					bound[i] = fighter;
				}
			}
		}

		private void Unbind()
		{
			for (int i = 0; i < 2; i++)
			{
				Fighter fighter = bound[i];
				if ((object)fighter != null)
				{
					fighter.MoveStarted -= OnMoveStarted;
					fighter.MoveActive -= OnMoveActive;
					fighter.MoveWhiffed -= OnMoveWhiffed;
					fighter.Footstep -= OnFootstep;
					bound[i] = null;
				}
			}
		}

		private void OnMoveStarted(Fighter f, MoveData m)
		{
			MoveStarted?.Invoke(f, m);
			if (m != null && m.IsSuper)
			{
				OnSuperMoveStarted(f, m);
			}
		}

		private void OnMoveActive(Fighter f, MoveData m)
		{
			MoveActive?.Invoke(f, m);
		}

		private void OnMoveWhiffed(Fighter f, MoveData m, WhiffReason r)
		{
			int num = ((f != null) ? f.Slot : (-1));
			if (num >= 0 && num < 2)
			{
				matchStats[num].whiffs++;
			}
			if (r == WhiffReason.Esquivado && !SuperSequenceActive && f != null && f.Opponent != null && f.Opponent.data != null)
			{
				f.Opponent.AddSuper(f.Opponent.data.superPorEsquiva);
			}
			if (m != null && m.IsSuper)
			{
				StartFalloCues(f, m);
			}
			Whiffed?.Invoke(f, m, r);
		}

		private void OnFootstep(Fighter f, bool left, float intensity, Vector3 pos)
		{
			Footstep?.Invoke(f, left, intensity, pos);
		}

		public void SetSource(int slot, ICommandSource source)
		{
			Sources[slot] = source;
			source?.ResetSource();
		}

		public void StartMatch(bool withIntro)
		{
			AbortSuper();
			Wins[0] = (Wins[1] = 0);
			Round = 0;
			matchStats[0] = (matchStats[1] = default);
			if (Paused)
			{
				SetPaused(paused: false);
			}
			Time.timeScale = 1f;
			Paused = false;
			for (int i = 0; i < 2; i++)
			{
				Fighter fighter = Fighters[i];
				if (!(fighter == null))
				{
					if (Mode == MatchMode.Entrenamiento && i == 0)
					{
						fighter.FillSuper();
					}
					else
					{
						fighter.SetSuper(0f);
					}
				}
			}
			StartRound(withIntro);
		}

		private void StartRound(bool withIntro)
		{
			AbortSuper();
			StopVictory();
			Round++;
			Clock = segundosRonda;
			for (int i = 0; i < 2; i++)
			{
				Fighters[i].ResetFighter(spawns[i], spawnYaw[i]);
				Sources[i]?.ResetSource();
			}
			introSkipped = false;
			if (Mode == MatchMode.Entrenamiento)
			{
				EnterCombat();
			}
			else if (withIntro)
			{
				SetPhase(RoundPhase.Intro);
				Fighter[] fighters = Fighters;
				for (int j = 0; j < fighters.Length; j++)
				{
					fighters[j].SetIntro();
				}
			}
			else
			{
				SetPhase(RoundPhase.Preparados);
			}
		}

		private void EnterCombat()
		{
			for (int i = 0; i < 2; i++)
			{
				Sources[i]?.ResetSource();
			}
			for (int j = 0; j < 2; j++)
			{
				Fighter fighter = Fighters[j];
				if (!(fighter == null))
				{
					fighter.ClearBuffer();
					fighter.Activate();
				}
			}
			SetPhase(RoundPhase.Combate);
		}

		public void SkipIntro()
		{
			if (Phase == RoundPhase.Intro)
			{
				introSkipped = true;
				SetPhase(RoundPhase.Preparados);
				Fighter[] fighters = Fighters;
				for (int i = 0; i < fighters.Length; i++)
				{
					fighters[i].SetWaiting();
				}
			}
		}

		public void ResetPositions()
		{
			AbortSuper();
			for (int i = 0; i < 2; i++)
			{
				Fighters[i].ResetFighter(spawns[i], spawnYaw[i]);
				Fighters[i].Activate();
				Sources[i]?.ResetSource();
			}
		}

		public void Rematch()
		{
			StartMatch(withIntro: false);
		}

		public void SetPaused(bool paused)
		{
			Paused = paused;
			Time.timeScale = (paused ? 0f : 1f);
			AudioListener.pause = paused;
			Fighter[] fighters = Fighters;
			for (int i = 0; i < fighters.Length; i++)
			{
				fighters[i]?.ClearBuffer();
			}
		}

		private void SetPhase(RoundPhase p)
		{
			Phase = p;
			PhaseTime = 0f;
			PhaseChanged?.Invoke(p);
		}

		private void FixedUpdate()
		{
			if (!Paused && !(Fighters[0] == null) && !(Fighters[1] == null))
			{
				Tick(Time.fixedDeltaTime);
			}
		}

		public void Tick(float dt)
		{
			PhaseTime += dt;
			if (SuperSequenceActive)
			{
				SuperTick(dt);
				return;
			}
			switch (Phase)
			{
			case RoundPhase.Intro:
				SimulateIdle(dt);
				if (PhaseTime >= 4.2f)
				{
					SkipIntro();
				}
				break;
			case RoundPhase.Preparados:
				SimulateIdle(dt);
				if (PhaseTime >= duracionPreparados)
				{
					EnterCombat();
				}
				break;
			case RoundPhase.Combate:
				SimulateFight(dt);
				if (Phase == RoundPhase.Combate && !SuperSequenceActive && !InfiniteTime && !Fighters[0].Frozen)
				{
					Clock = Mathf.Max(0f, Clock - dt);
					if (Clock <= 0f)
					{
						EndRound(RoundEndReason.Tiempo);
					}
				}
				break;
			case RoundPhase.FinRonda:
				SimulateIdle(dt);
				if (PhaseTime >= duracionFinRonda && AutoAdvance)
				{
					if (Wins[0] >= rondasParaGanar || Wins[1] >= rondasParaGanar || Round >= 5)
					{
						EndMatch();
					}
					else
					{
						StartRound(withIntro: false);
					}
				}
				break;
			case RoundPhase.FinPartida:
				SimulateIdle(dt);
				break;
			}
		}

		private void SimulateIdle(float dt)
		{
			FighterCommand cmd = default;
			Fighters[0].Simulate(in cmd, dt);
			Fighters[1].Simulate(in cmd, dt);
			Separate();
			Fighters[0].Pose(dt);
			Fighters[1].Pose(dt);
		}

		private void SimulateFight(float dt)
		{
			Fighter fighter = Fighters[0];
			Fighter fighter2 = Fighters[1];
			FighterCommand cmd = ((Sources[0] != null) ? Sources[0].Read(fighter, dt) : default(FighterCommand));
			FighterCommand cmd2 = ((Sources[1] != null) ? Sources[1].Read(fighter2, dt) : default(FighterCommand));
			fighter.Simulate(in cmd, dt);
			fighter2.Simulate(in cmd2, dt);
			Separate();
			fighter.Pose(dt);
			fighter2.Pose(dt);
			TickSuperMoveCues(0, dt);
			TickSuperMoveCues(1, dt);
			bool flag = fighter.ProbeContact(fighter2, out var contact);
			bool flag2 = fighter2.ProbeContact(fighter, out var contact2);
			HitEvent e = (flag ? fighter.Resolve(fighter2, in contact) : default(HitEvent));
			HitEvent e2 = (flag2 ? fighter2.Resolve(fighter, in contact2) : default(HitEvent));
			bool flag3 = flag && IsCleanSuper(in e);
			bool flag4 = flag2 && IsCleanSuper(in e2);
			if (flag3 & flag4)
			{
				if (Mathf.Abs(e.contactFrac - e2.contactFrac) > 0.001f)
				{
					flag3 = e.contactFrac < e2.contactFrac;
				}
				else
				{
					flag3 = superTieToP1;
					superTieToP1 = !superTieToP1;
				}
				flag4 = !flag3;
			}
			if (flag3)
			{
				flag2 = false;
			}
			else if (flag4)
			{
				flag = false;
			}
			if (flag)
			{
				Apply(in e);
			}
			if (flag2 && !SuperSequenceActive)
			{
				Apply(in e2);
			}
			fighter.PostTick();
			fighter2.PostTick();
			if (!SuperSequenceActive && Mode != MatchMode.Entrenamiento)
			{
				bool isKO = fighter.IsKO;
				bool isKO2 = fighter2.IsKO;
				if (isKO & isKO2)
				{
					EndRound(RoundEndReason.DobleKO);
				}
				else if (isKO | isKO2)
				{
					EndRound(RoundEndReason.KO);
				}
			}
		}

		private static bool IsCleanSuper(in HitEvent e)
		{
			if (e.outcome == HitOutcome.Impacto && e.move != null && e.move.IsSuper && e.attacker != null && e.attacker.data != null)
			{
				return e.attacker.data.super != null;
			}
			return false;
		}

		private void Apply(in HitEvent e)
		{
			Fighter attacker = e.attacker;
			Fighter defender = e.defender;
			if (attacker == null || defender == null || e.move == null || attacker.InSuperSequence || defender.InSuperSequence)
			{
				return;
			}
			int slot = attacker.Slot;
			if (slot < 0 || slot > 1 || appliedSerial[slot] == attacker.MoveSerial)
			{
				return;
			}
			appliedSerial[slot] = attacker.MoveSerial;
			if (IsCleanSuper(in e) && !SuperSequenceActive)
			{
				attacker.ConfirmContact(in e);
				BeginSuper(attacker, defender, attacker.data.super, in e);
				return;
			}
			attacker.ConfirmContact(in e);
			if (e.outcome == HitOutcome.Bloqueo)
			{
				defender.ReceiveBlock(in e);
			}
			else
			{
				defender.ReceiveHit(in e);
			}
			float num = defender.TakePushOverflow();
			if (num > 0.001f)
			{
				attacker.AddPushback(attacker.Position - defender.Position, num);
			}
			bool pesado = e.move.pesado;
			int ticks;
			float shakeAmount;
			if (e.outcome == HitOutcome.Bloqueo)
			{
				ticks = pausaBloqueo + (pesado ? 1 : 0);
				shakeAmount = 0.006f;
			}
			else if (e.knockout || defender.IsKO)
			{
				ticks = pausaKO;
				shakeAmount = 0.03f;
			}
			else if (pesado)
			{
				ticks = pausaPesado;
				shakeAmount = 0.025f;
			}
			else
			{
				ticks = pausaLigero;
				shakeAmount = 0.012f;
			}
			attacker.Freeze(ticks, 0f);
			defender.Freeze(ticks, shakeAmount);
			bool isSuper = e.move.IsSuper;
			if (e.outcome == HitOutcome.Impacto)
			{
				if (!isSuper && attacker.data != null)
				{
					float num2 = (pesado ? attacker.data.superPorGolpePesado : attacker.data.superPorGolpeLigero);
					if (e.dodgeCounter)
					{
						num2 += attacker.data.superPorContra;
					}
					attacker.AddSuper(num2);
				}
				if (defender.data != null)
				{
					defender.AddSuper(defender.data.superPorGolpeRecibido);
				}
			}
			else if (e.outcome == HitOutcome.Bloqueo)
			{
				if (!isSuper && attacker.data != null)
				{
					attacker.AddSuper(attacker.data.superPorBloqueado);
				}
				if (defender.data != null)
				{
					defender.AddSuper(defender.data.superPorBloquear);
				}
				if (isSuper)
				{
					StartFalloCues(attacker, e.move, blocked: true);
				}
			}
			FighterStats fighterStats = matchStats[slot];
			if (e.outcome == HitOutcome.Impacto)
			{
				fighterStats.hits++;
				fighterStats.damageDealt += e.damage;
				if (e.counter || e.dodgeCounter)
				{
					fighterStats.counters++;
				}
			}
			matchStats[slot] = fighterStats;
			if (e.outcome == HitOutcome.Bloqueo && defender.Slot >= 0 && defender.Slot < 2)
			{
				matchStats[defender.Slot].blocks++;
			}
			HitResolved?.Invoke(e);
			HitstopStarted?.Invoke(e);
		}

		private void Separate()
		{
			Fighter fighter = Fighters[0];
			Fighter fighter2 = Fighters[1];
			if (fighter == null || fighter2 == null || fighter.data == null || fighter2.data == null || fighter.InSuperSequence || fighter2.InSuperSequence || (fighter.IsDown && fighter2.IsDown))
			{
				return;
			}
			Vector3 vector = fighter2.Position - fighter.Position;
			vector.y = 0f;
			float magnitude = vector.magnitude;
			float num = distanciaMinima;
			if (fighter.IsDown || fighter2.IsDown)
			{
				num *= 0.6f;
			}
			if (magnitude >= num)
			{
				return;
			}
			Vector3 vector2 = ((magnitude > 0.0001f) ? (vector / magnitude) : fighter.Forward);
			vector2.y = 0f;
			float num2 = num - magnitude;
			float num3 = ((fighter.data.empujeRecibido > 0f) ? (1f / fighter.data.empujeRecibido) : 1f);
			float num4 = ((fighter2.data.empujeRecibido > 0f) ? (1f / fighter2.data.empujeRecibido) : 1f);
			float num5 = num4 / (num3 + num4);
			float num6 = num3 / (num3 + num4);
			fighter.SetPosition(fighter.Position - vector2 * (num2 * num5));
			fighter2.SetPosition(fighter2.Position + vector2 * (num2 * num6));
			vector = fighter2.Position - fighter.Position;
			vector.y = 0f;
			float num7 = num - Vector3.Dot(vector, vector2);
			if (num7 <= 0.001f)
			{
				return;
			}
			float num8 = fighter.Arena.FreeDistance(fighter.Position, -vector2, fighter.data.radioCuerpo);
			float num9 = fighter2.Arena.FreeDistance(fighter2.Position, vector2, fighter2.data.radioCuerpo);
			if (num9 >= num8)
			{
				float num10 = Mathf.Min(num7, num9);
				fighter2.SetPosition(fighter2.Position + vector2 * num10);
				float num11 = num7 - num10;
				if (num11 > 0.001f)
				{
					fighter.SetPosition(fighter.Position - vector2 * Mathf.Min(num11, num8));
				}
			}
			else
			{
				float num12 = Mathf.Min(num7, num8);
				fighter.SetPosition(fighter.Position - vector2 * num12);
				float num13 = num7 - num12;
				if (num13 > 0.001f)
				{
					fighter2.SetPosition(fighter2.Position + vector2 * Mathf.Min(num13, num9));
				}
			}
		}

		private void EndRound(RoundEndReason reason)
		{
			if (Phase == RoundPhase.Combate)
			{
				if (SuperSequenceActive)
				{
					AbortSuper();
				}
				float health = Fighters[0].Health01;
				float health2 = Fighters[1].Health01;
				int num = reason switch
				{
					RoundEndReason.DobleKO => -1, 
					RoundEndReason.KO => Fighters[0].IsKO ? 1 : 0, 
					_ => (Mathf.Abs(health - health2) < 0.0001f) ? (-1) : ((!(health > health2)) ? 1 : 0), 
				};
				if (num >= 0)
				{
					Wins[num]++;
				}
				LastRoundWinner = num;
				LastRoundReason = reason;
				for (int i = 0; i < 2; i++)
				{
					FighterStats fighterStats = matchStats[i];
					fighterStats.dodges += Fighters[i].Stats.dodges;
					matchStats[i] = fighterStats;
				}
				SetPhase(RoundPhase.FinRonda);
				if (num >= 0 && !Fighters[num].IsKO)
				{
					StartCoroutineVictory(Fighters[num]);
				}
				RoundEnded?.Invoke(num, reason);
			}
		}

		private void StartCoroutineVictory(Fighter f)
		{
			StopVictory();
			victoryRoutine = StartCoroutine(VictoryAfter(f, 0.9f));
		}

		private void StopVictory()
		{
			if (victoryRoutine != null)
			{
				StopCoroutine(victoryRoutine);
			}
			victoryRoutine = null;
		}

		private IEnumerator VictoryAfter(Fighter f, float delay)
		{
			yield return new WaitForSeconds(delay);
			while (f != null && (f.State == FighterState.Derribo || f.State == FighterState.Levantada))
			{
				yield return null;
			}
			victoryRoutine = null;
			if (f != null && (Phase == RoundPhase.FinRonda || Phase == RoundPhase.FinPartida) && !f.IsKO && !f.InSuperSequence)
			{
				f.SetVictory();
			}
		}

		private void EndMatch()
		{
			int winner = ((Wins[0] == Wins[1]) ? (-1) : ((Wins[0] <= Wins[1]) ? 1 : 0));
			LastResult = new MatchResult
			{
				winner = winner,
				winsP1 = Wins[0],
				winsP2 = Wins[1],
				rounds = Round,
				statsP1 = matchStats[0],
				statsP2 = matchStats[1]
			};
			SetPhase(RoundPhase.FinPartida);
			MatchEnded?.Invoke(LastResult);
		}

		public void DebugSetClock(float seconds)
		{
			Clock = seconds;
		}

		public void Place(Vector3 a, Vector3 b)
		{
			AbortSuper();
			Vector3 vector = b - a;
			float num = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
			Fighters[0].ResetFighter(a, num);
			Fighters[1].ResetFighter(b, num + 180f);
			Fighter[] fighters = Fighters;
			for (int i = 0; i < fighters.Length; i++)
			{
				fighters[i].Activate();
			}
			ICommandSource[] sources = Sources;
			for (int i = 0; i < sources.Length; i++)
			{
				sources[i]?.ResetSource();
			}
		}

		public Vector3 AnchorToWorld(Vector3 local)
		{
			return SuperAnchorPos + SuperAnchorRot * local;
		}

		public Vector3 AnchorDirToWorld(Vector3 local)
		{
			return SuperAnchorRot * local;
		}

		private void OnSuperMoveStarted(Fighter f, MoveData m)
		{
			SuperData superData = ((f != null && f.data != null) ? f.data.super : null);
			int num = ((f != null) ? f.Slot : (-1));
			if (num >= 0 && num < 2)
			{
				falloCues[num] = default;
				if (superData != null)
				{
					startupCues[num] = new CueTrack
					{
						active = true,
						super = superData,
						owner = f,
						serial = f.MoveSerial,
						prev = -1f
					};
				}
				else
				{
					startupCues[num] = default;
				}
			}
			SuperStarted?.Invoke(f, superData);
			if (num >= 0 && num < 2)
			{
				TickStartupCues(num);
			}
		}

		private void StartFalloCues(Fighter f, MoveData m, bool blocked = false)
		{
			if (!(f == null) && !(m == null))
			{
				SuperData superData = ((f.data != null) ? f.data.super : null);
				int slot = f.Slot;
				if (!(superData == null) && slot >= 0 && slot <= 1)
				{
					falloCues[slot] = new CueTrack
					{
						active = true,
						super = superData,
						owner = f,
						serial = f.MoveSerial,
						prev = -1f,
						time = f.StateTime - m.ActiveEnd,
						sounds = ((blocked && superData.sonidosBloqueo != null && superData.sonidosBloqueo.Length != 0) ? superData.sonidosBloqueo : superData.sonidosFallo)
					};
					FireTrack(ref falloCues[slot], falloCues[slot].sounds, superData.efectosFallo);
				}
			}
		}

		private void TickSuperMoveCues(int slot, float dt)
		{
			TickStartupCues(slot);
			ref CueTrack reference = ref falloCues[slot];
			if (!reference.active)
			{
				return;
			}
			Fighter owner = reference.owner;
			if (owner == null || reference.super == null || owner.InSuperSequence)
			{
				reference = default;
				return;
			}
			if (!owner.Frozen)
			{
				reference.time += dt;
			}
			FireTrack(ref reference, reference.sounds, reference.super.efectosFallo);
			if (reference.time > 3f)
			{
				reference = default;
			}
		}

		private void TickStartupCues(int slot)
		{
			ref CueTrack reference = ref startupCues[slot];
			if (reference.active)
			{
				Fighter owner = reference.owner;
				if (owner == null || reference.super == null || owner.State != FighterState.Ataque || owner.Move == null || !owner.Move.IsSuper || owner.MoveSerial != reference.serial)
				{
					reference = default;
					return;
				}
				reference.time = owner.StateTime;
				FireTrack(ref reference, reference.super.sonidosArranque, reference.super.efectosArranque);
			}
		}

		private void FireTrack(ref CueTrack track, SuperCue[] sounds, SuperCue[] effects)
		{
			float prev = track.prev;
			float time = track.time;
			if (!(time <= prev))
			{
				track.prev = time;
				Fighter owner = track.owner;
				Fighter victim = ((owner != null) ? owner.Opponent : null);
				FireCues(track.super, sounds, prev, time, sound: true, owner, victim, inSequence: false);
				FireCues(track.super, effects, prev, time, sound: false, owner, victim, inSequence: false);
			}
		}

		private void ClearCueTracks()
		{
			for (int i = 0; i < 2; i++)
			{
				startupCues[i] = default;
				falloCues[i] = default;
			}
		}

		private void FireCues(SuperData sd, SuperCue[] cues, float prev, float cur, bool sound, Fighter attacker, Fighter victim, bool inSequence)
		{
			if (cues == null)
			{
				return;
			}
			for (int i = 0; i < cues.Length; i++)
			{
				float t = cues[i].t;
				if (t > prev && t <= cur)
				{
					RaiseCue(sd, in cues[i], sound, attacker, victim, inSequence);
				}
			}
		}

		private void RaiseCue(SuperData sd, in SuperCue cue, bool sound, Fighter attacker, Fighter victim, bool inSequence)
		{
			Action<SuperCueEvent> action = SuperCue;
			if (action == null)
			{
				return;
			}
			string quien = cue.quien;
			bool flag = string.IsNullOrEmpty(quien);
			Fighter fighter = attacker;
			if (!flag && quien.StartsWith("v", StringComparison.OrdinalIgnoreCase) && victim != null)
			{
				fighter = victim;
			}
			Transform transform = null;
			if (fighter != null && !string.IsNullOrEmpty(cue.hueso))
			{
				RobotRig rig = fighter.Rig;
				if (rig != null)
				{
					transform = rig.Bone(cue.hueso);
				}
			}
			Vector3 position = ((transform != null) ? transform.position : ((flag & inSequence) ? SuperAnchorPos : ((!(fighter != null)) ? SuperAnchorPos : (fighter.Position + Vector3.up))));
			Vector3 forward = (inSequence ? AnchorDirToWorld(Vector3.forward) : ((attacker != null) ? attacker.ToOpponent : Vector3.forward));
			action(new SuperCueEvent
			{
				super = sd,
				cue = cue,
				sound = sound,
				owner = fighter,
				anchor = transform,
				position = position,
				forward = forward
			});
		}

		private void BeginSuper(Fighter atk, Fighter vic, SuperData sd, in HitEvent contact)
		{
			if (!(atk == null) && !(vic == null) && !(sd == null))
			{
				ClearCueTracks();
				superMove = ((contact.move != null) ? contact.move : sd.golpe);
				Vector3 vector = vic.Position - atk.Position;
				vector.y = 0f;
				superYaw = ((vector.sqrMagnitude > 1E-06f) ? (Mathf.Atan2(vector.x, vector.z) * 57.29578f) : atk.Yaw);
				SuperAnchorPos = FitAnchor(rot: SuperAnchorRot = Quaternion.Euler(0f, superYaw, 0f), sd: sd, origin: atk.Position);
				ActiveSuper = sd;
				SuperAttacker = atk;
				SuperVictim = vic;
				SuperTime = (superTimePrev = 0f);
				superHold = 0;
				SuperSequenceActive = true;
				SampleTracks(sd, 0f, out var pa, out var ya, out var pv, out var yv);
				atk.Teleport(AnchorToWorld(pa), superYaw + ya);
				vic.Teleport(AnchorToWorld(pv), superYaw + yv);
				atk.EnterSuperSequence(asAttacker: true, sd.clipAtacante);
				vic.EnterSuperSequence(asAttacker: false, sd.clipVictima);
				atk.SetSequenceTime(0f);
				vic.SetSequenceTime(0f);
				atk.SequencePose(0.02f);
				vic.SequencePose(0.02f);
				SuperSequenceStarted?.Invoke(atk, vic, sd);
				if (SuperSequenceActive)
				{
					ProcessSequenceEvents(-1f, 0f);
				}
			}
		}

		private static void SampleTracks(SuperData sd, float t, out Vector3 pa, out float ya, out Vector3 pv, out float yv)
		{
			SuperData.Sample(sd.pistaAtacante, t, out pa, out ya);
			if (sd.pistaVictima != null && sd.pistaVictima.Length != 0)
			{
				SuperData.Sample(sd.pistaVictima, t, out pv, out yv);
				return;
			}
			pv = new Vector3(0f, 0f, sd.distanciaInicial);
			yv = 180f;
		}

		private Vector3 FitAnchor(SuperData sd, Vector3 origin, Quaternion rot)
		{
			ArenaBounds bounds = Bounds;
			float minX = float.MaxValue;
			float maxX = float.MinValue;
			float minZ = float.MaxValue;
			float maxZ = float.MinValue;
			Extent(sd.pistaAtacante, bounds, origin, rot, ref minX, ref maxX, ref minZ, ref maxZ);
			if (sd.pistaVictima != null && sd.pistaVictima.Length != 0)
			{
				Extent(sd.pistaVictima, bounds, origin, rot, ref minX, ref maxX, ref minZ, ref maxZ);
			}
			else
			{
				Grow(bounds.ToLocal(origin + rot * new Vector3(0f, 0f, sd.distanciaInicial)), ref minX, ref maxX, ref minZ, ref maxZ);
			}
			if (minX > maxX)
			{
				return origin;
			}
			float num = FitShift(minX, maxX, bounds.mitad.x - 0.55f);
			float num2 = FitShift(minZ, maxZ, bounds.mitad.y - 0.55f);
			Vector3 local = bounds.ToLocal(origin);
			local.x += num;
			local.z += num2;
			Vector3 result = bounds.ToWorld(local);
			result.y = origin.y;
			return result;
		}

		private static void Extent(SuperRootKey[] keys, ArenaBounds b, Vector3 origin, Quaternion rot, ref float minX, ref float maxX, ref float minZ, ref float maxZ)
		{
			if (keys != null)
			{
				for (int i = 0; i < keys.Length; i++)
				{
					Vector3 pos = keys[i].pos;
					pos.y = 0f;
					Grow(b.ToLocal(origin + rot * pos), ref minX, ref maxX, ref minZ, ref maxZ);
				}
			}
		}

		private static void Grow(Vector3 l, ref float minX, ref float maxX, ref float minZ, ref float maxZ)
		{
			if (l.x < minX)
			{
				minX = l.x;
			}
			if (l.x > maxX)
			{
				maxX = l.x;
			}
			if (l.z < minZ)
			{
				minZ = l.z;
			}
			if (l.z > maxZ)
			{
				maxZ = l.z;
			}
		}

		private static float FitShift(float min, float max, float limit)
		{
			if (limit <= 0f)
			{
				return (0f - (min + max)) * 0.5f;
			}
			if (max - min > 2f * limit)
			{
				return (0f - (min + max)) * 0.5f;
			}
			if (min < 0f - limit)
			{
				return 0f - limit - min;
			}
			if (max > limit)
			{
				return limit - max;
			}
			return 0f;
		}

		private void SuperTick(float dt)
		{
			SuperData activeSuper = ActiveSuper;
			Fighter superAttacker = SuperAttacker;
			Fighter superVictim = SuperVictim;
			if (activeSuper == null || superAttacker == null || superVictim == null)
			{
				AbortSuper();
				return;
			}
			superTimePrev = SuperTime;
			float num = Mathf.Max(0f, activeSuper.duracion);
			if (superHold > 0)
			{
				superHold--;
				superAttacker.HoldSequence();
				superVictim.HoldSequence();
				superAttacker.SetSequenceTime(SuperTime);
				superVictim.SetSequenceTime(SuperTime);
				superAttacker.SequencePose(dt);
				superVictim.SequencePose(dt);
				if (superHold == 0 && SuperTime >= num - 1E-05f)
				{
					EndSuper();
				}
				return;
			}
			float superTime = SuperTime;
			float num2 = Mathf.Min(superTime + dt, num);
			SuperImpact[] impactos = activeSuper.impactos;
			if (impactos != null)
			{
				for (int i = 0; i < impactos.Length; i++)
				{
					if (impactos[i].t > superTime && impactos[i].t < num2)
					{
						num2 = impactos[i].t;
					}
				}
			}
			SuperTime = num2;
			PlaceSequence(activeSuper, superAttacker, superVictim, num2, dt);
			ProcessSequenceEvents(superTime, num2);
			if (SuperSequenceActive && superHold == 0 && SuperTime >= num - 1E-05f)
			{
				EndSuper();
			}
		}

		private void PlaceSequence(SuperData sd, Fighter atk, Fighter vic, float t, float dt)
		{
			SampleTracks(sd, t, out var pa, out var ya, out var pv, out var yv);
			atk.SetSequenceRoot(AnchorToWorld(pa), superYaw + ya);
			vic.SetSequenceRoot(AnchorToWorld(pv), superYaw + yv);
			atk.SetSequenceTime(t);
			vic.SetSequenceTime(t);
			atk.SequencePose(dt);
			vic.SequencePose(dt);
		}

		private void ProcessSequenceEvents(float prev, float cur)
		{
			SuperData activeSuper = ActiveSuper;
			if (activeSuper == null)
			{
				return;
			}
			SuperImpact[] impactos = activeSuper.impactos;
			if (impactos != null)
			{
				for (int i = 0; i < impactos.Length; i++)
				{
					if (impactos[i].t > prev && impactos[i].t <= cur)
					{
						ApplySuperImpact(i);
						if (!SuperSequenceActive || ActiveSuper != activeSuper)
						{
							return;
						}
					}
				}
			}
			FireCues(activeSuper, activeSuper.sonidos, prev, cur, sound: true, SuperAttacker, SuperVictim, inSequence: true);
			FireCues(activeSuper, activeSuper.efectos, prev, cur, sound: false, SuperAttacker, SuperVictim, inSequence: true);
		}

		private void ApplySuperImpact(int i)
		{
			SuperData activeSuper = ActiveSuper;
			Fighter superAttacker = SuperAttacker;
			Fighter superVictim = SuperVictim;
			if (!(activeSuper == null) && !(superAttacker == null) && !(superVictim == null) && activeSuper.impactos != null && i >= 0 && i < activeSuper.impactos.Length)
			{
				SuperImpact superImpact = activeSuper.impactos[i];
				bool flag = superImpact.remate || i == activeSuper.impactos.Length - 1;
				RobotRig rig = superVictim.Rig;
				Transform transform = ((rig != null && !string.IsNullOrEmpty(superImpact.huesoVictima)) ? rig.Bone(superImpact.huesoVictima) : null);
				Vector3 point = ((transform != null) ? transform.position : (superVictim.Position + Vector3.up * 1.3f));
				Vector3 vector = AnchorDirToWorld(superImpact.direccion);
				vector = ((vector.sqrMagnitude > 1E-06f) ? vector.normalized : AnchorDirToWorld(Vector3.forward));
				float health = superVictim.Health;
				superVictim.ApplyScriptedDamage(superImpact.danio, flag);
				int num = Mathf.Max(0, Mathf.RoundToInt(health - superVictim.Health));
				int num2 = superVictim.ZoneIndexForBone(superImpact.huesoVictima);
				HurtboxSpec[] array = ((superVictim.data != null) ? superVictim.data.zonas : null);
				string text = ((num2 >= 0 && array != null && num2 < array.Length) ? array[num2].pieza : null);
				if (superVictim.Damage != null && !string.IsNullOrEmpty(text))
				{
					superVictim.Damage.Hit(text, point, vector, flag ? 0.4f : 0.2f);
				}
				bool knockout = flag && superVictim.Health <= 0f;
				HitEvent obj = new HitEvent
				{
					attacker = superAttacker,
					defender = superVictim,
					move = ((superMove != null) ? superMove : activeSuper.golpe),
					outcome = HitOutcome.Impacto,
					point = point,
					direction = vector,
					part = text,
					damage = num,
					knockdown = (flag && activeSuper.victimaDerribada),
					knockout = knockout,
					bone = superImpact.huesoVictima,
					zone = num2,
					sweepDir = vector,
					contactFrac = 1f,
					attackerBone = superImpact.huesoAtacante,
					super = true,
					superIndex = i,
					superFinisher = flag
				};
				superHold = Mathf.Max(superHold, Mathf.Max(0, superImpact.pausa));
				superVictim.AddShake(flag ? 0.03f : 0.015f);
				superAttacker.Stats.hits++;
				superAttacker.Stats.damageDealt += num;
				int slot = superAttacker.Slot;
				if (slot >= 0 && slot < 2)
				{
					FighterStats fighterStats = matchStats[slot];
					fighterStats.hits++;
					fighterStats.damageDealt += num;
					matchStats[slot] = fighterStats;
				}
				HitResolved?.Invoke(obj);
				HitstopStarted?.Invoke(obj);
			}
		}

		private void EndSuper()
		{
			SuperData activeSuper = ActiveSuper;
			Fighter superAttacker = SuperAttacker;
			Fighter superVictim = SuperVictim;
			bool flag = superVictim != null && superVictim.Health <= 0f;
			SuperSequenceActive = false;
			superHold = 0;
			ClearCueTracks();
			if (superAttacker != null)
			{
				superAttacker.ExitSuperSequence(knockedDown: false, ko: false);
			}
			if (superVictim != null)
			{
				superVictim.ExitSuperSequence(activeSuper == null || activeSuper.victimaDerribada, flag);
			}
			Separate();
			for (int i = 0; i < 2; i++)
			{
				Sources[i]?.ResetSource();
			}
			SuperSequenceEnded?.Invoke(superAttacker, superVictim, activeSuper, flag);
			if (!SuperSequenceActive)
			{
				ActiveSuper = null;
				Fighter superAttacker2 = (SuperVictim = null);
				SuperAttacker = superAttacker2;
				superMove = null;
			}
			if (flag && Mode != MatchMode.Entrenamiento && Phase == RoundPhase.Combate)
			{
				EndRound(RoundEndReason.KO);
			}
		}

		public void AbortSuper()
		{
			AbortSuper(notify: true, restore: true);
		}

		private void AbortSuper(bool notify, bool restore)
		{
			bool superSequenceActive = SuperSequenceActive;
			SuperData activeSuper = ActiveSuper;
			Fighter superAttacker = SuperAttacker;
			Fighter superVictim = SuperVictim;
			SuperSequenceActive = false;
			superHold = 0;
			ClearCueTracks();
			if (restore)
			{
				if (superSequenceActive)
				{
					if (superAttacker != null)
					{
						superAttacker.AbortSuperSequence();
					}
					if (superVictim != null && superVictim != superAttacker)
					{
						superVictim.AbortSuperSequence();
					}
				}
				for (int i = 0; i < 2; i++)
				{
					Fighter fighter = Fighters[i];
					if (fighter != null && fighter.InSuperSequence)
					{
						fighter.AbortSuperSequence();
					}
				}
			}
			if (superSequenceActive & notify)
			{
				SuperSequenceEnded?.Invoke(superAttacker, superVictim, activeSuper, arg4: false);
			}
			if (!SuperSequenceActive)
			{
				ActiveSuper = null;
				Fighter superAttacker2 = (SuperVictim = null);
				SuperAttacker = superAttacker2;
				SuperTime = (superTimePrev = 0f);
				superMove = null;
			}
		}
	}
}
