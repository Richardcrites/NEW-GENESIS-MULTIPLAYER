using System.Collections.Generic;

namespace WesterosKings;

public class RewardsState
{
	public int _merit;

	public List<string> _giftLog = new List<string>();

	public string _huntPartyId = string.Empty;

	public string _huntGiverId = string.Empty;

	public string _huntVillageId = string.Empty;

	public string _huntName = string.Empty;

	public int _huntDeadlineDay;

	public int _huntReward;

	public int _huntMen;

	public int _lastErrandDay;

	public string _huntKnightId = string.Empty;

	public List<string> _orders = new List<string>();
}
