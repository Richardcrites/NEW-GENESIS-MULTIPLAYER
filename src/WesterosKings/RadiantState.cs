using System.Collections.Generic;

namespace WesterosKings;

public class RadiantState
{
	public string _rKind = string.Empty;

	public double _rLastSummons;

	public string _rHero = string.Empty;

	public string _rTown = string.Empty;

	public string _rTask = string.Empty;

	public string _rDetail = string.Empty;

	public string _rTargetHero = string.Empty;

	public string _rTargetTown = string.Empty;

	public string _rTargetName = string.Empty;

	public int _rReward;

	public int _rStage;

	public double _rMade;

	public double _rDeadline;

	public double _rLast;

	public List<string> _rSeen = new List<string>();
}
