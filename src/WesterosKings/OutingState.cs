using System.Collections.Generic;

namespace WesterosKings;

public class OutingState
{
	public Dictionary<string, int> LastDay = new Dictionary<string, int>();

	public string PendingId = string.Empty;

	public string PendingKind = "ride";

	public string PendingPlace = string.Empty;

	public double PendingUntil;
}
