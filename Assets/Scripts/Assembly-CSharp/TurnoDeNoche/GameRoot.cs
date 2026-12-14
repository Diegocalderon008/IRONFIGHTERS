using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace TurnoDeNoche
{
	public static class GameRoot
	{
		public enum RunMode
		{
			Normal = 0,
			QA = 1,
			Captura = 2,
			Rendimiento = 3
		}

		public static string MenuStartScreen;

		private static bool booted;

		public static RunMode Mode { get; private set; }

		public static string OutputDir { get; private set; }

		public static bool SinGuardado { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void Boot()
		{
			if (booted)
			{
				return;
			}
			booted = true;
			Time.fixedDeltaTime = 1f / 60f;
			SettingsStore.Load();
			Session.Difficulty = (AIDifficulty)Mathf.Clamp(SettingsStore.Data.dificultad, 0, 2);
			ParseArgs();
			if (Mode == RunMode.Captura || Mode == RunMode.Rendimiento || Mode == RunMode.QA)
			{
				SettingsData data = SettingsStore.Data;
				data.pantallaCompleta = false;
				data.ancho = 1920;
				data.alto = 1080;
				data.vsync = false;
				data.vibracion = Mode == RunMode.QA;
				data.mostrarFps = Mode == RunMode.Rendimiento;
				data.perfil = Arg("-perfil") switch
				{
					"ultra" => 3, 
					"alto" => 2, 
					"bajo" => 0, 
					_ => 1, 
				};
				data.limiteFps = 0;
				data.escalaRender = 1f;
				string text = Arg("-escala");
				if (text != null && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					data.escalaRender = Mathf.Clamp(result, 0.5f, 1f);
				}
			}
			SettingsStore.ApplyAll();
			_ = AudioHub.I;
			_ = InputHub.I;
			if (Mode != RunMode.Normal || SinGuardado)
			{
				GameObject gameObject = new GameObject("PruebasEntrada");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				gameObject.AddComponent<AislarEntrada>();
			}
			if (Mode != RunMode.Normal)
			{
				GameObject gameObject2 = new GameObject("Pruebas");
				UnityEngine.Object.DontDestroyOnLoad(gameObject2);
				switch (Mode)
				{
				case RunMode.QA:
					gameObject2.AddComponent<QARunner>();
					break;
				case RunMode.Captura:
					gameObject2.AddComponent<CaptureRunner>();
					break;
				case RunMode.Rendimiento:
					gameObject2.AddComponent<PerfRunner>();
					break;
				}
			}
		}

		private static void ParseArgs()
		{
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			for (int i = 0; i < commandLineArgs.Length; i++)
			{
				switch (commandLineArgs[i].ToLowerInvariant())
				{
				case "-qa":
					Mode = RunMode.QA;
					break;
				case "-capturademo":
					Mode = RunMode.Captura;
					break;
				case "-perf":
					Mode = RunMode.Rendimiento;
					break;
				case "-capturas":
				case "-animcap":
					SinGuardado = true;
					break;
				}
			}
			OutputDir = Arg("-salida");
			if (string.IsNullOrEmpty(OutputDir))
			{
				OutputDir = Path.Combine(Application.isEditor ? Directory.GetCurrentDirectory() : Path.GetDirectoryName(Application.dataPath), "Resultados");
			}
		}

		public static string Arg(string name)
		{
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			for (int i = 0; i < commandLineArgs.Length - 1; i++)
			{
				if (string.Equals(commandLineArgs[i], name, StringComparison.OrdinalIgnoreCase))
				{
					return commandLineArgs[i + 1].ToLowerInvariant();
				}
			}
			return null;
		}

		public static void LoadMenu(string screen = null)
		{
			MenuStartScreen = screen;
			GameCatalog i = GameCatalog.I;
			SceneLoader.Load((i != null) ? i.escenaMenu : "Menu");
		}

		public static void LoadArena(string arenaId)
		{
			GameCatalog i = GameCatalog.I;
			ArenaDef arenaDef = ((i != null) ? i.Arena(arenaId) : null);
			Session.ArenaId = ((arenaDef != null) ? arenaDef.id : "astillero");
			Session.Configured = true;
			SceneLoader.Load((arenaDef != null) ? arenaDef.escena : "Astillero");
		}
	}
}
