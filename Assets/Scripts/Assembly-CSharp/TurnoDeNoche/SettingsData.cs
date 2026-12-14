using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public sealed class SettingsData
	{
		public const int CurrentVersion = 3;

		public int version = 3;

		[Range(0f, 1f)]
		public float volGeneral = 0.9f;

		[Range(0f, 1f)]
		public float volMusica = 0.45f;

		[Range(0f, 1f)]
		public float volAmbiente = 0.8f;

		[Range(0f, 1f)]
		public float volEfectos = 0.95f;

		[Range(0f, 1f)]
		public float volInterfaz = 0.8f;

		public bool pantallaCompleta = true;

		public int ancho = 1920;

		public int alto = 1080;

		public int perfil = 1;

		public bool vsync = true;

		[Range(0f, 1f)]
		public float sacudida = 1f;

		[Range(0f, 1f)]
		public float destellos = 1f;

		public bool vibracion = true;

		public bool zonasImpacto;

		public bool lecturaGolpes = true;

		public bool mostrarFps;

		public int dificultad = 1;

		public string controlesJugador1 = "";

		public string controlesJugador2 = "";

		public bool ejercicioCompletado;

		[Tooltip("Limita el juego a 60 FPS cuando no se puede sincronizar a 60 Hz exactos (GraphicsProfiles.ApplyFrameRate).")]
		public bool limitar60 = true;

		[Tooltip("Último robot elegido por el jugador 1 (preseleccionado en Pelea rápida).")]
		public string ultimoRobot = "";

		[Tooltip("Índice rotatorio de arena para Pelea rápida.")]
		public int arenaRapida;

		public bool leccionSuperVista;

		[Tooltip("Volumen de los sonidos propios de los robots (pasos, servos, hidráulica, motores).")]
		[Range(0f, 1f)]
		public float volRobots = 0.85f;

		[Tooltip("Silencia todo el audio sin perder los volúmenes.")]
		public bool silencio;

		[Tooltip("Límite de FPS: 0 sin límite, o 30/60/120/144.")]
		public int limiteFps = 60;

		[Tooltip("Escala de resolución de render (0,5–1). 1 = nativa.")]
		[Range(0.5f, 1f)]
		public float escalaRender = 1f;
	}
}
