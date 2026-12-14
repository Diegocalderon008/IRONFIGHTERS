using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[DefaultExecutionOrder(-40)]
	public sealed class MatchSetup : MonoBehaviour
	{
		[Header("Arena")]
		public string arenaId = "astillero";

		public Transform spawnA;

		public Transform spawnB;

		public Vector3 centro;

		public Vector2 mitad = new Vector2(6.5f, 4.4f);

		public float giro;

		public FightCamera camara;

		[Header("Sonido")]
		public string ambiente = "Amb_Astillero";

		public float volumenAmbiente = 0.7f;

		public string musica = "Musica_Combate";

		private bool introShotB;

		private AudioHub.LoopHandle ambience;

		private int rematchCount;

		public static MatchSetup Current { get; private set; }

		public CombatDirector Director { get; private set; }

		public Fighter[] Fighters { get; } = new Fighter[2];

		public Hud Hud { get; private set; }

		public CombatFeedback Feedback { get; private set; }

		public TrainingDirector Training { get; private set; }

		public PauseMenu Pause { get; private set; }

		public ResultsScreen Results { get; private set; }

		public DemoDirector Demo { get; private set; }

		public HitboxView Zones { get; private set; }

		public ArenaBounds Bounds => new ArenaBounds(centro, mitad, giro);

		public static event Action<MatchSetup> Ready;

		private void Awake()
		{
			Current = this;
		}

		private void OnDestroy()
		{
			if (Current == this)
			{
				Current = null;
			}
			if (AudioHub.Exists)
			{
				AudioHub.I.StopLoop(ambience);
			}
			if (Director != null)
			{
				Time.timeScale = 1f;
			}
		}

		private void Start()
		{
			GameCatalog i = GameCatalog.I;
			if (!Session.Configured)
			{
				Session.Mode = MatchMode.VersusIA;
				Session.Robots = new string[2] { "vertice", "remache" };
			}
			Session.ArenaId = arenaId;
			MatchMode mode = Session.Mode;
			if (mode != MatchMode.VersusLocal)
			{
				InputHub.I.SetupSingle();
			}
			Fx.I.Prewarm();
			for (int j = 0; j < 2; j++)
			{
				RobotData robotData = ((i != null) ? i.Robot(Session.Robots[j]) : null);
				if (robotData == null && i != null && i.robots.Length != 0)
				{
					robotData = i.robots[Mathf.Min(j, i.robots.Length - 1)];
				}
				if (robotData == null || robotData.prefab == null)
				{
					Debug.LogError("Falta el robot " + Session.Robots[j] + " en el catálogo.");
					base.enabled = false;
					return;
				}
				GameObject obj = UnityEngine.Object.Instantiate(robotData.prefab);
				obj.name = robotData.nombre + ((j == 0) ? " (J1)" : " (J2)");
				Fighter component = obj.GetComponent<Fighter>();
				component.Init(robotData, j);
				Fighters[j] = component;
			}
			GameObject gameObject = new GameObject("Combate");
			Director = gameObject.AddComponent<CombatDirector>();
			Vector3 vector = ((spawnA != null) ? spawnA.position : (centro + Vector3.left * 1.7f));
			Vector3 vector2 = ((spawnB != null) ? spawnB.position : (centro + Vector3.right * 1.7f));
			Director.Configure(Fighters[0], Fighters[1], Bounds, vector, vector2, (mode != MatchMode.Demo) ? mode : MatchMode.VersusIA);
			if (camara == null)
			{
				camara = UnityEngine.Object.FindFirstObjectByType<FightCamera>();
			}
			if (camara != null)
			{
				camara.SetTargets(Fighters[0], Fighters[1]);
				GraphicsProfiles.ApplyToCamera(camara.GetComponent<Camera>());
			}
			bool humanP = mode != MatchMode.Demo;
			bool humanP2 = mode == MatchMode.VersusLocal;
			string tagP = mode switch
			{
				MatchMode.Entrenamiento => "BOT", 
				MatchMode.VersusLocal => "J2", 
				_ => "IA", 
			};
			GameObject gameObject2 = new GameObject("Interfaz");
			Hud = gameObject2.AddComponent<Hud>();
			Hud.Init(Director, "J1", tagP);
			Feedback = gameObject2.AddComponent<CombatFeedback>();
			Feedback.Init(Director, Hud, humanP, humanP2);
			Fighter[] fighters = Fighters;
			foreach (Fighter fighter in fighters)
			{
				fighter.gameObject.AddComponent<RobotAudio>().Init(fighter);
			}
			Zones = gameObject2.AddComponent<HitboxView>();
			Zones.Init(Fighters);
			switch (mode)
			{
			case MatchMode.VersusIA:
				Director.SetSource(0, InputHub.I.Slots[0].source);
				Director.SetSource(1, new AIBrain(Session.Difficulty, AISeed()));
				break;
			case MatchMode.VersusLocal:
				Director.SetSource(0, InputHub.I.Slots[0].source);
				Director.SetSource(1, InputHub.I.Slots[1].source);
				break;
			case MatchMode.Entrenamiento:
				Director.SetSource(0, InputHub.I.Slots[0].source);
				Training = gameObject2.AddComponent<TrainingDirector>();
				Training.Init(this);
				break;
			case MatchMode.Demo:
				Demo = gameObject2.AddComponent<DemoDirector>();
				Demo.Init(this);
				break;
			}
			Pause = gameObject2.AddComponent<PauseMenu>();
			Pause.Init(this);
			Results = gameObject2.AddComponent<ResultsScreen>();
			Results.Init(this);
			if (!string.IsNullOrEmpty(ambiente))
			{
				ambience = AudioHub.I.StartLoop(ambiente, null, volumenAmbiente, 1f, SoundCat.Ambiente, 0f);
			}
			if (!string.IsNullOrEmpty(musica))
			{
				AudioHub.I.PlayMusic(musica, 2f);
			}
			bool flag = Session.ShowIntro && mode != MatchMode.Entrenamiento && mode != MatchMode.Demo && GameRoot.Mode == GameRoot.RunMode.Normal;
			Director.StartMatch(flag);
			if (flag)
			{
				Hud.SetHints("Aceptar: saltar presentación");
			}
			Ready?.Invoke(this);
		}

		private void Update()
		{
			if (Director == null)
			{
				return;
			}
			if (Director.Phase == RoundPhase.Intro)
			{
				if (!introShotB && Director.PhaseTime > 2.1f)
				{
					introShotB = true;
					FightCamera.Current?.PlayShot(FightCamera.Shot.IntroB, Fighters[1]);
				}
				InputHub i = InputHub.I;
				if (!Director.Paused && (i.WasPressed(0, "Aceptar") || i.WasPressed(1, "Aceptar") || i.WasPressed(0, "Ligero") || i.WasPressed(1, "Ligero")))
				{
					Director.SkipIntro();
					Hud.SetHints(null);
				}
			}
			else if (introShotB && Director.Phase == RoundPhase.Preparados && Training == null)
			{
				Hud.SetHints(null);
				introShotB = false;
			}
		}

		public void Rematch()
		{
			if (Director == null)
			{
				return;
			}
			if (Results != null)
			{
				Results.Hide();
			}
			if (!string.IsNullOrEmpty(musica) && AudioHub.Exists)
			{
				AudioHub.I.PlayMusic(musica, 1f);
			}
			Director.AbortSuper();
			Fx.I.ClearAll();
			if (AudioHub.Exists)
			{
				AudioHub.I.StopAllEffects();
			}
			for (int i = 0; i < Fighters.Length; i++)
			{
				Fighter fighter = Fighters[i];
				if (!(fighter == null) && !(fighter.Poser == null))
				{
					fighter.Poser.ClearContactLayers();
					fighter.Poser.ResetSuperVisuals();
				}
			}
			rematchCount++;
			for (int j = 0; j < 2; j++)
			{
				if (Director.Sources[j] is AIBrain)
				{
					Director.SetSource(j, new AIBrain(Session.Difficulty, AISeed()));
				}
			}
			ICommandSource[] sources = Director.Sources;
			for (int k = 0; k < sources.Length; k++)
			{
				sources[k]?.ResetSource();
			}
			Director.Rematch();
		}

		private int AISeed()
		{
			int num = (Environment.TickCount & 0x7FFFFFFF) % 100000;
			return Session.Seed + num + rematchCount * 7919;
		}
	}
}
