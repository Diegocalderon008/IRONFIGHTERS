using System.Text;
using UnityEngine;

namespace TurnoDeNoche
{
	public sealed class Drill
	{
		private const float Duracion = 60f;

		private static readonly string[] Names = new string[3] { "Bloquear", "Esquivar", "Castigar" };

		private readonly TrainingDirector owner;

		private readonly MatchSetup m;

		private readonly CombatDirector director;

		private bool subscribed;

		private int step;

		private int count;

		private float time;

		private float wait;

		private float stuck;

		private bool attacking;

		private int pendingAttack;

		private float punishWindowUntil;

		private string result;

		private float endedAt = -100f;

		private readonly int[] goal = new int[3] { 3, 2, 3 };

		public bool Running { get; private set; }

		public int Step => step;

		public bool Visible
		{
			get
			{
				if (!Running)
				{
					if (result != null)
					{
						return Time.time - endedAt < 3.5f;
					}
					return false;
				}
				return true;
			}
		}

		public int Version => ((step * 16 + count) * 128 + Mathf.CeilToInt(Mathf.Max(0f, 60f - time))) * 2 + ((result != null) ? 1 : 0);

		public Drill(TrainingDirector owner, MatchSetup m)
		{
			this.owner = owner;
			this.m = m;
			director = m.Director;
			if (director != null)
			{
				director.HitResolved += OnHit;
				director.Whiffed += OnWhiff;
				subscribed = true;
			}
		}

		internal void Dispose()
		{
			if (subscribed)
			{
				subscribed = false;
				if ((object)director != null)
				{
					director.HitResolved -= OnHit;
					director.Whiffed -= OnWhiff;
				}
			}
		}

		public void Begin()
		{
			Running = true;
			step = 0;
			count = 0;
			time = 0f;
			wait = 1.2f;
			stuck = 0f;
			attacking = false;
			pendingAttack = 0;
			punishWindowUntil = 0f;
			result = null;
			m.Hud.Announce("EJERCICIO", "UN MINUTO · BLOQUEAR · ESQUIVAR · CASTIGAR", UIKit.Cyan, 1.8f, band: true);
			AudioHub.I.Play2D("UI_Ronda", 0.9f);
		}

		public void Stop(bool success)
		{
			if (Running)
			{
				Running = false;
				endedAt = Time.time;
				if (success)
				{
					result = $"¡Superado en {time:0.0} s!";
					SettingsStore.Data.ejercicioCompletado = true;
					SettingsStore.Save();
					m.Hud.Announce("¡SUPERADO!", $"{time:0.0} SEGUNDOS", UIKit.Good, 2.5f, band: true);
					AudioHub.I.Play2D("UI_Victoria", 0.9f);
				}
				owner.DrillFinished();
				m.Hud.SetHints(null);
			}
		}

		private static MoveData HeavyMove(RobotData d)
		{
			if (d == null)
			{
				return null;
			}
			MoveData tecnica = d.tecnica;
			if (tecnica != null && !tecnica.IsDodge && !tecnica.IsSuper)
			{
				return tecnica;
			}
			if (!(d.pesado != null))
			{
				return d.ligero;
			}
			return d.pesado;
		}

		private void OnHit(HitEvent e)
		{
			if (!Running || e.attacker == null || e.defender == null || (e.super && e.superIndex > 0))
			{
				return;
			}
			Fighter fighter = m.Fighters[0];
			if (step == 0)
			{
				if (e.outcome == HitOutcome.Bloqueo && e.defender == fighter)
				{
					Progress();
				}
			}
			else if (step == 2)
			{
				if (e.defender == fighter && e.outcome == HitOutcome.Bloqueo)
				{
					punishWindowUntil = Time.time + 1.2f;
				}
				else if (e.attacker == fighter && e.outcome == HitOutcome.Impacto && (e.dodgeCounter || Time.time <= punishWindowUntil))
				{
					punishWindowUntil = 0f;
					Progress();
				}
			}
		}

		private void OnWhiff(Fighter f, MoveData mv, WhiffReason reason)
		{
			if (!Running || f == null || f == m.Fighters[0])
			{
				return;
			}
			switch (reason)
			{
			case WhiffReason.FueraDeAlcance:
				if (!m.Fighters[0].IsDodging)
				{
					return;
				}
				break;
			default:
				return;
			case WhiffReason.Esquivado:
				break;
			}
			if (step == 1)
			{
				Progress();
			}
			else if (step == 2)
			{
				punishWindowUntil = Time.time + 1.2f;
			}
		}

		private void Progress()
		{
			count++;
			AudioHub.I.Play2D("UI_Aceptar", 0.9f, 1f + (float)count * 0.06f);
			if (count >= goal[step])
			{
				step++;
				count = 0;
				wait = 1.4f;
				punishWindowUntil = 0f;
				if (step >= goal.Length)
				{
					Stop(success: true);
				}
				else if (step == 1)
				{
					MoveData moveData = HeavyMove(m.Fighters[1].data);
					string text = ((moveData != null && !string.IsNullOrEmpty(moveData.nombre)) ? moveData.nombre.ToUpperInvariant() : "EL GOLPE PESADO");
					m.Hud.Announce("ESQUIVA", text + ": SAL HACIA UN LADO", UIKit.Cyan, 1.6f);
				}
				else
				{
					m.Hud.Announce("CASTIGA", "BLOQUEA O ESQUIVA Y GOLPEA MIENTRAS SE RECUPERA", UIKit.Cyan, 1.6f);
				}
			}
		}

		public void Tick(float dt)
		{
			if (Running)
			{
				time += dt;
				if (time >= 60f)
				{
					Running = false;
					endedAt = Time.time;
					result = $"Tiempo agotado en el paso {step + 1}. Inténtalo otra vez desde la pausa.";
					m.Hud.Announce("TIEMPO", "VUELVE A INTENTARLO", UIKit.Danger, 2f, band: true);
					owner.DrillFinished();
					m.Hud.SetHints(null);
				}
			}
		}

		public FighterCommand ReadDummy(Fighter self, float dt)
		{
			FighterCommand fighterCommand = default;
			if (!Running)
			{
				return fighterCommand;
			}
			Fighter opponent = self.Opponent;
			if (opponent == null)
			{
				return fighterCommand;
			}
			if (self.InSuperSequence || opponent.InSuperSequence)
			{
				attacking = false;
				return fighterCommand;
			}
			MoveData moveData = ((step == 1) ? HeavyMove(self.data) : ((pendingAttack % 2 == 0) ? self.data.ligero : self.data.pesado));
			if (moveData == null)
			{
				moveData = self.data.ligero;
			}
			float distanceToOpponent = self.DistanceToOpponent;
			float num = ((moveData != null) ? moveData.AlcanceContra(opponent.data) : 1.6f);
			float num2 = Mathf.Max(1f, self.data.radioCuerpo + opponent.data.radioCuerpo) + 0.06f;
			float num3 = Mathf.Max(num - 0.15f, num2);
			if (self.IsAttacking)
			{
				attacking = true;
				return fighterCommand;
			}
			if (attacking)
			{
				attacking = false;
				pendingAttack++;
				wait = ((step == 1) ? 1.9f : 1.5f);
				stuck = 0f;
			}
			if (!self.CanAct)
			{
				return fighterCommand;
			}
			bool flag = distanceToOpponent <= num - 0.04f || distanceToOpponent <= num2 + 0.08f;
			if (distanceToOpponent > num3 + 0.1f && !flag)
			{
				fighterCommand.move = self.ToOpponent;
				stuck += dt;
				if (stuck < 2f)
				{
					return fighterCommand;
				}
			}
			else
			{
				stuck = 0f;
				if (distanceToOpponent < num3 - 0.6f)
				{
					fighterCommand.move = -self.ToOpponent * 0.6f;
				}
			}
			wait -= dt;
			if (wait <= 0f && moveData != null && !opponent.IsDown && self.Energy >= moveData.costeEnergia)
			{
				switch (moveData.entrada)
				{
				case MoveInput.Tecnica:
					fighterCommand.tecnica = true;
					break;
				case MoveInput.Pesado:
					fighterCommand.pesado = true;
					break;
				case MoveInput.Patada:
					fighterCommand.patada = true;
					break;
				default:
					fighterCommand.ligero = true;
					break;
				}
			}
			return fighterCommand;
		}

		public void PanelText(StringBuilder sb)
		{
			sb.Append("<b>EJERCICIO · ").Append(Mathf.CeilToInt(Mathf.Max(0f, 60f - time))).Append(" s</b>\n");
			for (int i = 0; i < Names.Length; i++)
			{
				string value = ((i < step) ? "<color=#99DB61>OK</color>" : ((i == step) ? "<color=#E69A2A>>></color>" : "  "));
				sb.Append(value).Append(' ').Append(Names[i]);
				if (i == step)
				{
					sb.Append(' ').Append(count).Append('/')
						.Append(goal[i]);
				}
				sb.Append((i < Names.Length - 1) ? "   " : "\n");
			}
			if (step == 1)
			{
				MoveData moveData = HeavyMove(m.Fighters[1].data);
				if (moveData != null)
				{
					sb.Append("<color=#9A968C>Golpe a esquivar: ").Append(moveData.nombre).Append("</color>\n");
				}
			}
			if (result != null)
			{
				sb.Append(result);
			}
		}

		public string Hint()
		{
			switch (step)
			{
			case 0:
				return "Mantén " + owner.KeyBlock + " de frente al rival: el antebrazo absorbe el golpe.";
			case 1:
			{
				MoveData moveData = HeavyMove(m.Fighters[1].data);
				string text = ((moveData != null && !string.IsNullOrEmpty(moveData.nombre)) ? moveData.nombre.ToLowerInvariant() : "golpe pesado");
				return "Cuando cargue el " + text + ", pulsa " + owner.KeyDodge + " + izquierda o derecha para salir de lado.";
			}
			default:
				return "Tras bloquear o esquivar, golpea con " + owner.KeyLight + " o " + owner.KeyHeavy + " mientras se recupera (tras esquivar: ¡CONTRA!).";
			}
		}
	}
}
