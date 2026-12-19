using System.Collections.Generic;

namespace WesterosKings;

public class KnightMindState
{
	public Dictionary<string, Plan> Plans = new Dictionary<string, Plan>();

	public Dictionary<string, double> NextIdle = new Dictionary<string, double>();

	public Dictionary<string, string> LastDone = new Dictionary<string, string>();

	public string CampedId = string.Empty;

	public double CampUntil = -1.0;

	public string CampNear = string.Empty;
}
