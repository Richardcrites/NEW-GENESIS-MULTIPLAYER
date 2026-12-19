using System.Collections.Generic;

namespace WesterosKings;

public class WorldState
{
	public List<string> _tales = new List<string>();

	public string _nemesisId = string.Empty;

	public double _nemesisNext;

	public double _lastTale;

	public bool _reckoning;

	public List<string> _schemes = new List<string>();

	public List<string> _roadLog = new List<string>();
}
