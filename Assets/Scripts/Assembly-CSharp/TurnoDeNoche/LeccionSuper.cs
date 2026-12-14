using System.Text;

namespace TurnoDeNoche
{
	public sealed class LeccionSuper
	{
		private enum Paso
		{
			Explicar = 0,
			Lanzado = 1,
			Fallado = 2,
			Conseguido = 3
		}

		private readonly TrainingDirector owner;

		private readonly MatchSetup m;

		private readonly CombatDirector director;

		private bool subscribed;

		private Paso paso;

		private float timer;

		private string motivo;

		private bool announcePending;

		public bool Active { get; private set; }

		public bool Holding
		{
			get
			{
				if (Active)
				{
					return paso != Paso.Conseguido;
				}
				return false;
			}
		}

		public int Version { get; private set; }

		public LeccionSuper(TrainingDirector owner, MatchSetup m)
		{
			this.owner = owner;
			this.m = m;
			director = m.Director;
			if (director != null)
			{
				director.SuperStarted += OnSuperStarted;
				director.SuperSequenceStarted += OnSequence;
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
					director.SuperStarted -= OnSuperStarted;
					director.SuperSequenceStarted -= OnSequence;
					director.HitResolved -= OnHit;
					director.Whiffed -= OnWhiff;
				}
			}
		}

		public void Begin()
		{
			Active = true;
			paso = Paso.Explicar;
			timer = 0f;
			motivo = null;
			announcePending = false;
			Version++;
			m.Hud.Announce("LECCIÓN DE SÚPER", "LA BARRA ESTÁ LLENA: ACÉRCATE Y PULSA " + owner.KeySuper, UIKit.Ochre, 2.2f, band: true);
			AudioHub.I.Play2D("UI_Ronda", 0.8f);
		}

		public void Cancel()
		{
			if (Active)
			{
				Active = false;
				announcePending = false;
				Version++;
			}
		}

		private void SetPaso(Paso p)
		{
			paso = p;
			timer = 0f;
			Version++;
		}

		public void Tick(float dt)
		{
			if (!Active)
			{
				return;
			}
			timer += dt;
			Fighter fighter = m.Fighters[0];
			bool flag = director != null && director.SuperSequenceActive;
			bool flag2 = fighter.IsAttacking && fighter.Move != null && fighter.Move.IsSuper;
			switch (paso)
			{
			case Paso.Explicar:
			case Paso.Fallado:
				if (flag2)
				{
					SetPaso(Paso.Lanzado);
				}
				else if (paso == Paso.Fallado && fighter.HasSuper && !fighter.SuperReady && timer > 0.6f)
				{
					fighter.FillSuper();
				}
				break;
			case Paso.Lanzado:
				if (fighter.InSuperSequence || (flag && director.SuperAttacker == fighter))
				{
					Success();
				}
				else if (!flag && !flag2 && timer > 0.25f)
				{
					Fail("No llegó a conectar: acércate un poco más.");
				}
				break;
			case Paso.Conseguido:
				if (announcePending && !flag && !fighter.InSuperSequence)
				{
					announcePending = false;
					timer = 0f;
					m.Hud.Announce("¡SÚPER CONECTADO!", "LECCIÓN COMPLETADA", UIKit.Good, 2.4f, band: true);
					AudioHub.I.Play2D("UI_Victoria", 0.8f);
				}
				else if (!announcePending && timer > 4.5f)
				{
					Cancel();
				}
				break;
			}
		}

		private void OnSuperStarted(Fighter f, SuperData sd)
		{
			if (Active && !(f == null) && !(f != m.Fighters[0]) && paso != Paso.Conseguido)
			{
				SetPaso(Paso.Lanzado);
			}
		}

		private void OnSequence(Fighter atk, Fighter vic, SuperData sd)
		{
			if (Active && atk != null && atk == m.Fighters[0])
			{
				Success();
			}
		}

		private void OnHit(HitEvent e)
		{
			if (Active && !(e.attacker == null) && !(e.attacker != m.Fighters[0]) && !(e.move == null))
			{
				if (e.super || (e.move.IsSuper && e.outcome == HitOutcome.Impacto))
				{
					Success();
				}
				else if (e.move.IsSuper && e.outcome == HitOutcome.Bloqueo)
				{
					Fail("Lo ha bloqueado: lánzalo cuando el rival no esté en guardia.");
				}
			}
		}

		private void OnWhiff(Fighter f, MoveData mv, WhiffReason reason)
		{
			if (Active && !(f == null) && !(f != m.Fighters[0]) && !(mv == null) && mv.IsSuper && paso != Paso.Conseguido)
			{
				Fail((reason == WhiffReason.FueraDeAlcance) ? "Demasiado lejos: acércate un poco más antes de pulsar." : "No conectó: lánzalo de cerca, cuando el rival no pueda apartarse.");
			}
		}

		private void Fail(string why)
		{
			if (paso != Paso.Conseguido)
			{
				motivo = why;
				SetPaso(Paso.Fallado);
			}
		}

		private void Success()
		{
			if (paso != Paso.Conseguido)
			{
				SetPaso(Paso.Conseguido);
				announcePending = true;
				SettingsStore.Data.leccionSuperVista = true;
				SettingsStore.Save();
			}
		}

		public void Text(StringBuilder sb)
		{
			Fighter fighter = m.Fighters[0];
			SuperData superData = ((fighter.data != null) ? fighter.data.super : null);
			string keySuper = owner.KeySuper;
			sb.Append("<b>LECCIÓN · SÚPER</b>\n");
			if (superData != null && !string.IsNullOrEmpty(superData.nombre))
			{
				sb.Append("Tu súper: <color=#E69A2A>").Append(superData.nombre.ToUpperInvariant()).Append("</color>\n");
				if (!string.IsNullOrEmpty(superData.resumen))
				{
					sb.Append("<color=#9A968C>").Append(superData.resumen).Append("</color>\n");
				}
			}
			sb.Append('\n');
			sb.Append("Llena la barra de súper peleando. Cuando esté lista pulsa <color=#E69A2A>").Append(keySuper).Append("</color>.\n");
			sb.Append("La barra, bajo tu vida, sube al golpear, recibir, bloquear y esquivar; al usar el súper se gasta entera.\n");
			sb.Append("El rival lo ve venir: puede esquivarlo o bloquearlo. Úsalo de cerca o para castigar una recuperación.\n\n");
			switch (paso)
			{
			case Paso.Explicar:
				sb.Append("<color=#66CCE0>» La barra está llena: acércate al muñeco y pulsa ").Append(keySuper).Append(".</color>");
				break;
			case Paso.Lanzado:
				sb.Append("<color=#66CCE0>» ¡Allá va!</color>");
				break;
			case Paso.Fallado:
				sb.Append("<color=#E0482A>» ").Append(motivo ?? "No conectó.").Append("</color>\n");
				sb.Append("<color=#66CCE0>La barra vuelve a llenarse: inténtalo otra vez con ").Append(keySuper).Append(".</color>");
				break;
			default:
				sb.Append("<color=#99DB61>» ¡Súper conectado! Lección completada.</color>");
				break;
			}
		}
	}
}
