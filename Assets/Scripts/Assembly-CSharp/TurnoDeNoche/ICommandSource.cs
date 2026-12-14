namespace TurnoDeNoche
{
	public interface ICommandSource
	{
		FighterCommand Read(Fighter self, float dt);

		void ResetSource();
	}
}
