using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class TrainingDirector : MonoBehaviour
	{
		private sealed class DummySource : ICommandSource
		{
			public TrainingDirector owner;

			public AIBrain brain;

			public void ResetSource()
			{
				brain?.ResetSource();
			}

			public FighterCommand Read(Fighter self, float dt)
			{
				if (owner.Dummy == TrainingDummy.EnCombate && !owner.LeccionActiva)
				{
					return brain.Read(self, dt);
				}
				if (self.InSuperSequence || (self.Opponent != null && self.Opponent.InSuperSequence))
				{
					return default;
				}
				if (owner.lesson != null && owner.lesson.Holding)
				{
					return default;
				}
				return owner.Dummy switch
				{
					TrainingDummy.EnGuardia => new FighterCommand
					{
						block = true
					}, 
					TrainingDummy.EnCombate => brain.Read(self, dt), 
					TrainingDummy.Ejercicio => owner.drill.ReadDummy(self, dt), 
					_ => default, 
				};
			}
		}

		private enum PanelMode
		{
			Ninguno = 0,
			Normal = 1,
			Ejercicio = 2,
			Leccion = 3
		}

		public const float RecargaSuper = 1f;

		private static readonly Vector2 PanelNormal = new Vector2(470f, 150f);

		private static readonly Vector2 PosNormal = new Vector2(24f, 14f);

		private static readonly Vector2 PanelLeccion = new Vector2(420f, 540f);

		private static readonly Vector2 PosLeccion = new Vector2(28f, -322f);

		private MatchSetup m;

		private DummySource dummy;

		internal Drill drill;

		internal LeccionSuper lesson;

		private Text panelText;

		private RectTransform panel;

		private readonly float[] lastHurt = new float[2];

		private readonly float[] lastHealth = new float[2];

		private readonly StringBuilder sb = new StringBuilder(768);

		private bool fillPending = true;

		private float superEmptySince = -1f;

		private MoveData lastPlayerMove;

		private PanelMode shownMode;

		private int shownVersion = int.MinValue;

		private int shownHints = int.MinValue;

		private float panelCooldown;

		private TrainingDummy cDummy;

		private int cState = -1;

		private int cDist = -1;

		private int cEnergy = -1;

		private int cSuper = -1;

		private int cLabels = -1;

		private bool cReady;

		private bool cInf;

		private MoveData cMove;

		private string scheme;

		private bool wasPaused;

		private int labelVersion;

		internal string KeySuper = "O";

		internal string KeyBlock = "Mayús izq.";

		internal string KeyDodge = "Espacio";

		internal string KeyLight = "J";

		internal string KeyHeavy = "K";

		private string keyReset = "R";

		private string keyZones = "F2";

		private string keyPause = "Esc";

		public TrainingDummy Dummy { get; private set; } = TrainingDummy.EnGuardia;

		public bool SuperInfinito { get; set; } = true;

		public bool LeccionActiva
		{
			get
			{
				if (lesson != null)
				{
					return lesson.Active;
				}
				return false;
			}
		}

		public void StartSuperLesson()
		{
			if (!(m == null) && !(m.Director == null))
			{
				if (drill.Running)
				{
					drill.Stop(success: false);
				}
				if (Dummy == TrainingDummy.Ejercicio)
				{
					Dummy = TrainingDummy.EnGuardia;
				}
				m.Director.AbortSuper();
				m.Director.ResetPositions();
				Fighter[] fighters = m.Fighters;
				for (int i = 0; i < fighters.Length; i++)
				{
					fighters[i].RestoreHealth();
				}
				dummy.ResetSource();
				ResetHurtTracking();
				RefreshLabels();
				m.Fighters[0].FillSuper();
				superEmptySince = -1f;
				lesson.Begin();
			}
		}

		public static string DummyName(TrainingDummy d)
		{
			return d switch
			{
				TrainingDummy.Quieto => "Quieto", 
				TrainingDummy.EnGuardia => "En guardia", 
				TrainingDummy.EnCombate => "Peleando", 
				_ => "Ejercicio", 
			};
		}

		public void Init(MatchSetup setup)
		{
			m = setup;
			Dummy = ((Session.Dummy == TrainingDummy.Ejercicio) ? TrainingDummy.EnGuardia : Session.Dummy);
			dummy = new DummySource
			{
				owner = this,
				brain = new AIBrain(Session.Difficulty, Session.Seed + Environment.TickCount % 1000)
			};
			lesson = new LeccionSuper(this, m);
			m.Director.SetSource(1, dummy);
			drill = new Drill(this, m);
			panel = UIKit.Plate(m.Hud.Canvas.transform, "Entrenamiento", Vector2.zero, Vector2.zero, PosNormal, PanelNormal, new Color(0.05f, 0.055f, 0.06f, 0.78f), UIKit.Cyan);
			panelText = UIKit.Txt(panel, "Texto", "", 20, UIKit.Ink, TextAnchor.UpperLeft);
			panelText.lineSpacing = 1.05f;
			UIKit.Fit(panelText, 15);
			SetPanelLayout(leccion: false);
			RefreshLabels();
			if (Session.StartDrill)
			{
				Session.StartDrill = false;
				StartDrill();
			}
		}

		private void OnDestroy()
		{
			drill?.Dispose();
			lesson?.Dispose();
		}

		public void CycleDummy(int dir)
		{
			if (drill.Running)
			{
				drill.Stop(success: false);
			}
			lesson.Cancel();
			int num = 3;
			Dummy = (TrainingDummy)(((int)Dummy % num + dir % num + num) % num);
			Session.Dummy = Dummy;
			dummy.ResetSource();
		}

		public void ResetNow()
		{
			if (!(m == null) && !(m.Director == null))
			{
				m.Director.AbortSuper();
				m.Director.ResetPositions();
				Fighter[] fighters = m.Fighters;
				for (int i = 0; i < fighters.Length; i++)
				{
					fighters[i].RestoreHealth();
				}
				dummy.ResetSource();
				if (drill.Running)
				{
					drill.Stop(success: false);
				}
				ResetHurtTracking();
				if (SuperInfinito || lesson.Active)
				{
					m.Fighters[0].FillSuper();
					superEmptySince = -1f;
				}
				AudioHub.I.Play2D("UI_Volver", 0.6f, 1.2f);
			}
		}

		public void StartDrill()
		{
			if (!(m == null) && !(m.Director == null))
			{
				lesson.Cancel();
				m.Director.AbortSuper();
				m.Director.ResetPositions();
				Fighter[] fighters = m.Fighters;
				for (int i = 0; i < fighters.Length; i++)
				{
					fighters[i].RestoreHealth();
				}
				ResetHurtTracking();
				Dummy = TrainingDummy.Ejercicio;
				drill.Begin();
			}
		}

		internal void DrillFinished()
		{
			Dummy = TrainingDummy.EnGuardia;
		}

		private void ResetHurtTracking()
		{
			for (int i = 0; i < 2; i++)
			{
				lastHealth[i] = ((m.Fighters[i] != null) ? m.Fighters[i].Health : 0f);
				lastHurt[i] = -10f;
			}
		}

		private void Update()
		{
			if (m == null || m.Director == null || m.Fighters[0] == null || m.Fighters[1] == null)
			{
				return;
			}
			InputHub i = InputHub.I;
			if (m.Pause != null && m.Pause.IsOpen)
			{
				wasPaused = true;
				return;
			}
			if (wasPaused)
			{
				wasPaused = false;
				if (dummy != null && dummy.brain.Difficulty != Session.Difficulty)
				{
					dummy.brain = new AIBrain(Session.Difficulty, Session.Seed + Environment.TickCount % 1000);
					dummy.brain.ResetSource();
				}
				RefreshLabels();
			}
			string a = i.SchemeFor(0);
			if (!string.Equals(a, scheme))
			{
				scheme = a;
				RefreshLabels();
			}
			if (i.WasPressed(0, "Reiniciar"))
			{
				ResetNow();
			}
			if (i.WasPressed(0, "Zonas"))
			{
				m.Zones.Visible = !m.Zones.Visible;
			}
			Fighter fighter = m.Fighters[0];
			if (fillPending && m.Director.Phase == RoundPhase.Combate)
			{
				fillPending = false;
				fighter.FillSuper();
			}
			bool flag = m.Director.SuperSequenceActive || fighter.InSuperSequence || m.Fighters[1].InSuperSequence;
			for (int j = 0; j < 2; j++)
			{
				Fighter fighter2 = m.Fighters[j];
				if (fighter2.Health < lastHealth[j] - 0.01f)
				{
					lastHurt[j] = Time.time;
				}
				lastHealth[j] = fighter2.Health;
				if (!flag)
				{
					if (Time.time - lastHurt[j] > 2.2f && fighter2.Health < (float)fighter2.MaxHealth && !fighter2.IsDown && !drill.Running)
					{
						fighter2.RestoreHealth();
					}
					if (fighter2.IsKO && Time.time - lastHurt[j] > 2.5f)
					{
						ResetNow();
						break;
					}
				}
			}
			UpdateSuperRefill(fighter, flag);
			if (fighter.Move != null && !fighter.Move.IsDodge)
			{
				lastPlayerMove = fighter.Move;
			}
			lesson.Tick(Time.deltaTime);
			drill.Tick(Time.deltaTime);
			UpdatePanel();
		}

		private void UpdateSuperRefill(Fighter p, bool seq)
		{
			if (!SuperInfinito || !p.HasSuper || p.SuperReady)
			{
				superEmptySince = -1f;
				return;
			}
			if (superEmptySince < 0f)
			{
				superEmptySince = Time.time;
			}
			if (!seq && (!p.IsAttacking || !(p.Move != null) || !p.Move.IsSuper) && Time.time - superEmptySince >= 1f)
			{
				p.FillSuper();
				superEmptySince = -1f;
			}
		}

		private void RefreshLabels()
		{
			InputHub i = InputHub.I;
			bool flag = i.SchemeFor(0) == "Mando";
			KeySuper = Label(i, "Super", flag ? "RT" : "O");
			KeyBlock = Label(i, "Bloqueo", flag ? "RB" : "Mayús izq.");
			KeyDodge = Label(i, "Esquiva", flag ? "LB" : "Espacio");
			KeyLight = Label(i, "Ligero", flag ? "X" : "J");
			KeyHeavy = Label(i, "Pesado", flag ? "Y" : "K");
			keyReset = Label(i, "Reiniciar", flag ? "Vista" : "R");
			keyZones = Label(i, "Zonas", flag ? "R3" : "F2");
			keyPause = Label(i, "Pausa", flag ? "Menú" : "Esc");
			labelVersion++;
		}

		private static string Label(InputHub hub, string action, string fallback)
		{
			string text = hub.Label(0, action);
			if (!string.IsNullOrEmpty(text) && !(text == "?") && !(text == "—"))
			{
				return text;
			}
			return fallback;
		}

		private void SetPanelLayout(bool leccion)
		{
			Vector2 size = (leccion ? PanelLeccion : PanelNormal);
			Vector2 vector = (leccion ? new Vector2(0f, 1f) : Vector2.zero);
			UIKit.Place(panel, vector, vector, leccion ? PosLeccion : PosNormal, size);
			UIKit.Place(panelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(size.x - 44f, size.y - 20f));
		}

		private void UpdatePanel()
		{
			panelCooldown -= Time.unscaledDeltaTime;
			PanelMode panelMode = (lesson.Active ? PanelMode.Leccion : ((!drill.Visible) ? PanelMode.Normal : PanelMode.Ejercicio));
			if (panelMode != shownMode)
			{
				shownMode = panelMode;
				shownVersion = (shownHints = int.MinValue);
				cLabels = -1;
				panelCooldown = 0f;
				SetPanelLayout(panelMode == PanelMode.Leccion);
			}
			switch (panelMode)
			{
			case PanelMode.Leccion:
			{
				int num3 = lesson.Version * 997 + labelVersion;
				if (num3 != shownVersion)
				{
					shownVersion = num3;
					sb.Clear();
					lesson.Text(sb);
					panelText.text = sb.ToString();
				}
				if (labelVersion != shownHints)
				{
					shownHints = labelVersion;
					m.Hud.SetHints(KeySuper + " súper   ·   " + keyReset + " reiniciar   ·   " + keyPause + " opciones");
				}
				break;
			}
			case PanelMode.Ejercicio:
			{
				int num = drill.Version * 997 + labelVersion;
				if (num != shownVersion)
				{
					shownVersion = num;
					sb.Clear();
					drill.PanelText(sb);
					panelText.text = sb.ToString();
				}
				int num2 = (drill.Running ? (drill.Step * 997 + labelVersion) : (-7));
				if (num2 != shownHints)
				{
					shownHints = num2;
					m.Hud.SetHints(drill.Running ? drill.Hint() : null);
				}
				break;
			}
			default:
				UpdateNormalPanel();
				break;
			}
		}

		private void UpdateNormalPanel()
		{
			Fighter fighter = m.Fighters[0];
			Fighter fighter2 = m.Fighters[1];
			int num = (fighter2.InSuperSequence ? 8 : ((!fighter2.IsAttacking) ? (fighter2.IsBlocking ? 4 : (fighter2.IsStunned ? 5 : (fighter2.IsDown ? 6 : (fighter2.IsDodging ? 7 : 0)))) : (fighter2.InStartup ? 1 : (fighter2.InActive ? 2 : 3))));
			int num2 = Mathf.RoundToInt(fighter.DistanceToOpponent * 20f);
			int num3 = Mathf.RoundToInt(fighter.Energy);
			int num4 = Mathf.FloorToInt(fighter.Super01 * 100f + 0.001f);
			bool superReady = fighter.SuperReady;
			bool superInfinito = SuperInfinito;
			if ((num != cState || num2 != cDist || num3 != cEnergy || num4 != cSuper || superReady != cReady || superInfinito != cInf || (object)lastPlayerMove != cMove || Dummy != cDummy || labelVersion != cLabels) && panelCooldown <= 0f)
			{
				panelCooldown = 0.1f;
				cState = num;
				cDist = num2;
				cEnergy = num3;
				cSuper = num4;
				cReady = superReady;
				cInf = superInfinito;
				cMove = lastPlayerMove;
				cDummy = Dummy;
				cLabels = labelVersion;
				sb.Clear();
				sb.Append("Muñeco: <color=#66CCE0>").Append(DummyName(Dummy)).Append("</color>  ·  ")
					.Append(StateText(num))
					.Append('\n');
				sb.Append("Distancia: ").Append(fighter.DistanceToOpponent.ToString("0.00")).Append(" m   ·   Energía: ")
					.Append(num3)
					.Append(" / ")
					.Append(Mathf.RoundToInt(fighter.data.energiaMax))
					.Append('\n');
				if (!fighter.HasSuper)
				{
					sb.Append("Súper: <color=#9A968C>no disponible</color>");
				}
				else if (superReady)
				{
					sb.Append("Súper: <color=#E69A2A>LISTO</color>  ·  pulsa <color=#E69A2A>").Append(KeySuper).Append("</color>");
				}
				else
				{
					sb.Append("Súper: ").Append(num4).Append(" %");
				}
				sb.Append("  ·  Infinito: ").Append(superInfinito ? "Sí" : "No").Append('\n');
				sb.Append("Último: ").Append((lastPlayerMove != null) ? lastPlayerMove.nombre : "—").Append('\n');
				sb.Append("<color=#9A968C>Pausa: muñeco, ejercicio y lección de súper</color>");
				panelText.text = sb.ToString();
			}
			if (labelVersion != shownHints)
			{
				shownHints = labelVersion;
				m.Hud.SetHints(keyReset + " reiniciar   ·   " + keyZones + " zonas de impacto   ·   " + KeySuper + " súper   ·   " + keyPause + " opciones");
			}
		}

		private static string StateText(int state)
		{
			return state switch
			{
				1 => "<color=#E69A2A>anticipa</color>", 
				2 => "<color=#E0482A>golpe activo</color>", 
				3 => "recupera", 
				4 => "bloquea", 
				5 => "aturdido", 
				6 => "derribado", 
				7 => "esquiva", 
				8 => "<color=#E69A2A>súper</color>", 
				_ => "neutral", 
			};
		}
	}
}
