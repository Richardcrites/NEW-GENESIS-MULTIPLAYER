using TaleWorlds.CampaignSystem;

namespace Tourneys;

public class Rider
{
	public Entrant E;

	public Hero Hero;

	public CharacterObject Troop;

	public CharacterObject Char => (Hero == null) ? Troop : Hero.CharacterObject;
}
