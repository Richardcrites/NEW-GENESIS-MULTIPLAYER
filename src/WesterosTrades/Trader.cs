using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;

namespace WesterosTrades;

public class Trader
{
	public string Key = string.Empty;

	public string SettlementId = string.Empty;

	public string HomeLoc = "center";

	public string Loc = "center";

	public string Label = string.Empty;

	public string PersonalName = string.Empty;

	public string Notes = string.Empty;

	public TradeDef Def;

	public Slot Slot;

	public bool Female;

	public int Seed;

	public CharacterObject Char;

	public ItemRoster Stock = new ItemRoster();

	public int Gold;

	public double Stocked = -999.0;

	public LocationCharacter LC;

	public Settlement Settlement => Settlement.Find(SettlementId);

	public string Where
	{
		get
		{
			Settlement settlement = Settlement;
			string text = ((settlement == null) ? "the town" : settlement.Name.ToString());
			if (Loc != "center")
			{
				return "keeps the shop behind the door marked \"" + Traders.ShopName(this) + "\" in " + text;
			}
			return (settlement == null || !settlement.IsCastle) ? ("keeps a stall in the square of " + text) : ("works in the yard of " + text);
		}
	}
}
