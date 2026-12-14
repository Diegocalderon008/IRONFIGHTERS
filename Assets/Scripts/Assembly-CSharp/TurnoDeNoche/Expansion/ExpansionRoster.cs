using System;
using UnityEngine;

namespace TurnoDeNoche
{
	/// <summary>
	/// Datos de presentación de todos los robots (originales y de la expansión) que no existen en RobotData:
	/// defensa, especialidad, título y emblema para la nueva pantalla de selección.
	/// </summary>
	public static class ExpansionRoster
	{
		public struct Info
		{
			public string id;

			public string titulo;

			public string especialidad;

			public int defensa;

			public int recuperacion;

			public int emblema;
		}

		public const int EmblemaRemache = 0;

		public const int EmblemaVertice = 1;

		public const int EmblemaTitan = 2;

		public const int EmblemaVolt = 3;

		public const int EmblemaPyrax = 4;

		public const int EmblemaFrost = 5;

		public const int EmblemaSpectre = 6;

		public const int EmblemaGravitas = 7;

		public static readonly string[] Prefijos = new string[6] { "Titan", "Volt", "Pyrax", "Frost", "Spectre", "Gravitas" };

		private static readonly Info[] tabla = new Info[8]
		{
			new Info { id = "remache", titulo = "El Estibador", especialidad = "Castigo cercano y aguante", defensa = 4, recuperacion = 2, emblema = EmblemaRemache },
			new Info { id = "vertice", titulo = "El Cortador", especialidad = "Velocidad y cortes en ángulo", defensa = 3, recuperacion = 4, emblema = EmblemaVertice },
			new Info { id = "titan", titulo = "El Destructor", especialidad = "Fuerza bruta y resistencia", defensa = 5, recuperacion = 2, emblema = EmblemaTitan },
			new Info { id = "volt", titulo = "El Relámpago", especialidad = "Velocidad y electricidad", defensa = 2, recuperacion = 5, emblema = EmblemaVolt },
			new Info { id = "pyrax", titulo = "El Infernal", especialidad = "Fuego y media distancia", defensa = 3, recuperacion = 3, emblema = EmblemaPyrax },
			new Info { id = "frost", titulo = "El Criogénico", especialidad = "Control y precisión", defensa = 4, recuperacion = 4, emblema = EmblemaFrost },
			new Info { id = "spectre", titulo = "El Fantasma", especialidad = "Evasión y contraataque", defensa = 2, recuperacion = 5, emblema = EmblemaSpectre },
			new Info { id = "gravitas", titulo = "El Dominador", especialidad = "Gravedad y control", defensa = 4, recuperacion = 3, emblema = EmblemaGravitas }
		};

		public static bool TryGet(string id, out Info info)
		{
			for (int i = 0; i < tabla.Length; i++)
			{
				if (tabla[i].id == id)
				{
					info = tabla[i];
					return true;
				}
			}
			info = default(Info);
			return false;
		}

		public static bool IsExpansion(string id)
		{
			return id == "titan" || id == "volt" || id == "pyrax" || id == "frost" || id == "spectre" || id == "gravitas";
		}

		/// <summary>Robots que la IA juega con la personalidad pesada (castigo y técnica a distancia).</summary>
		public static bool HeavyPersona(string id)
		{
			return id == "remache" || id == "titan" || id == "pyrax" || id == "gravitas";
		}

		/// <summary>Robot original con el mismo esqueleto y las mismas zonas de impacto (para alcances que los datos originales no tienen).</summary>
		public static string BodyTwin(string id)
		{
			switch (id)
			{
			case "titan":
			case "pyrax":
			case "gravitas":
				return "remache";
			case "volt":
			case "frost":
			case "spectre":
				return "vertice";
			default:
				return null;
			}
		}

		/// <summary>Prefijos de sonido con cuerpo pesado (caídas, frenadas, pasos graves).</summary>
		public static bool HeavyBody(string prefijo)
		{
			return prefijo == "Remache" || prefijo == "Titan" || prefijo == "Pyrax" || prefijo == "Gravitas";
		}

		public static bool IsExpansionSoundGroup(string g)
		{
			if (string.IsNullOrEmpty(g))
			{
				return false;
			}
			for (int i = 0; i < Prefijos.Length; i++)
			{
				if (g.Length > Prefijos[i].Length && g.StartsWith(Prefijos[i], StringComparison.Ordinal) && g[Prefijos[i].Length] == '_')
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>Color de chispa del súper: los robots nuevos usan su color de acento.</summary>
		public static Color SparkFor(Fighter f, Color fallback)
		{
			if (f == null || f.data == null || !IsExpansion(f.data.id))
			{
				return fallback;
			}
			Color c = f.data.colorAcento;
			return new Color(Mathf.Lerp(c.r, 1f, 0.35f), Mathf.Lerp(c.g, 1f, 0.35f), Mathf.Lerp(c.b, 1f, 0.35f), 1f);
		}
	}
}
