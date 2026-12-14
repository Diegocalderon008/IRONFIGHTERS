using System;
using System.IO;
using UnityEngine;

namespace TurnoDeNoche
{
	public static class SettingsStore
	{
		internal static string PathOverride;

		public static SettingsData Data { get; private set; } = new SettingsData();

		public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "ajustes.json");

		public static bool Loaded { get; private set; }

		public static event Action Changed;

		public static void Load()
		{
			try
			{
				if (!File.Exists(FilePath))
				{
					string directoryName = Path.GetDirectoryName(Path.GetDirectoryName(Application.persistentDataPath));
					string text = ((directoryName != null) ? Path.Combine(directoryName, "Turno de Noche", "Iron Fighters - Turno de Noche", "ajustes.json") : null);
					if (text != null && File.Exists(text))
					{
						Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
						File.Copy(text, FilePath);
					}
				}
				if (File.Exists(FilePath))
				{
					Data = JsonUtility.FromJson<SettingsData>(File.ReadAllText(FilePath)) ?? new SettingsData();
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("No se pudieron leer los ajustes: " + ex.Message);
				Data = null;
				try
				{
					if (File.Exists(FilePath))
					{
						File.Copy(FilePath, FilePath + ".danado", overwrite: true);
					}
				}
				catch
				{
				}
				try
				{
					if (File.Exists(FilePath + ".bak"))
					{
						Data = JsonUtility.FromJson<SettingsData>(File.ReadAllText(FilePath + ".bak"));
					}
				}
				catch
				{
					Data = null;
				}
				if (Data == null)
				{
					Data = new SettingsData();
				}
			}
			Migrate(Data);
			Loaded = true;
		}

		private static void Migrate(SettingsData d)
		{
			if (d.version < 2)
			{
				d.controlesJugador1 = "";
				d.controlesJugador2 = "";
			}
			if (d.version < 3)
			{
				d.limiteFps = (d.limitar60 ? 60 : 0);
				d.volRobots = d.volEfectos;
				d.escalaRender = 1f;
			}
			d.version = 3;
			d.perfil = Mathf.Clamp(d.perfil, 0, 3);
			if (d.limiteFps != 0 && d.limiteFps != 30 && d.limiteFps != 60 && d.limiteFps != 120 && d.limiteFps != 144)
			{
				d.limiteFps = 60;
			}
			d.escalaRender = Mathf.Clamp(d.escalaRender, 0.5f, 1f);
			d.dificultad = Mathf.Clamp(d.dificultad, 0, 2);
			if (d.arenaRapida < 0)
			{
				d.arenaRapida = 0;
			}
			if (d.ultimoRobot == null)
			{
				d.ultimoRobot = "";
			}
			if (d.controlesJugador1 == null)
			{
				d.controlesJugador1 = "";
			}
			if (d.controlesJugador2 == null)
			{
				d.controlesJugador2 = "";
			}
		}

		public static void Save()
		{
			if (GameRoot.Mode == GameRoot.RunMode.Normal && !GameRoot.SinGuardado)
			{
				try
				{
					Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
					string text = FilePath + ".tmp";
					File.WriteAllText(text, JsonUtility.ToJson(Data, prettyPrint: true));
					if (File.Exists(FilePath))
					{
						File.Replace(text, FilePath, FilePath + ".bak", ignoreMetadataErrors: true);
					}
					else
					{
						File.Move(text, FilePath);
					}
				}
				catch (Exception ex)
				{
					Debug.LogWarning("No se pudieron guardar los ajustes: " + ex.Message);
				}
			}
			Changed?.Invoke();
		}

		public static void ApplyDisplay()
		{
			SettingsData data = Data;
			if (!Application.isEditor)
			{
				FullScreenMode fullscreenMode = (data.pantallaCompleta ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
				int width = Mathf.Max(640, data.ancho);
				int height = Mathf.Max(360, data.alto);
				Screen.SetResolution(width, height, fullscreenMode);
			}
		}

		public static void ApplyGraphics()
		{
			GraphicsProfiles.Apply(Data.perfil);
			GraphicsProfiles.ApplyFrameRate();
		}

		public static void ApplyAll()
		{
			ApplyDisplay();
			ApplyGraphics();
			Changed?.Invoke();
		}
	}
}
