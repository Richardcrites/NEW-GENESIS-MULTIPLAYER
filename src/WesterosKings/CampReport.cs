using System.Collections.Generic;
using TaleWorlds.CampaignSystem;

namespace WesterosKings;

public class CampReport
{
	public Hero Knight;

	public string Ordered;

	public List<string> Duties = new List<string>();

	public string Event;

	public bool Won;

	public bool Down;

	public bool Caught;

	public bool Fought;

	public bool Solo;

	public int Kills;

	public string Deserter;

	public Hero Stranger;

	public float Seconds;
}
