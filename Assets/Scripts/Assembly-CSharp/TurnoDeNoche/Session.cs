namespace TurnoDeNoche
{
	public static class Session
	{
		public static MatchMode Mode = MatchMode.VersusIA;

		public static string[] Robots = new string[2] { "vertice", "remache" };

		public static string ArenaId = "astillero";

		public static AIDifficulty Difficulty = AIDifficulty.Normal;

		public static TrainingDummy Dummy = TrainingDummy.EnGuardia;

		public static bool StartDrill;

		public static bool Configured;

		public static bool ShowIntro = true;

		public static int Seed = 1234;

		public static bool QuickFight;
	}
}
