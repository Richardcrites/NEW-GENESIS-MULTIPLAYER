using System.Collections.Generic;

namespace WesterosKings;

public class LifeState
{
	public Dictionary<string, int> _bonds = new Dictionary<string, int>();

	public Dictionary<string, int> _traitPts = new Dictionary<string, int>();

	public Dictionary<string, int> _habits = new Dictionary<string, int>();

	public Dictionary<string, double> _cool = new Dictionary<string, double>();

	public int _stress;

	public double _lifeLast;

	public double _lifeBattleLast;

	public double _feastLast;
}
