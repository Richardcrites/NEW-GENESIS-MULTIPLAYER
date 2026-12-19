using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;

namespace WesterosKings;

internal class TownErrand
{
	public string GiverId;

	public string Place;

	public string Activity;

	public string Description;

	public string Crowd;

	public string Where;

	public string Task;

	public int Count;

	public Settlement Town;

	public CampaignTime Made;

	public bool Staged;

	public bool Done;

	public bool Prompted;

	public static TownErrand Current;

	public Hero Giver
	{
		get
		{
			string id = GiverId;
			return (id == null) ? null : Hero.FindFirst((Hero h) => h.StringId == id);
		}
	}

	public static string LocationFor(string place)
	{
		string text = (place ?? string.Empty).ToLowerInvariant();
		if (text.Contains("tavern") || text.Contains("inn") || text.Contains("alehouse"))
		{
			return "tavern";
		}
		if (text.Contains("arena") || text.Contains("lists") || text.Contains("tourney ground"))
		{
			return "arena";
		}
		if (text.Contains("hall") || text.Contains("throne") || text.Contains("solar") || text.Contains("great keep"))
		{
			return "lordshall";
		}
		return "center";
	}

	public static string TaskFor(string task, string activity)
	{
		string t = ((task ?? string.Empty) + " " + (activity ?? string.Empty)).ToLowerInvariant();
		if (t.Contains("stay") || t.Contains("vigil") || t.Contains("pray") || t.Contains("watch") || t.Contains("meet") || t.Contains("wait"))
		{
			return (!t.StartsWith("give")) ? "stay" : "give";
		}
		if (new string[13]
		{
			"give", "hand", "bread", "feed", "alms", "distribut", "heal", "tend", "bless", "serve",
			"coin", "food", "water"
		}.Any((string w) => t.Contains(w)))
		{
			return "give";
		}
		return "stay";
	}
}
