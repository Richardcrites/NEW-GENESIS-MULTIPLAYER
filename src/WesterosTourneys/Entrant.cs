namespace Tourneys;

public class Entrant
{
	public string Id = string.Empty;

	public string Name = string.Empty;

	public bool IsPlayer;

	public int Skill;

	public int Wins;

	public bool Out;

	public override string ToString()
	{
		return Name;
	}
}
