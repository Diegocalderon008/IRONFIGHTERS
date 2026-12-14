using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[CreateAssetMenu(menuName = "Turno de Noche/Catálogo", fileName = "Catalogo")]
	public sealed class GameCatalog : ScriptableObject
	{
		public RobotData[] robots = Array.Empty<RobotData>();

		public ArenaDef[] arenas = Array.Empty<ArenaDef>();

		public string escenaMenu = "Menu";

		private static GameCatalog instance;

		public static GameCatalog I
		{
			get
			{
				if (instance == null)
				{
					instance = Resources.Load<GameCatalog>("Catalogo");
				}
				return instance;
			}
		}

		public RobotData Robot(string id)
		{
			RobotData[] array = robots;
			foreach (RobotData robotData in array)
			{
				if (robotData != null && robotData.id == id)
				{
					return robotData;
				}
			}
			if (robots.Length == 0)
			{
				return null;
			}
			return robots[0];
		}

		public int IndexOfRobot(string id)
		{
			if (string.IsNullOrEmpty(id))
			{
				return -1;
			}
			for (int i = 0; i < robots.Length; i++)
			{
				if (robots[i] != null && robots[i].id == id)
				{
					return i;
				}
			}
			return -1;
		}

		public RobotData Other(string id)
		{
			if (robots.Length == 0)
			{
				return null;
			}
			int num = IndexOfRobot(id);
			for (int i = 1; i <= robots.Length; i++)
			{
				RobotData robotData = robots[(((num >= 0) ? num : 0) + i) % robots.Length];
				if (robotData != null && robotData.id != id)
				{
					return robotData;
				}
			}
			return Robot(id);
		}

		public ArenaDef Arena(string id)
		{
			ArenaDef[] array = arenas;
			foreach (ArenaDef arenaDef in array)
			{
				if (arenaDef != null && arenaDef.id == id)
				{
					return arenaDef;
				}
			}
			if (arenas.Length == 0)
			{
				return null;
			}
			return arenas[0];
		}

		public ArenaDef ArenaAt(int index)
		{
			if (arenas.Length == 0)
			{
				return null;
			}
			int num = arenas.Length;
			return arenas[(index % num + num) % num];
		}

		public int IndexOfArena(string id)
		{
			if (string.IsNullOrEmpty(id))
			{
				return -1;
			}
			for (int i = 0; i < arenas.Length; i++)
			{
				if (arenas[i] != null && arenas[i].id == id)
				{
					return i;
				}
			}
			return -1;
		}

		public ArenaDef ArenaByScene(string scene)
		{
			ArenaDef[] array = arenas;
			foreach (ArenaDef arenaDef in array)
			{
				if (arenaDef != null && arenaDef.escena == scene)
				{
					return arenaDef;
				}
			}
			return null;
		}
	}
}
