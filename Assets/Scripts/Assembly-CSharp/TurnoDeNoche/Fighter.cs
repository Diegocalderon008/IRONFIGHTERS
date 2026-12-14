using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	[RequireComponent(typeof(RobotPoser))]
	public sealed class Fighter : MonoBehaviour
	{
		public const float BufferWindow = 0.2f;

		public const float GiroFactorMovimiento = 0.7f;

		public const float GiroDuracionMax = 0.2f;

		public const float GiroAnguloSalida = 10f;

		private const float GiroVelocidadExtra = 2.2f;

		public const float EsquivaDesplazamientoInvulnerable = 0.15f;

		public const float VentanaFlanco = 0.6f;

		public const float AnguloFlanco = 45f;

		public const float MultiplicadorMaximo = 1.35f;

		public const float RadioTorsoBrazo = 0.35f;

		public const float CierreEnlace = 0.04f;

		public const float GuiadoSuper = 25f;

		private const float MargenAlcanceContacto = 0.6f;

		private const float MargenEsquivaEnAlcance = 0.4f;

		private const float DistanciaMinimaCarrera = 1f;

		public const float DuracionDerribo = 1.05f;

		public const float DuracionLevantada = 0.75f;

		private const float DerriboTrasSuper = 0.45f;

		public const float DuracionLevantadaEspalda = 1.2f;

		private bool levantadaContinua;

		private float levantadaLen = 0.75f;

		private const float SnapSettle = 0.02f;

		private const float ReaccionInicio = 0.01f;

		public RobotData data;

		public FighterStats Stats;

		private MoveInput buffered;

		private float bufferAge = 99f;

		private bool bufferedDodge;

		private Vector3 bufferedDodgeDir;

		private float dodgeBufferAge = 99f;

		private bool blockHeld;

		private float dodgeSign = 1f;

		private Vector3 lastCommandMove;

		private Vector3 knockVelocity;

		private float pushOverflow;

		private float stunTime;

		private bool moveActiveFired;

		private float whiffStepLeft;

		private float whiffStepDone;

		private bool flankMove;

		private float lastDistance;

		private int frozenTicks;

		private float shake;

		private bool chained;

		private float lastTickDt = 1f / 60f;

		private float recoveryClipUntil;

		private bool recoveryOnlyClip;

		private float recoveryClipFrom;

		private float clock;

		private float moveStartClock = -99f;

		private float sideDodgeEnd = -99f;

		private float dodgeTravel;

		private float counterUntil;

		private bool counterMove;

		private float counterLunge;

		private const float ContraPasoMax = 0.9f;

		private bool dodgedDuringActive;

		private float dashSide = 1f;

		private bool dashStarted;

		private float dashBaseYaw;

		private Vector3 prevPosition;

		private float prevYaw;

		private bool initialized;

		private static readonly Dictionary<string, string> leftClipNames = new Dictionary<string, string>();

		private Vector3 prevHitbox;

		private int prevHitboxSerial = -1;

		public static bool DiagFallos;

		private float diagHueco = float.MaxValue;

		private string diagFallo;

		private Vector3 sweepFrom;

		private Vector3 sweepTo;

		private Transform[] zoneBones;

		private float seqTime;

		private float seqTimePrev;

		public int Slot { get; private set; }

		public Fighter Opponent { get; set; }

		public RobotPoser Poser { get; private set; }

		public RobotRig Rig
		{
			get
			{
				if (!(Poser != null))
				{
					return null;
				}
				return Poser.Rig;
			}
		}

		public DamageVisuals Damage { get; private set; }

		public ArenaBounds Arena { get; set; } = ArenaBounds.Default;

		public Vector3 Position { get; private set; }

		public float Yaw { get; private set; }

		public Vector3 Velocity { get; private set; }

		public FighterState State { get; private set; } = FighterState.Espera;

		public float StateTime { get; private set; }

		public float Health { get; private set; }

		public float Energy { get; private set; }

		public MoveData Move { get; private set; }

		public HitOutcome MoveOutcome { get; private set; }

		public int MoveSerial { get; private set; }

		public float ExtraRecovery { get; private set; }

		public bool Frozen => frozenTicks > 0;

		public bool FlankReady => clock - sideDodgeEnd <= 0.6f;

		public int MaxHealth
		{
			get
			{
				if (!(data != null))
				{
					return 100;
				}
				return data.vida;
			}
		}

		public float Health01 => Mathf.Clamp01(Health / (float)Mathf.Max(1, MaxHealth));

		public float Energy01
		{
			get
			{
				if (!(data != null))
				{
					return 0f;
				}
				return Mathf.Clamp01(Energy / data.energiaMax);
			}
		}

		public Vector3 Forward => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;

		public Vector3 Right => Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;

		public bool IsAttacking
		{
			get
			{
				if (State == FighterState.Ataque)
				{
					return Move != null;
				}
				return false;
			}
		}

		public bool InStartup
		{
			get
			{
				if (IsAttacking)
				{
					return StateTime < Move.anticipacion;
				}
				return false;
			}
		}

		public bool InActive
		{
			get
			{
				if (IsAttacking && StateTime >= Move.ActiveStart)
				{
					return StateTime < Move.ActiveEnd;
				}
				return false;
			}
		}

		public bool InRecovery
		{
			get
			{
				if ((State == FighterState.Ataque || State == FighterState.Esquiva) && Move != null)
				{
					return StateTime >= Move.ActiveEnd;
				}
				return false;
			}
		}

		public bool IsBlocking
		{
			get
			{
				if (State != FighterState.Bloqueo)
				{
					return State == FighterState.BloqueoImpacto;
				}
				return true;
			}
		}

		public bool IsDodging => State == FighterState.Esquiva;

		public bool IsDown
		{
			get
			{
				if (State != FighterState.Derribo && State != FighterState.Levantada)
				{
					return State == FighterState.KO;
				}
				return true;
			}
		}

		public bool IsStunned
		{
			get
			{
				if (State != FighterState.Impacto && State != FighterState.BloqueoImpacto)
				{
					return State == FighterState.Rotura;
				}
				return true;
			}
		}

		public bool IsKO => State == FighterState.KO;

		public bool IsNeutral
		{
			get
			{
				if (State != FighterState.Guardia && State != FighterState.Locomocion && State != FighterState.Arranque && State != FighterState.Frenado)
				{
					return State == FighterState.Giro;
				}
				return true;
			}
		}

		public bool CanAct
		{
			get
			{
				if (!IsNeutral)
				{
					return State == FighterState.Bloqueo;
				}
				return true;
			}
		}

		public bool IsInvulnerable
		{
			get
			{
				if (InSuperSequence)
				{
					return true;
				}
				if (State == FighterState.Derribo || State == FighterState.KO)
				{
					return true;
				}
				if (State == FighterState.Levantada)
				{
					return true;
				}
				if (Move == null || Move.invulnerableHasta <= Move.invulnerableDesde)
				{
					return false;
				}
				if (State == FighterState.Esquiva)
				{
					if (StateTime > Move.invulnerableHasta)
					{
						return false;
					}
					float magnitude = Move.desplazamiento.magnitude;
					if (magnitude < 0.05f)
					{
						return StateTime >= Move.invulnerableDesde;
					}
					return dodgeTravel >= Mathf.Min(0.15f, magnitude * 0.6f) - 0.0001f;
				}
				if (State == FighterState.Ataque)
				{
					if (StateTime >= Move.invulnerableDesde)
					{
						return StateTime <= Move.invulnerableHasta;
					}
					return false;
				}
				return false;
			}
		}

		public float DistanceToOpponent
		{
			get
			{
				if (Opponent == null)
				{
					return 99f;
				}
				Vector3 vector = Opponent.Position - Position;
				vector.y = 0f;
				return vector.magnitude;
			}
		}

		public Vector3 ToOpponent
		{
			get
			{
				if (Opponent == null)
				{
					return Forward;
				}
				Vector3 vector = Opponent.Position - Position;
				vector.y = 0f;
				if (!(vector.sqrMagnitude > 1E-06f))
				{
					return Forward;
				}
				return vector.normalized;
			}
		}

		public bool NearEdge => Arena.DistanceToEdge(Position, data.radioCuerpo) < 0.45f;

		public bool Chained => chained;

		public bool FlankAttack => flankMove;

		public string LastMissDiag { get; private set; }

		public Vector3 HitboxCenter
		{
			get
			{
				if (Move == null)
				{
					return Position;
				}
				Transform transform = ((Rig != null) ? Rig.Bone(Move.hueso) : null);
				if (!(transform != null))
				{
					return Position + Vector3.up * 1.4f + Forward;
				}
				return transform.TransformPoint(Move.offsetHueso);
			}
		}

		private Vector3 TorsoAxisPoint
		{
			get
			{
				if (!(Rig != null) || !(Rig.torso != null))
				{
					return Position;
				}
				return Rig.torso.position;
			}
		}

		public float SuperMeter { get; private set; }

		public float SuperMax
		{
			get
			{
				if (!(data != null) || !(data.superMax > 0f))
				{
					return 100f;
				}
				return data.superMax;
			}
		}

		public float Super01 => Mathf.Clamp01(SuperMeter / SuperMax);

		public bool HasSuper
		{
			get
			{
				if (data != null && data.super != null)
				{
					return data.super.golpe != null;
				}
				return false;
			}
		}

		public bool SuperReady
		{
			get
			{
				if (HasSuper)
				{
					return SuperMeter >= SuperMax - 0.01f;
				}
				return false;
			}
		}

		public bool InSuperSequence
		{
			get
			{
				if (State != FighterState.SuperAtaque)
				{
					return State == FighterState.SuperVictima;
				}
				return true;
			}
		}

		public bool CounterWindow => clock < counterUntil;

		private bool TumbadoTrasSuper
		{
			get
			{
				if (Poser != null && Poser.Anim.Current != null)
				{
					return Poser.Anim.Current.StartsWith("Recibe_", StringComparison.Ordinal);
				}
				return false;
			}
		}

		public event Action<Fighter, MoveData> MoveStarted;

		public event Action<Fighter, MoveData> MoveActive;

		public event Action<Fighter, MoveData, WhiffReason> MoveWhiffed;

		public event Action<Fighter, FighterState> StateChanged;

		public event Action<Fighter, bool, float, Vector3> Footstep;

		public event Action<Fighter, float> SuperChanged;

		public event Action<Fighter> SuperFilled;

		public void Init(RobotData robot, int slot)
		{
			data = robot;
			Slot = slot;
			Poser = GetComponent<RobotPoser>();
			Damage = GetComponent<DamageVisuals>();
			Poser.Init(robot);
			Poser.Footstep -= OnPoserFootstep;
			Poser.Footstep += OnPoserFootstep;
			zoneBones = null;
			initialized = true;
		}

		private void OnPoserFootstep(bool left, float intensity, Vector3 pos)
		{
			Footstep?.Invoke(this, left, intensity, pos);
		}

		public void ResetFighter(Vector3 position, float yaw)
		{
			Position = Arena.Clamp(position, data.radioCuerpo);
			Yaw = yaw;
			prevPosition = Position;
			prevYaw = Yaw;
			Velocity = Vector3.zero;
			knockVelocity = Vector3.zero;
			pushOverflow = 0f;
			Health = data.vida;
			Energy = data.energiaMax;
			Move = null;
			MoveOutcome = HitOutcome.Ninguno;
			ClearBuffer();
			frozenTicks = 0;
			shake = 0f;
			stunTime = 0f;
			whiffStepLeft = 0f;
			lastDistance = 0f;
			recoveryClipUntil = 0f;
			sideDodgeEnd = -99f;
			dodgeTravel = 0f;
			counterUntil = 0f;
			counterMove = false;
			counterLunge = 0f;
			dodgedDuringActive = false;
			seqTime = (seqTimePrev = 0f);
			Stats = default;
			base.transform.SetPositionAndRotation(Position, Quaternion.Euler(0f, Yaw, 0f));
			if (Damage != null)
			{
				Damage.ResetAll();
			}
			Poser.EyeOverride = 1f;
			Poser.ClearContactLayers();
			Poser.ResetSuperVisuals();
			Poser.SetFeetIK(on: true);
			Poser.Feet.Enabled = true;
			Poser.Anim.PlayLocomotion(0f);
			Poser.Anim.SetLocomotion(Vector2.zero, 1f, 0f);
			Poser.TickPose(0.02f);
			Poser.ResetPose();
			SetState(FighterState.Espera);
		}

		public void SetIntro()
		{
			SetState(FighterState.Intro);
			if (Poser.Anim.Has("Intro"))
			{
				Poser.Anim.Play("Intro", 0.1f);
			}
		}

		public void SetWaiting()
		{
			SetState(FighterState.Espera);
			Poser.Anim.PlayLocomotion(0.25f);
		}

		public void Activate()
		{
			if (State == FighterState.Espera || State == FighterState.Intro)
			{
				SetState(FighterState.Guardia);
				Poser.Anim.PlayLocomotion(0.2f);
			}
		}

		public void SetVictory()
		{
			Move = null;
			Velocity = Vector3.zero;
			SetState(FighterState.Victoria);
			Poser.Anim.Play("Victoria", 0.25f);
		}

		public void Freeze(int ticks, float shakeAmount)
		{
			frozenTicks = Mathf.Max(frozenTicks, ticks);
			shake = Mathf.Max(shake, shakeAmount);
			prevPosition = Position;
			prevYaw = Yaw;
		}

		public void AddShake(float amount)
		{
			shake = Mathf.Max(shake, amount);
		}

		public void RestoreHealth()
		{
			Health = data.vida;
			Energy = data.energiaMax;
			if (Damage != null)
			{
				Damage.ResetAll();
			}
		}

		public void DebugSetHealth(float value)
		{
			Health = Mathf.Clamp(value, 1f, data.vida);
		}

		public void ClearBuffer()
		{
			buffered = MoveInput.Ninguno;
			bufferedDodge = false;
			bufferAge = (dodgeBufferAge = 99f);
		}

		private void SetState(FighterState s)
		{
			State = s;
			StateTime = 0f;
			recoveryClipUntil = 0f;
			recoveryOnlyClip = false;
			if (s != FighterState.Derribo && s != FighterState.Levantada)
			{
				levantadaContinua = false;
				levantadaLen = 0.75f;
			}
			if (Poser != null && Poser.Feet != null)
			{
				Poser.Feet.Enabled = s != FighterState.Derribo && s != FighterState.KO && s != FighterState.Levantada && s != FighterState.SuperAtaque && s != FighterState.SuperVictima;
			}
			StateChanged?.Invoke(this, s);
		}

		public void Simulate(in FighterCommand cmd, float dt)
		{
			if (!initialized || InSuperSequence)
			{
				return;
			}
			clock += dt;
			prevPosition = Position;
			prevYaw = Yaw;
			if (frozenTicks > 0)
			{
				frozenTicks--;
				UpdateBuffer(in cmd, 0f);
				return;
			}
			UpdateBuffer(in cmd, dt);
			StateTime += dt;
			lastTickDt = dt;
			RegenEnergy(dt);
			switch (State)
			{
			case FighterState.Guardia:
			case FighterState.Locomocion:
			case FighterState.Arranque:
			case FighterState.Frenado:
			case FighterState.Giro:
				NeutralUpdate(in cmd, dt);
				break;
			case FighterState.Bloqueo:
				BlockUpdate(in cmd, dt);
				break;
			case FighterState.Ataque:
				AttackUpdate(dt);
				break;
			case FighterState.Esquiva:
				DodgeUpdate(dt);
				break;
			case FighterState.BloqueoImpacto:
			case FighterState.Impacto:
			case FighterState.Rotura:
				StunUpdate(dt);
				break;
			case FighterState.Derribo:
				Velocity = Vector3.zero;
				if (StateTime >= 1.05f)
				{
					SetState(FighterState.Levantada);
					if (!levantadaContinua)
					{
						Poser.Anim.Play("Levantada", 0.15f);
					}
				}
				break;
			case FighterState.Levantada:
			{
				float num = levantadaLen - 0.4f;
				if (StateTime > num && !Poser.Feet.Enabled)
				{
					Poser.Feet.Enabled = true;
					Poser.SetFeetIK(on: true);
				}
				if (StateTime > num)
				{
					FaceOpponent(dt, data.giroGradosSeg);
				}
				if (StateTime >= levantadaLen)
				{
					ToNeutral(0.15f);
				}
				break;
			}
			case FighterState.KO:
				Velocity = Vector3.zero;
				Poser.EyeOverride = Mathf.MoveTowards(Poser.EyeOverride, 0f, dt * 0.8f);
				break;
			case FighterState.Intro:
			case FighterState.Victoria:
			case FighterState.Espera:
				Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, data.frenado * dt);
				if (State == FighterState.Espera)
				{
					FaceOpponent(dt, data.giroGradosSeg * 0.5f);
				}
				break;
			}
			Position += (Velocity + knockVelocity) * dt;
			knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, 9f * knockVelocity.magnitude * dt + 0.5f * dt);
			Position = Arena.Clamp(Position, data.radioCuerpo);
		}

		public void Pose(float dt)
		{
			if (!initialized || InSuperSequence)
			{
				return;
			}
			base.transform.SetPositionAndRotation(Position, Quaternion.Euler(0f, Yaw, 0f));
			if (frozenTicks <= 0)
			{
				Vector3 vector = Position - prevPosition;
				vector.y = 0f;
				lastDistance = vector.magnitude;
				if (State == FighterState.Guardia || State == FighterState.Locomocion || State == FighterState.Espera || State == FighterState.Arranque || State == FighterState.Frenado)
				{
					Vector3 vector2 = ((dt > 0f) ? (vector / dt) : Vector3.zero);
					Vector3 vector3 = Quaternion.Inverse(Quaternion.Euler(0f, Yaw, 0f)) * vector2;
					Poser.Anim.SetLocomotion(new Vector2(vector3.x, vector3.z), data.velocidadAvance * 0.55f, lastDistance);
				}
				if (IsAttacking || State == FighterState.Esquiva)
				{
					DriveMoveClip();
				}
				Poser.TickPose(dt);
			}
		}

		public void SetPosition(Vector3 p)
		{
			Position = Arena.Clamp(p, data.radioCuerpo);
		}

		private void UpdateBuffer(in FighterCommand cmd, float dt)
		{
			blockHeld = cmd.block;
			MoveInput moveInput = AttackFrom(in cmd);
			if (moveInput != MoveInput.Ninguno)
			{
				buffered = moveInput;
				bufferAge = 0f;
			}
			else
			{
				bufferAge += dt;
				if (bufferAge > 0.2f)
				{
					buffered = MoveInput.Ninguno;
				}
			}
			if (cmd.esquiva)
			{
				bufferedDodge = true;
				bufferedDodgeDir = cmd.move;
				dodgeBufferAge = 0f;
			}
			else
			{
				dodgeBufferAge += dt;
				if (dodgeBufferAge > 0.2f)
				{
					bufferedDodge = false;
				}
			}
			if (cmd.move.sqrMagnitude > 0.04f && bufferedDodge && dodgeBufferAge < 0.05f)
			{
				bufferedDodgeDir = cmd.move;
			}
			lastCommandMove = cmd.move;
		}

		private MoveInput AttackFrom(in FighterCommand cmd)
		{
			if (cmd.super && SuperReady)
			{
				return MoveInput.Super;
			}
			if (cmd.tecnica)
			{
				return MoveInput.Tecnica;
			}
			if (cmd.pesado)
			{
				return MoveInput.Pesado;
			}
			if (cmd.patada)
			{
				return MoveInput.Patada;
			}
			if (cmd.ligero)
			{
				return MoveInput.Ligero;
			}
			return MoveInput.Ninguno;
		}

		private MoveData BufferedMove()
		{
			if (buffered == MoveInput.Super && !SuperReady)
			{
				buffered = MoveInput.Ninguno;
				return null;
			}
			return data.MoveFor(buffered);
		}

		private void RegenEnergy(float dt)
		{
			float num = data.regeneracionEnergia;
			if (State == FighterState.Bloqueo || State == FighterState.BloqueoImpacto)
			{
				num *= 0.35f;
			}
			else if (State == FighterState.Esquiva || (State == FighterState.Ataque && Move != null && Move.costeEnergia > 0f))
			{
				num = 0f;
			}
			Energy = Mathf.Min(data.energiaMax, Energy + num * dt);
		}

		private bool TryStartActions(bool allowBlock)
		{
			if (bufferedDodge && Energy >= data.costeEsquiva)
			{
				StartDodge(bufferedDodgeDir);
				return true;
			}
			if (buffered != MoveInput.Ninguno)
			{
				MoveData moveData = BufferedMove();
				if (moveData != null && Energy >= moveData.costeEnergia)
				{
					buffered = MoveInput.Ninguno;
					if (moveData.tipo == MoveKind.Esquiva)
					{
						StartDodgeMove(moveData, lastCommandMove);
					}
					else
					{
						StartMove(moveData, isChain: false);
					}
					return true;
				}
			}
			if (allowBlock && blockHeld)
			{
				SetState(FighterState.Bloqueo);
				Poser.Anim.Play("Bloqueo", 0.07f);
				return true;
			}
			return false;
		}

		private Vector3 Steer(Vector3 v, Vector3 desired, float dt)
		{
			v.y = 0f;
			float num = data.aceleracion * dt;
			float num2 = Mathf.Max(data.frenado, data.aceleracion) * dt;
			float magnitude = desired.magnitude;
			if (magnitude < 0.0001f)
			{
				return Vector3.MoveTowards(v, Vector3.zero, num2);
			}
			Vector3 vector = desired / magnitude;
			float num3 = Vector3.Dot(v, vector);
			Vector3 vector2 = Vector3.MoveTowards(v - vector * num3, Vector3.zero, num2);
			if (!(num3 < 0f))
			{
				num3 = ((!(num3 < magnitude)) ? Mathf.Max(magnitude, num3 - num2) : Mathf.Min(magnitude, num3 + num));
			}
			else
			{
				float num4 = 0f - num3;
				num3 = ((!(num4 >= num2)) ? Mathf.Min(magnitude, num * (1f - num4 / num2)) : (num3 + num2));
			}
			return vector * num3 + vector2;
		}

		private void NeutralUpdate(in FighterCommand cmd, float dt)
		{
			if (TryStartActions(allowBlock: true))
			{
				return;
			}
			Vector3 move = cmd.move;
			move.y = 0f;
			float num = Mathf.Clamp01(move.magnitude);
			Vector3 forward = Forward;
			Vector3 right = Right;
			float num2 = Vector3.Dot(move, forward);
			float num3 = Vector3.Dot(move, right);
			Vector3 desired = right * (num3 * data.velocidadLateral) + forward * ((num2 >= 0f) ? (num2 * data.velocidadAvance) : (num2 * data.velocidadRetroceso));
			if (State == FighterState.Giro)
			{
				desired *= 0.7f;
			}
			Velocity = Steer(Velocity, desired, dt);
			float num4 = Vector3.Dot(Velocity, forward);
			switch (State)
			{
			case FighterState.Guardia:
				if (recoveryClipUntil > 0f && StateTime >= recoveryClipUntil)
				{
					recoveryClipUntil = 0f;
					Poser.Anim.PlayLocomotion(0.15f);
				}
				if (num > 0.25f)
				{
					if (num2 > 0.55f && Poser.Anim.Has("Arranque"))
					{
						SetState(FighterState.Arranque);
						Poser.Anim.Play("Arranque", 0.08f);
					}
					else
					{
						SetState(FighterState.Locomocion);
						Poser.Anim.PlayLocomotion(0.12f);
					}
				}
				break;
			case FighterState.Arranque:
				if (num < 0.15f)
				{
					ToNeutral(0.12f);
				}
				else if (StateTime >= 0.2f)
				{
					SetState(FighterState.Locomocion);
					Poser.Anim.PlayLocomotion(0.1f);
				}
				break;
			case FighterState.Locomocion:
				if (num < 0.15f)
				{
					if (num4 > data.velocidadAvance * 0.5f && Poser.Anim.Has("Frenado"))
					{
						SetState(FighterState.Frenado);
						Poser.Anim.Play("Frenado", 0.08f);
					}
					else if (Velocity.magnitude < 0.6f)
					{
						SetState(FighterState.Guardia);
					}
				}
				break;
			case FighterState.Frenado:
				if (num > 0.25f)
				{
					SetState(FighterState.Locomocion);
					Poser.Anim.PlayLocomotion(0.1f);
				}
				else if (StateTime >= 0.3f)
				{
					ToNeutral(0.14f);
				}
				break;
			case FighterState.Giro:
				FaceOpponent(dt, data.giroGradosSeg * 2.2f);
				if (StateTime >= 0.1999f || Mathf.Abs(AngleToOpponent()) < 10f)
				{
					ToNeutral(0.1f);
				}
				return;
			}
			float num5 = AngleToOpponent();
			if (Mathf.Abs(num5) > data.anguloGiro && Velocity.magnitude < 1.2f && Poser.Anim.Has("GiroIzq"))
			{
				SetState(FighterState.Giro);
				Poser.Anim.Play((num5 > 0f) ? "GiroDer" : "GiroIzq", 0.06f);
			}
			else
			{
				FaceOpponent(dt, data.giroGradosSeg);
			}
		}

		private void BlockUpdate(in FighterCommand cmd, float dt)
		{
			Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, data.frenado * 1.5f * dt);
			FaceOpponent(dt, data.giroGradosSeg * 0.8f);
			if (((!bufferedDodge && buffered == MoveInput.Ninguno) || !TryStartActions(allowBlock: false)) && !cmd.block && StateTime > 0.05f)
			{
				ToNeutral(0.12f);
			}
		}

		private void StunUpdate(float dt)
		{
			Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, data.frenado * 2f * dt);
			stunTime -= dt;
			if (stunTime <= 0f)
			{
				if (blockHeld && State != FighterState.Rotura)
				{
					SetState(FighterState.Bloqueo);
					Poser.Anim.Play("Bloqueo", 0.1f, 0.12f);
				}
				else
				{
					ToNeutral(0.16f);
				}
			}
		}

		private void ToNeutral(float blend)
		{
			Move = null;
			SetState(FighterState.Guardia);
			Poser.Anim.PlayLocomotion(blend);
		}

		public float AngleToOpponent()
		{
			Vector3 toOpponent = ToOpponent;
			float target = Mathf.Atan2(toOpponent.x, toOpponent.z) * 57.29578f;
			return Mathf.DeltaAngle(Yaw, target);
		}

		private void FaceOpponent(float dt, float degPerSec)
		{
			if (!(Opponent == null))
			{
				float value = AngleToOpponent();
				Yaw += Mathf.Clamp(value, (0f - degPerSec) * dt, degPerSec * dt);
			}
		}

		public void StartMove(MoveData m, bool isChain)
		{
			StartMove(m, isChain, 0f);
		}

		public void StartMove(MoveData m, bool isChain, float startAt)
		{
			if (m == null)
			{
				return;
			}
			if (m.tipo == MoveKind.Esquiva)
			{
				StartDodgeMove(m, lastCommandMove);
				return;
			}
			Energy -= m.costeEnergia;
			Move = m;
			MoveSerial++;
			MoveOutcome = HitOutcome.Ninguno;
			ExtraRecovery = 0f;
			moveActiveFired = false;
			whiffStepLeft = 0f;
			whiffStepDone = 0f;
			diagFallo = null;
			diagHueco = float.MaxValue;
			chained = isChain;
			flankMove = FlankReady;
			counterMove = CounterWindow;
			if (counterMove)
			{
				counterUntil = 0f;
			}
			counterLunge = 0f;
			if (counterMove && !m.IsSuper && Opponent != null && !Opponent.IsDown)
			{
				Vector3 toOpponent = ToOpponent;
				Yaw = Mathf.Atan2(toOpponent.x, toOpponent.z) * 57.29578f;
				float value = DistanceToOpponent - (m.AlcanceContra(Opponent.data) - 0.25f);
				counterLunge = Mathf.Clamp(value, 0f, 0.9f);
			}
			dodgedDuringActive = false;
			dashStarted = false;
			moveStartClock = clock;
			Velocity *= 0.25f;
			if (m.IsSuper)
			{
				SetSuper(0f);
				dashSide = ChooseDashSide(m);
			}
			SetState(FighterState.Ataque);
			float blend = (isChain ? Mathf.Min(0.05f, m.mezclaEntrada) : m.mezclaEntrada);
			Poser.Anim.Play(m.clip, blend, 0f, 1f, loop: false, manual: true);
			float num = Mathf.Clamp(startAt, 0f, Mathf.Max(0f, m.anticipacion - 0.01f));
			if (num > 0f)
			{
				StateTime = num;
			}
			DriveMoveClip();
			MoveStarted?.Invoke(this, m);
		}

		private float ChooseDashSide(MoveData m)
		{
			if (Mathf.Abs(m.desplazamiento.x) < 0.01f)
			{
				return 1f;
			}
			Vector3 right = Right;
			float f = Vector3.Dot(lastCommandMove, right);
			if (Mathf.Abs(f) > 0.3f)
			{
				return Mathf.Sign(f);
			}
			RobotRig robotRig = ((Opponent != null) ? Opponent.Rig : null);
			if (robotRig != null && robotRig.manoL != null && robotRig.manoR != null)
			{
				Vector3 forward = Opponent.Forward;
				Vector3 position = Opponent.Position;
				if (!(Vector3.Dot(((Vector3.Dot(robotRig.manoL.position - position, forward) >= Vector3.Dot(robotRig.manoR.position - position, forward)) ? robotRig.manoL : robotRig.manoR).position - Position, right) >= 0f))
				{
					return 1f;
				}
				return -1f;
			}
			return 1f;
		}

		private void DriveMoveClip()
		{
			if (!(Move == null))
			{
				if (recoveryOnlyClip)
				{
					float num = Mathf.Max(0.01f, Move.Total + ExtraRecovery - recoveryClipFrom);
					Poser.Anim.SetActionTime(Mathf.Clamp01((StateTime - recoveryClipFrom) / num) * Poser.Anim.ActionLength);
				}
				else
				{
					float actionTime = RobotAnimator.WarpMoveTime(Move, StateTime, ExtraRecovery, Move.clipAnticipacion, Move.clipActivo, Poser.Anim.ActionLength);
					Poser.Anim.SetActionTime(actionTime);
				}
			}
		}

		private static float Ease(float x)
		{
			return x * x * (3f - 2f * x);
		}

		private void AttackUpdate(float dt)
		{
			MoveData move = Move;
			float stateTime = StateTime;
			float num = StateTime - dt;
			if (stateTime < move.anticipacion * move.seguimientoHasta)
			{
				FaceOpponent(dt, move.seguimiento);
			}
			Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, data.frenado * dt);
			if (MoveOutcome != HitOutcome.Bloqueo && MoveOutcome != HitOutcome.Impacto)
			{
				float num2 = ((move.tipo == MoveKind.Embestida) ? (move.anticipacion * 0.75f) : 0f);
				float activeEnd = move.ActiveEnd;
				float num3 = Mathf.Max(0.01f, activeEnd - num2);
				float num4 = Mathf.Clamp01((num - num2) / num3);
				float num5 = Mathf.Clamp01((stateTime - num2) / num3);
				float num6 = move.avance + counterLunge;
				float num7 = ((move.tipo == MoveKind.Embestida) ? (num6 * (num5 - num4)) : (num6 * (Ease(num5) - Ease(num4))));
				if (Mathf.Abs(num7) > 0f)
				{
					Position += Forward * num7;
				}
			}
			if (move.IsSuper && move.desplazamiento.sqrMagnitude > 0.0001f && MoveOutcome == HitOutcome.Ninguno && stateTime > move.ActiveStart && num < move.ActiveEnd)
			{
				if (!dashStarted)
				{
					dashStarted = true;
					dashBaseYaw = Yaw;
				}
				if (Opponent != null)
				{
					Vector3 toOpponent = ToOpponent;
					float target = Mathf.Atan2(toOpponent.x, toOpponent.z) * 57.29578f;
					float num8 = Mathf.Clamp(Mathf.DeltaAngle(dashBaseYaw, target), -25f, 25f);
					Yaw = Mathf.MoveTowardsAngle(Yaw, dashBaseYaw + num8, 540f * dt);
				}
				float num9 = Mathf.Max(0.01f, move.activo);
				float x = Mathf.Clamp01((num - move.ActiveStart) / num9);
				float num10 = Ease(Mathf.Clamp01((stateTime - move.ActiveStart) / num9)) - Ease(x);
				Vector3 vector = new Vector3(move.desplazamiento.x * dashSide, 0f, move.desplazamiento.y) * num10;
				Position += Quaternion.Euler(0f, Yaw, 0f) * vector;
				if (Opponent != null && !Opponent.IsDown)
				{
					Vector3 position = Opponent.Position;
					Vector3 vector2 = Position - position;
					vector2.y = 0f;
					float magnitude = vector2.magnitude;
					if (magnitude < 1f)
					{
						Vector3 vector3 = ((magnitude > 0.0001f) ? (vector2 / magnitude) : (-Forward));
						Position = new Vector3(position.x + vector3.x * 1f, Position.y, position.z + vector3.z * 1f);
					}
				}
			}
			if (!moveActiveFired && stateTime >= move.ActiveStart)
			{
				moveActiveFired = true;
				MoveActive?.Invoke(this, move);
			}
			if (num >= move.ActiveEnd && MoveOutcome == HitOutcome.Ninguno)
			{
				Whiff();
			}
			if (whiffStepLeft > 0f)
			{
				float a = Mathf.Min(whiffStepLeft, move.avanceFallo / 0.24f * dt * (1.4f - whiffStepDone / Mathf.Max(0.01f, move.avanceFallo)));
				a = Mathf.Max(a, 0f);
				Position += Forward * a;
				whiffStepLeft -= a;
				whiffStepDone += a;
				if (a <= 0f)
				{
					whiffStepLeft = 0f;
				}
			}
			float num11 = move.Total + ExtraRecovery;
			if (stateTime >= num11)
			{
				Move = null;
				if (!TryStartActions(allowBlock: true))
				{
					ToNeutral(0.16f);
				}
			}
		}

		public void PostTick()
		{
			if (initialized && frozenTicks <= 0 && State == FighterState.Ataque && !(Move == null))
			{
				MoveData move = Move;
				if (MoveOutcome == HitOutcome.Ninguno && StateTime >= move.ActiveEnd - 0.0001f)
				{
					Whiff();
				}
				TryCancel(move);
			}
		}

		private void TryCancel(MoveData m)
		{
			float stateTime = StateTime;
			bool flag = MoveOutcome == HitOutcome.Impacto || MoveOutcome == HitOutcome.Bloqueo;
			if (buffered == MoveInput.Super)
			{
				if (!SuperReady)
				{
					buffered = MoveInput.Ninguno;
				}
				else if ((!m.IsSuper & flag) && stateTime >= m.ActiveEnd - 0.0001f && stateTime <= m.ActiveEnd + data.cancelSuperVentana + 0.0001f)
				{
					MoveData moveData = data.MoveFor(MoveInput.Super);
					if (moveData != null && Energy >= moveData.costeEnergia)
					{
						buffered = MoveInput.Ninguno;
						StartMove(moveData, isChain: true);
						return;
					}
				}
			}
			float num = m.Total + ExtraRecovery - 0.04f;
			if (buffered != MoveInput.Ninguno && buffered != MoveInput.Super && m.enlaces != null && stateTime <= num + 0.0001f)
			{
				for (int i = 0; i < m.enlaces.Length; i++)
				{
					MoveLink moveLink = m.enlaces[i];
					if (!(moveLink.destino == null) && moveLink.entrada == buffered && ((!moveLink.soloSiToca && moveLink.entrada != MoveInput.Pesado) || flag) && (flag || !(stateTime < Mathf.Max(m.ActiveEnd, moveLink.desde) - 0.0001f)) && !(Energy < moveLink.destino.costeEnergia))
					{
						buffered = MoveInput.Ninguno;
						StartMove(moveLink.destino, isChain: true, moveLink.destino.inicioEnlace);
						return;
					}
				}
			}
			if (((bufferedDodge && m.cancelEsquivaDesde >= 0f) & flag) && stateTime >= m.ActiveEnd + m.cancelEsquivaDesde && Energy >= data.costeEsquiva)
			{
				StartDodge(bufferedDodgeDir);
			}
		}

		private void Whiff()
		{
			MoveData move = Move;
			MoveOutcome = HitOutcome.Fallo;
			Stats.whiffs++;
			WhiffReason whiffReason = WhiffReason.FueraDeAlcance;
			if (Opponent != null)
			{
				whiffReason = (dodgedDuringActive ? WhiffReason.Esquivado : ((DistanceToOpponent > move.AlcanceContra(Opponent.data) + 0.05f) ? WhiffReason.FueraDeAlcance : WhiffReason.Ninguno));
				if (whiffReason == WhiffReason.Esquivado)
				{
					Opponent.Stats.dodges++;
					Opponent.OpenCounterWindow();
				}
			}
			if (DiagFallos)
			{
				LastMissDiag = diagFallo ?? "sin barrido activo";
				diagFallo = null;
				diagHueco = float.MaxValue;
			}
			ExtraRecovery = move.recuperacionExtraFallo;
			if (move.avanceFallo > 0f)
			{
				whiffStepLeft = move.avanceFallo;
				whiffStepDone = 0f;
			}
			SwitchRecoveryClip(move.clipFallo, 0.06f);
			MoveWhiffed?.Invoke(this, move, whiffReason);
		}

		private void OpenCounterWindow()
		{
			float num = ((data.ventanaContra > 0f) ? data.ventanaContra : 0.6f);
			counterUntil = clock + num;
			if (State == FighterState.Ataque && Move != null && !Move.IsSuper && MoveOutcome == HitOutcome.Ninguno && clock - moveStartClock <= num)
			{
				counterMove = true;
				counterUntil = 0f;
			}
		}

		private void StartDodge(Vector3 worldDir)
		{
			bufferedDodge = false;
			Vector3 toOpponent = ToOpponent;
			Vector3 rhs = Vector3.Cross(Vector3.up, toOpponent);
			float num = Vector3.Dot(worldDir, rhs);
			float num2 = Vector3.Dot(worldDir, toOpponent);
			MoveData moveData = ((num > 0.3f) ? data.esquivaDer : ((num < -0.3f) ? data.esquivaIzq : ((!(num2 > 0.3f)) ? data.esquivaAtras : data.esquivaIzq)));
			if (!(moveData == null))
			{
				Energy -= data.costeEsquiva;
				StartDodgeMove(moveData, worldDir, payCost: false);
			}
		}

		private void StartDodgeMove(MoveData m, Vector3 worldDir, bool payCost = true)
		{
			if (payCost)
			{
				Energy -= m.costeEnergia;
			}
			bufferedDodge = false;
			Vector3 rhs = Vector3.Cross(Vector3.up, ToOpponent);
			dodgeSign = ((!m.rodear) ? 1f : ((Vector3.Dot(worldDir, rhs) < -0.2f) ? (-1f) : 1f));
			Move = m;
			MoveSerial++;
			MoveOutcome = HitOutcome.Ninguno;
			ExtraRecovery = 0f;
			Velocity = Vector3.zero;
			flankMove = false;
			counterMove = false;
			dodgeTravel = 0f;
			moveActiveFired = false;
			moveStartClock = clock;
			SetState(FighterState.Esquiva);
			string clipName = m.clip;
			if (m.rodear && dodgeSign < 0f)
			{
				string text = LeftClipName(m.clip);
				if (text != null && Poser.Anim.Has(text))
				{
					clipName = text;
				}
			}
			Poser.Anim.Play(clipName, m.mezclaEntrada, 0f, 1f, loop: false, manual: true);
			MoveStarted?.Invoke(this, m);
		}

		private static string LeftClipName(string clip)
		{
			if (string.IsNullOrEmpty(clip))
			{
				return null;
			}
			if (!leftClipNames.TryGetValue(clip, out var value))
			{
				value = clip + "Izq";
				leftClipNames[clip] = value;
			}
			return value;
		}

		private void DodgeUpdate(float dt)
		{
			MoveData move = Move;
			float stateTime = StateTime;
			float num = StateTime - dt;
			float num2 = Mathf.Max(0.01f, move.ActiveEnd);
			float num3 = Ease(Mathf.Clamp01(stateTime / num2)) - Ease(Mathf.Clamp01(num / num2));
			Vector3 position = Position;
			if (num3 > 0f)
			{
				if (move.rodear && Opponent != null)
				{
					Vector3 position2 = Opponent.Position;
					Vector3 vector = Position - position2;
					vector.y = 0f;
					float num4 = Mathf.Max(0.8f, vector.magnitude);
					Vector3 vector2 = (Quaternion.AngleAxis(0f - move.desplazamiento.x * dodgeSign * num3 / num4 * 57.29578f, Vector3.up) * vector).normalized * Mathf.Max(0.9f, num4 - move.desplazamiento.y * num3);
					Position = position2 + vector2;
				}
				else
				{
					Vector3 vector3 = new Vector3(move.desplazamiento.x * dodgeSign, 0f, move.desplazamiento.y) * num3;
					Position += Quaternion.Euler(0f, Yaw, 0f) * vector3;
				}
				Position = Arena.Clamp(Position, data.radioCuerpo);
				Vector3 vector4 = Position - position;
				vector4.y = 0f;
				dodgeTravel += vector4.magnitude;
			}
			FaceOpponent(dt, data.giroGradosSeg * 1.5f);
			if (!moveActiveFired && stateTime >= move.ActiveStart)
			{
				moveActiveFired = true;
				MoveActive?.Invoke(this, move);
			}
			if (stateTime >= move.Total)
			{
				EndDodge(move);
				Move = null;
				if (!TryStartActions(allowBlock: true))
				{
					ToNeutral(0.12f);
				}
			}
			else if (stateTime >= move.ActiveEnd && buffered != MoveInput.Ninguno)
			{
				MoveData moveData = BufferedMove();
				if (moveData != null && moveData.tipo != MoveKind.Esquiva && Energy >= moveData.costeEnergia)
				{
					EndDodge(move);
					buffered = MoveInput.Ninguno;
					StartMove(moveData, isChain: true);
				}
			}
		}

		private void EndDodge(MoveData m)
		{
			if (m != null && m.rodear)
			{
				sideDodgeEnd = clock;
			}
		}

		private Transform ZoneBone(int i)
		{
			HurtboxSpec[] array = ((data != null) ? data.zonas : null);
			if (array == null || i < 0 || i >= array.Length || Rig == null)
			{
				return null;
			}
			if (zoneBones == null || zoneBones.Length != array.Length)
			{
				zoneBones = new Transform[array.Length];
				for (int j = 0; j < array.Length; j++)
				{
					zoneBones[j] = Rig.Bone(array[j].hueso);
				}
			}
			return zoneBones[i];
		}

		public string PoseDiag()
		{
			if (Rig == null || Poser == null)
			{
				return "sin rig";
			}
			Quaternion inv = Quaternion.Inverse(Quaternion.Euler(0f, Yaw, 0f));
			Vector3 vector = inv * (base.transform.position - Position);
			float num = Mathf.DeltaAngle(Yaw, base.transform.eulerAngles.y);
			return B("pelvis", Rig.pelvis) + B("torso", Rig.torso) + B("cabeza", Rig.cabeza) + B("manoR", Rig.manoR) + $"raíz Δ({vector.x:0.00},{vector.y:0.00},{vector.z:0.00}) Δyaw {num:0} clip {Poser.Anim.Current} loco {Poser.Anim.LocoBlend:0.00} pies {Poser.Feet.Weight:0.00}";
			string B(string n, Transform t)
			{
				if (!(t == null))
				{
					return $"{n}({(inv * (t.position - Position)).x:0.00},{(inv * (t.position - Position)).y:0.00},{(inv * (t.position - Position)).z:0.00}) ";
				}
				return "";
			}
		}

		public int ZoneIndexForBone(string bone)
		{
			HurtboxSpec[] array = ((data != null) ? data.zonas : null);
			if (array == null || string.IsNullOrEmpty(bone))
			{
				return -1;
			}
			for (int i = 0; i < array.Length; i++)
			{
				if (string.Equals(array[i].hueso, bone, StringComparison.Ordinal))
				{
					return i;
				}
			}
			return -1;
		}

		private static bool IsKick(MoveData m)
		{
			if (m.entrada == MoveInput.Patada)
			{
				return true;
			}
			string hueso = m.hueso;
			if (hueso != null)
			{
				if (!hueso.StartsWith("Pie", StringComparison.Ordinal) && !hueso.StartsWith("Pierna", StringComparison.Ordinal))
				{
					return hueso.StartsWith("Punta", StringComparison.Ordinal);
				}
				return true;
			}
			return false;
		}

		public bool Probe(Fighter target, out Vector3 point, out string part)
		{
			bool result = ProbeContact(target, out var contact);
			point = contact.point;
			part = contact.part;
			return result;
		}

		public bool ProbeContact(Fighter target, out HitEvent contact)
		{
			contact = default;
			if (Move == null || State != FighterState.Ataque || MoveOutcome != HitOutcome.Ninguno)
			{
				return false;
			}
			Vector3 hitboxCenter = HitboxCenter;
			bool num = StateTime >= Move.ActiveStart && StateTime - lastTickDt < Move.ActiveEnd;
			Vector3 vector = ((prevHitboxSerial == MoveSerial) ? prevHitbox : hitboxCenter);
			prevHitbox = hitboxCenter;
			prevHitboxSerial = MoveSerial;
			if (!num || target == null || target.data == null || frozenTicks > 0)
			{
				return false;
			}
			Vector3 vector2 = target.Position - Position;
			vector2.y = 0f;
			float magnitude = vector2.magnitude;
			float num2 = Move.AlcanceContra(target.data);
			bool isInvulnerable = target.IsInvulnerable;
			if (target.State == FighterState.Esquiva && (isInvulnerable || magnitude <= num2 + 0.4f))
			{
				dodgedDuringActive = true;
			}
			if (isInvulnerable)
			{
				return false;
			}
			HurtboxSpec[] zonas = target.data.zonas;
			if (zonas == null || zonas.Length == 0)
			{
				return false;
			}
			if (!Move.IsSuper && magnitude > num2 + 0.6f)
			{
				return false;
			}
			bool flag = IsKick(Move);
			bool flag2 = BlocksFrom(target);
			Vector3 vector3 = hitboxCenter - vector;
			float sqrMagnitude = vector3.sqrMagnitude;
			Vector3 vector4 = ((sqrMagnitude > 1E-08f) ? (vector3 / Mathf.Sqrt(sqrMagnitude)) : Forward);
			Vector3 torsoAxisPoint = target.TorsoAxisPoint;
			float num3 = float.MaxValue;
			float num4 = float.MinValue;
			int num5 = -1;
			Vector3 point = Vector3.zero;
			for (int i = 0; i < zonas.Length; i++)
			{
				HurtboxSpec hurtboxSpec = zonas[i];
				if (hurtboxSpec.rol == ZoneRole.Pierna && !flag)
				{
					continue;
				}
				Transform transform = target.ZoneBone(i);
				if (transform == null)
				{
					continue;
				}
				Vector3 vector5 = transform.TransformPoint(hurtboxSpec.desde);
				Vector3 vector6 = transform.TransformPoint(hurtboxSpec.hasta);
				float num6 = Move.radio + hurtboxSpec.radio;
				SegmentSegment(vector, hitboxCenter, vector5, vector6, out var c, out var c2);
				if (DiagFallos)
				{
					float num7 = (c - c2).magnitude - num6;
					if (hurtboxSpec.rol != ZoneRole.Brazo && num7 < diagHueco)
					{
						diagHueco = num7;
						Quaternion quaternion = Quaternion.Inverse(Quaternion.Euler(0f, Yaw, 0f));
						Vector3 vector7 = quaternion * (c2 - c);
						Vector3 vector8 = quaternion * (c - Position);
						Vector3 vector9 = Quaternion.Inverse(base.transform.rotation) * (c - base.transform.position);
						diagFallo = $"más cerca: {hurtboxSpec.hueso} a {num7:0.00} m (golpe→zona en local x{vector7.x:0.00} y{vector7.y:0.00} z{vector7.z:0.00}), " + $"golpe en raíz x{vector8.x:0.00} y{vector8.y:0.00} z{vector8.z:0.00} (transform x{vector9.x:0.00} z{vector9.z:0.00}), " + $"desvío al rival {Vector3.SignedAngle(Forward, ToOpponent, Vector3.up):0}°, t {StateTime:0.00}, " + $"clip {Poser.Anim.Current} {Poser.Anim.ActionTime:0.00} mezcla loco {Poser.Anim.LocoBlend:0.00}/{Poser.Anim.ActionLength:0.00}, separación {magnitude:0.00} m" + " | pose propia: " + PoseDiag() + " | pose rival: " + target.PoseDiag();
					}
				}
				if ((c - c2).sqrMagnitude > num6 * num6)
				{
					continue;
				}
				float sMin = ((sqrMagnitude > 1E-08f) ? Mathf.Clamp01(Vector3.Dot(c - vector, vector3) / sqrMagnitude) : 0f);
				float num8 = EntryFraction(vector, vector3, vector5, vector6, num6, sMin);
				Vector3 vector10 = vector + vector3 * num8;
				float num9 = DistToSegment(vector10, vector5, vector6, out var closest);
				Vector3 vector11 = ((num9 > 0.0001f) ? ((vector10 - closest) / num9) : (-vector4));
				Vector3 vector12 = closest + vector11 * hurtboxSpec.radio;
				if (hurtboxSpec.rol == ZoneRole.Brazo)
				{
					float num10 = vector12.x - torsoAxisPoint.x;
					float num11 = vector12.z - torsoAxisPoint.z;
					if (num10 * num10 + num11 * num11 > 0.122499995f && !flag2)
					{
						continue;
					}
				}
				float num12 = num6 - num9;
				if (num8 < num3 - 0.0001f || (Mathf.Abs(num8 - num3) <= 0.0001f && num12 > num4))
				{
					num3 = num8;
					num4 = num12;
					num5 = i;
					point = vector12;
				}
			}
			if (num5 < 0)
			{
				return false;
			}
			sweepFrom = vector;
			sweepTo = hitboxCenter;
			HurtboxSpec hurtboxSpec2 = zonas[num5];
			contact = new HitEvent
			{
				attacker = this,
				defender = target,
				move = Move,
				point = point,
				part = hurtboxSpec2.pieza,
				bone = hurtboxSpec2.hueso,
				zone = num5,
				sweepDir = vector4,
				contactFrac = Mathf.Clamp01(num3),
				attackerBone = Move.hueso
			};
			return true;
		}

		private static float DistToSegment(Vector3 p, Vector3 a, Vector3 b, out Vector3 closest)
		{
			Vector3 vector = b - a;
			float sqrMagnitude = vector.sqrMagnitude;
			float num = ((sqrMagnitude > 1E-08f) ? Mathf.Clamp01(Vector3.Dot(p - a, vector) / sqrMagnitude) : 0f);
			closest = a + vector * num;
			return Vector3.Distance(p, closest);
		}

		private static float EntryFraction(Vector3 from, Vector3 sweep, Vector3 a, Vector3 b, float reach, float sMin)
		{
			if (DistToSegment(from, a, b, out var closest) <= reach)
			{
				return 0f;
			}
			float num = 0f;
			float num2 = sMin;
			for (int i = 0; i < 12; i++)
			{
				float num3 = (num + num2) * 0.5f;
				if (DistToSegment(from + sweep * num3, a, b, out closest) <= reach)
				{
					num2 = num3;
				}
				else
				{
					num = num3;
				}
			}
			return num2;
		}

		public static void SegmentSegment(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out Vector3 c1, out Vector3 c2)
		{
			Vector3 vector = q1 - p1;
			Vector3 vector2 = q2 - p2;
			Vector3 rhs = p1 - p2;
			float num = Vector3.Dot(vector, vector);
			float num2 = Vector3.Dot(vector2, vector2);
			float num3 = Vector3.Dot(vector2, rhs);
			if (num <= 1E-08f && num2 <= 1E-08f)
			{
				c1 = p1;
				c2 = p2;
				return;
			}
			float num4;
			float num5;
			if (num <= 1E-08f)
			{
				num4 = 0f;
				num5 = Mathf.Clamp01(num3 / num2);
			}
			else
			{
				float num6 = Vector3.Dot(vector, rhs);
				if (num2 <= 1E-08f)
				{
					num5 = 0f;
					num4 = Mathf.Clamp01((0f - num6) / num);
				}
				else
				{
					float num7 = Vector3.Dot(vector, vector2);
					float num8 = num * num2 - num7 * num7;
					num4 = ((num8 > 1E-08f) ? Mathf.Clamp01((num7 * num3 - num6 * num2) / num8) : 0f);
					num5 = (num7 * num4 + num3) / num2;
					if (num5 < 0f)
					{
						num5 = 0f;
						num4 = Mathf.Clamp01((0f - num6) / num);
					}
					else if (num5 > 1f)
					{
						num5 = 1f;
						num4 = Mathf.Clamp01((num7 - num6) / num);
					}
				}
			}
			c1 = p1 + vector * num4;
			c2 = p2 + vector2 * num5;
		}

		public HitEvent Resolve(Fighter target, Vector3 point, string part)
		{
			HitEvent contact = new HitEvent
			{
				attacker = this,
				defender = target,
				move = Move,
				point = point,
				part = part,
				zone = -1,
				sweepDir = Forward,
				contactFrac = 1f,
				attackerBone = ((Move != null) ? Move.hueso : null)
			};
			return Resolve(target, in contact);
		}

		public HitEvent Resolve(Fighter target, in HitEvent contact)
		{
			MoveData move = Move;
			HitEvent e = contact;
			e.attacker = this;
			e.defender = target;
			e.move = move;
			Vector3 vector = target.Position - Position;
			vector.y = 0f;
			vector = ((vector.sqrMagnitude > 1E-06f) ? vector.normalized : Forward);
			Vector3 vector2 = e.sweepDir;
			vector2.y = 0f;
			if (Vector3.Dot(vector2, vector) < 0f)
			{
				vector2 = Vector3.zero;
			}
			Vector3 vector3 = vector + Right * (move.barridoLateral * 0.8f) + vector2 * 0.35f;
			vector3.y = 0f;
			e.direction = ((vector3.sqrMagnitude > 1E-06f) ? vector3.normalized : vector);
			e.flank = IsFlankOn(target);
			e.edge = target.Arena.FreeDistance(target.Position, vector, target.data.radioCuerpo) < 0.35f;
			e.counter = target.InStartup;
			e.dodgeCounter = counterMove;
			if (BlocksFrom(target))
			{
				e.outcome = HitOutcome.Bloqueo;
				e.dodgeCounter = false;
				float f = (float)move.danioBloqueo * Mathf.Min(1.35f, e.edge ? (2f * target.data.vulnerabilidadBorde) : 1f);
				e.damage = Mathf.CeilToInt(f);
				BlockContact(target, ref e);
			}
			else
			{
				e.outcome = HitOutcome.Impacto;
				float num = 1f;
				if (e.counter)
				{
					num *= 1.25f;
				}
				if (e.dodgeCounter)
				{
					num *= ((data.multiplicadorContra > 0f) ? data.multiplicadorContra : 1.3f);
				}
				if (e.flank)
				{
					num *= 1.2f;
				}
				if (e.edge)
				{
					num *= target.data.vulnerabilidadBorde;
				}
				num = Mathf.Min(num, 1.35f);
				e.damage = Mathf.RoundToInt((float)move.danio * num);
				e.knockdown = move.derriba || ((e.counter || e.dodgeCounter) && move.derribaEnContra);
			}
			e.knockout = e.outcome == HitOutcome.Impacto && target.Health - (float)e.damage <= 0f;
			return e;
		}

		private bool IsFlankOn(Fighter target)
		{
			if (!FlankReady || target == null)
			{
				return false;
			}
			Vector3 to = Position - target.Position;
			to.y = 0f;
			if (to.sqrMagnitude < 1E-06f)
			{
				return false;
			}
			return Vector3.Angle(target.Forward, to) > 45f;
		}

		private bool BlocksFrom(Fighter target)
		{
			if (Move == null || target == null || !target.IsBlocking || Move.imparable)
			{
				return false;
			}
			Vector3 to = Position - target.Position;
			to.y = 0f;
			if (to.sqrMagnitude < 1E-06f)
			{
				to = -Forward;
			}
			if (Vector3.Angle(target.Forward, to) >= 100f)
			{
				return false;
			}
			return !IsFlankOn(target);
		}

		private void BlockContact(Fighter target, ref HitEvent e)
		{
			HurtboxSpec[] zonas = target.data.zonas;
			Vector3 hitboxCenter = sweepFrom;
			Vector3 vector = sweepTo;
			if ((vector - hitboxCenter).sqrMagnitude < 1E-10f)
			{
				hitboxCenter = HitboxCenter;
				vector = hitboxCenter;
			}
			float best = float.MaxValue;
			int num = -1;
			Vector3 point = e.point;
			if (zonas != null)
			{
				for (int i = 0; i < zonas.Length; i++)
				{
					HurtboxSpec hurtboxSpec = zonas[i];
					if (hurtboxSpec.hueso == null || !hurtboxSpec.hueso.StartsWith("Antebrazo", StringComparison.Ordinal))
					{
						continue;
					}
					Transform transform = target.ZoneBone(i);
					if (!(transform == null))
					{
						SegmentSegment(hitboxCenter, vector, transform.TransformPoint(hurtboxSpec.desde), transform.TransformPoint(hurtboxSpec.hasta), out var c, out var c2);
						float num2 = Vector3.Distance(c, c2);
						if (num2 < best)
						{
							best = num2;
							num = i;
							Vector3 vector2 = ((num2 > 0.0001f) ? ((c - c2) / num2) : (-e.direction));
							point = c2 + vector2 * hurtboxSpec.radio;
						}
					}
				}
			}
			if (num >= 0)
			{
				e.point = point;
				e.bone = zonas[num].hueso;
				e.part = zonas[num].pieza;
				e.zone = num;
				return;
			}
			RobotRig rig = target.Rig;
			if (!(rig == null))
			{
				ForearmCandidate(rig.antebrazoL, rig.manoL, "Antebrazo.L", hitboxCenter, vector, ref best, ref e);
				ForearmCandidate(rig.antebrazoR, rig.manoR, "Antebrazo.R", hitboxCenter, vector, ref best, ref e);
			}
		}

		private static void ForearmCandidate(Transform fore, Transform hand, string bone, Vector3 a, Vector3 b, ref float best, ref HitEvent e)
		{
			if (!(fore == null) && !(hand == null))
			{
				SegmentSegment(a, b, fore.position, hand.position, out var c, out var c2);
				float num = Vector3.Distance(c, c2);
				if (!(num >= best))
				{
					best = num;
					Vector3 vector = ((num > 0.0001f) ? ((c - c2) / num) : (-e.direction));
					e.point = c2 + vector * 0.1f;
					e.bone = bone;
					e.zone = -1;
				}
			}
		}

		public void ConfirmContact(in HitEvent e)
		{
			MoveOutcome = e.outcome;
			if (Move == null || (Move.IsSuper && e.outcome == HitOutcome.Impacto))
			{
				return;
			}
			if (e.outcome == HitOutcome.Impacto)
			{
				Stats.hits++;
				Stats.damageDealt += e.damage;
				if (e.counter || e.dodgeCounter)
				{
					Stats.counters++;
				}
			}
			HoldContactPose(e.contactFrac);
			if (e.outcome == HitOutcome.Bloqueo)
			{
				knockVelocity += -Forward * (Move.empujeBloqueo * 0.6f * 9f);
				ExtraRecovery = Mathf.Max(ExtraRecovery, Move.recuperacionExtraBloqueo);
				SwitchRecoveryClip(Move.clipBloqueado, 0.05f);
			}
		}

		private void SwitchRecoveryClip(string clip, float blend)
		{
			MoveData move = Move;
			if (!(move == null) && !string.IsNullOrEmpty(clip) && !(Poser == null) && Poser.Anim.Has(clip))
			{
				float num = ClipLength(clip);
				float num2 = ClipLength(move.clip);
				float num3 = ((move.clipAnticipacion > 0f) ? move.clipAnticipacion : move.anticipacion);
				float num4 = ((move.clipActivo > 0f) ? move.clipActivo : move.activo);
				if ((num2 > 0f) ? (num > num2 - (num3 + num4) * 0.5f) : (num > move.ActiveEnd + 0.05f))
				{
					recoveryOnlyClip = false;
					Poser.Anim.Play(clip, blend, Poser.Anim.ActionTime, 1f, loop: false, manual: true);
				}
				else
				{
					recoveryOnlyClip = true;
					recoveryClipFrom = StateTime;
					Poser.Anim.Play(clip, blend, 0f, 1f, loop: false, manual: true);
				}
			}
		}

		private void HoldContactPose(float frac)
		{
			if (!(Move == null) && Poser.Anim.Ready)
			{
				float num = (1f - Mathf.Clamp01(frac)) * lastTickDt;
				if (!(num <= 1E-05f))
				{
					float t = Mathf.Max(0f, StateTime - num);
					Poser.Anim.SetActionTime(RobotAnimator.WarpMoveTime(Move, t, ExtraRecovery, Move.clipAnticipacion, Move.clipActivo, Poser.Anim.ActionLength));
					Poser.TickPose(0f);
				}
			}
		}

		public void ReceiveHit(in HitEvent e)
		{
			MoveData move = e.move;
			Health = Mathf.Max(0f, Health - (float)e.damage);
			if (Damage != null)
			{
				Damage.Hit(e.part, e.point, e.direction, (move.pesado ? 0.34f : 0.13f) * ((e.counter || e.dodgeCounter) ? 1.3f : 1f));
			}
			Poser.Kick(e.direction, move.pesado ? 0.55f : 0.25f);
			if (Move != null && Move.armadura && State == FighterState.Ataque && MoveOutcome == HitOutcome.Ninguno && StateTime < Move.ActiveStart + 0.0001f && !move.pesado && Health > 0f)
			{
				pushOverflow = 0f;
				return;
			}
			float num = move.empuje * data.empujeRecibido;
			if (Health <= 0f)
			{
				num = Mathf.Max(num, 0.6f);
			}
			ApplyPush(e.direction, num);
			Move = null;
			buffered = MoveInput.Ninguno;
			counterMove = false;
			whiffStepLeft = 0f;
			if (Health <= 0f)
			{
				SetState(FighterState.KO);
				SnapTo("KO");
				return;
			}
			if (e.knockdown)
			{
				SetState(FighterState.Derribo);
				SnapTo("Derribo");
				return;
			}
			float num2 = 1f;
			if (e.counter)
			{
				num2 *= 1.3f;
			}
			if (e.edge)
			{
				num2 *= data.vulnerabilidadBorde;
			}
			stunTime = move.aturdimiento * Mathf.Min(num2, 1.35f);
			SetState(FighterState.Impacto);
			SnapTo(ReactionClip(in e));
		}

		private string ReactionClip(in HitEvent e)
		{
			MoveData move = e.move;
			if (move.pesado)
			{
				return "ImpactoFuerte";
			}
			string bone = e.bone;
			if (!string.IsNullOrEmpty(bone))
			{
				if (bone.StartsWith("Muslo", StringComparison.Ordinal) || bone.StartsWith("Pierna", StringComparison.Ordinal) || bone.StartsWith("Pie", StringComparison.Ordinal) || bone.StartsWith("Punta", StringComparison.Ordinal))
				{
					if (!Poser.Anim.Has("ImpactoPierna"))
					{
						return "ImpactoCuerpo";
					}
					return "ImpactoPierna";
				}
				if (bone == "Pelvis" || bone == "Cintura")
				{
					return "ImpactoCuerpo";
				}
			}
			if (move.altura == HitHeight.Medio)
			{
				return "ImpactoCuerpo";
			}
			if (!string.IsNullOrEmpty(bone) && bone != "Cabeza" && bone != "Cuello" && bone != "Torso")
			{
				if (bone.EndsWith(".L", StringComparison.Ordinal))
				{
					return "ImpactoAltoIzq";
				}
				if (bone.EndsWith(".R", StringComparison.Ordinal))
				{
					return "ImpactoAltoDer";
				}
			}
			Vector3 vector = base.transform.InverseTransformDirection(e.direction);
			if (vector.x > 0.35f)
			{
				return "ImpactoAltoDer";
			}
			if (vector.x < -0.35f)
			{
				return "ImpactoAltoIzq";
			}
			return "ImpactoAlto";
		}

		private void SnapTo(string clip)
		{
			if (!Poser.Anim.Has(clip))
			{
				clip = "ImpactoAlto";
			}
			Poser.Anim.PlaySnap(clip, 0.01f);
			Poser.TickPose(0.02f);
		}

		public void ReceiveBlock(in HitEvent e)
		{
			MoveData move = e.move;
			Health = Mathf.Max(1f, Health - (float)e.damage);
			Stats.blocks++;
			float num = move.desgasteGuardia * (e.edge ? 1.6f : 1f);
			Energy -= num;
			Poser.Kick(e.direction, 0.08f);
			ApplyPush(e.direction, move.empujeBloqueo * data.empujeRecibido);
			if (Energy <= 0f)
			{
				Energy = 0f;
				stunTime = 0.62f;
				SetState(FighterState.Rotura);
				SnapTo("Rotura");
			}
			else
			{
				stunTime = move.aturdimientoBloqueo * Mathf.Min(1.35f, e.edge ? data.vulnerabilidadBorde : 1f);
				SetState(FighterState.BloqueoImpacto);
				SnapTo("BloqueoImpacto");
			}
		}

		private void ApplyPush(Vector3 dir, float meters)
		{
			dir.y = 0f;
			if (dir.sqrMagnitude < 1E-06f)
			{
				dir = -Forward;
			}
			dir.Normalize();
			float max = Arena.FreeDistance(Position, dir, data.radioCuerpo);
			float num = Mathf.Clamp(meters, 0f, max);
			pushOverflow = Mathf.Max(0f, meters - num);
			knockVelocity = dir * (num * 9f);
		}

		public float TakePushOverflow()
		{
			float result = pushOverflow;
			pushOverflow = 0f;
			return result;
		}

		public void AddPushback(Vector3 dir, float meters)
		{
			dir.y = 0f;
			if (!(dir.sqrMagnitude < 1E-06f) && !(meters <= 0f))
			{
				knockVelocity += dir.normalized * (meters * 9f);
			}
		}

		private void LateUpdate()
		{
			if (!initialized || Poser == null)
			{
				return;
			}
			float num = ((Time.fixedDeltaTime > 0f) ? Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime) : 0f);
			if (frozenTicks > 0 || Time.timeScale <= 0f)
			{
				num = 0f;
			}
			Vector3 position = Vector3.Lerp(prevPosition, Position, num);
			float y = Mathf.LerpAngle(prevYaw, Yaw, num);
			if (shake > 0.0001f)
			{
				position += new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)) * shake;
				shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 0.25f);
				if (frozenTicks == 0)
				{
					shake *= 0.8f;
				}
			}
			base.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, y, 0f));
			float extraTime = num * Time.fixedDeltaTime;
			float num2 = Mathf.Max(0.2f, data.zancadaCiclo);
			Poser.Render(extraTime, num * lastDistance / num2, Time.deltaTime);
		}

		public void AddSuper(float amount)
		{
			if (amount != 0f)
			{
				SetSuper(SuperMeter + amount);
			}
		}

		public void FillSuper()
		{
			SetSuper(SuperMax);
		}

		public void SetSuper(float value)
		{
			bool superReady = SuperReady;
			SuperMeter = Mathf.Clamp(value, 0f, SuperMax);
			SuperChanged?.Invoke(this, SuperMeter);
			if (!superReady && SuperReady)
			{
				SuperFilled?.Invoke(this);
			}
		}

		public void Teleport(Vector3 position, float yaw)
		{
			Position = position;
			Yaw = yaw;
			prevPosition = position;
			prevYaw = yaw;
			Velocity = Vector3.zero;
			knockVelocity = Vector3.zero;
			pushOverflow = 0f;
			base.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
		}

		public void ApplyScriptedDamage(int damage, bool allowKO)
		{
			float a = (allowKO ? 0f : 1f);
			Health = Mathf.Max(Mathf.Min(a, Health), Health - (float)Mathf.Max(0, damage));
		}

		public void EnterSuperSequence(bool asAttacker, string clip)
		{
			ClearTransient();
			Move = null;
			SetState(asAttacker ? FighterState.SuperAtaque : FighterState.SuperVictima);
			if (!(Poser == null))
			{
				Poser.ClearContactLayers();
				Poser.SetFeetIK(on: false);
				Poser.Feet.Enabled = false;
				Poser.Feet.SnapWeight();
				if (!string.IsNullOrEmpty(clip) && Poser.Anim.Has(clip))
				{
					Poser.Anim.PlaySnap(clip, 0f, manual: true);
				}
				else if (!asAttacker && Poser.Anim.Has("ImpactoFuerte"))
				{
					Poser.Anim.PlaySnap("ImpactoFuerte", 0f, manual: true);
				}
				else if (asAttacker && Poser.Anim.Has("Guardia"))
				{
					Poser.Anim.PlaySnap("Guardia", 0f, manual: true);
				}
				Poser.Anim.SetActionTime(0f);
				Poser.ResetPose();
			}
		}

		public void SetSequenceRoot(Vector3 position, float yaw)
		{
			prevPosition = Position;
			prevYaw = Yaw;
			Position = position;
			Yaw = yaw;
		}

		public void SetSequenceTime(float t)
		{
			seqTimePrev = seqTime;
			seqTime = t;
			if (Poser != null)
			{
				Poser.Anim.SetActionTime(t);
			}
		}

		public void HoldSequence()
		{
			prevPosition = Position;
			prevYaw = Yaw;
			seqTimePrev = seqTime;
		}

		public void SequencePose(float dt)
		{
			if (initialized && !(Poser == null))
			{
				base.transform.SetPositionAndRotation(Position, Quaternion.Euler(0f, Yaw, 0f));
				Poser.TickPose(dt);
			}
		}

		public void ExitSuperSequence(bool knockedDown, bool ko)
		{
			bool flag = State == FighterState.SuperAtaque;
			ClearTransient();
			Move = null;
			MoveOutcome = HitOutcome.Ninguno;
			Ground();
			if (Poser != null)
			{
				Poser.ClearContactLayers();
				Poser.ResetSuperVisuals();
				Poser.ResetSprings();
			}
			if (Poser == null)
			{
				SetState((ko || Health <= 0f) ? FighterState.KO : ((!knockedDown) ? FighterState.Guardia : FighterState.Derribo));
				return;
			}
			if (ko || Health <= 0f)
			{
				SetState(FighterState.KO);
				if (!knockedDown || !TumbadoTrasSuper)
				{
					Poser.Anim.Play("KO", 0.3f);
				}
				return;
			}
			if (knockedDown)
			{
				SetState(FighterState.Derribo);
				StateTime = 0.59999996f;
				if (Poser.Anim.Has("LevantadaEspalda"))
				{
					levantadaContinua = true;
					levantadaLen = 0.75000006f;
					Poser.Anim.Play("LevantadaEspalda", 0.2f);
				}
				else
				{
					float num = ClipLength("Derribo");
					Poser.Anim.Play("Derribo", 0.45f, (num > 0f) ? num : 1.05f);
				}
				return;
			}
			SetState(FighterState.Guardia);
			Poser.SetFeetIK(on: true);
			Poser.Feet.Enabled = true;
			Poser.ResetPose();
			string text = ((flag && data.super != null) ? data.super.clipRecuperacion : null);
			if (!string.IsNullOrEmpty(text) && Poser.Anim.Has(text))
			{
				Poser.Anim.Play(text, 0.12f);
				recoveryClipUntil = Mathf.Max(0.05f, ClipLength(text) - 0.15f);
			}
			else
			{
				Poser.Anim.PlayLocomotion(0.2f);
			}
		}

		public void AbortSuperSequence()
		{
			ClearTransient();
			Move = null;
			MoveOutcome = HitOutcome.Ninguno;
			Ground();
			if (!(Poser == null))
			{
				Poser.ClearContactLayers();
				Poser.ResetSuperVisuals();
				SetState((Health > 0f) ? FighterState.Guardia : FighterState.KO);
				Poser.SetFeetIK(State != FighterState.KO);
				if (State == FighterState.KO)
				{
					Poser.Anim.Play("KO", 0f, ClipLength("KO"));
				}
				else
				{
					Poser.Anim.PlayLocomotion(0f);
				}
				Poser.TickPose(0.02f);
				Poser.ResetPose();
			}
		}

		private void ClearTransient()
		{
			Velocity = Vector3.zero;
			knockVelocity = Vector3.zero;
			pushOverflow = 0f;
			frozenTicks = 0;
			shake = 0f;
			stunTime = 0f;
			whiffStepLeft = 0f;
			counterMove = false;
			counterUntil = 0f;
			dashStarted = false;
			ClearBuffer();
			seqTime = (seqTimePrev = 0f);
		}

		private void Ground()
		{
			Vector3 position = Position;
			position.y = 0f;
			Position = ((data != null) ? Arena.Clamp(position, data.radioCuerpo) : position);
			prevPosition = Position;
			prevYaw = Yaw;
			base.transform.SetPositionAndRotation(Position, Quaternion.Euler(0f, Yaw, 0f));
		}

		private float ClipLength(string clip)
		{
			AnimationClip animationClip = ((data != null) ? data.Clip(clip) : null);
			if (!(animationClip != null))
			{
				return 0f;
			}
			return animationClip.length;
		}
	}
}
