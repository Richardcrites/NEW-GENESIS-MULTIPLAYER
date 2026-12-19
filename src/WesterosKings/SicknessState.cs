using System.Collections.Generic;

namespace WesterosKings;

public class SicknessState
{
	public string _plague = string.Empty;

	public List<string> _plagueSeen = new List<string>();

	public string _plagueStance = string.Empty;

	public List<string> _maesters = new List<string>();

	public int _gs;

	public double _gsNext;

	public bool _gsImmune;

	public string _gsCare = string.Empty;

	public string _gsHow = string.Empty;

	public List<string> _gsKnow = new List<string>();

	public List<string> _gsComp = new List<string>();

	public int _gsScarred;

	public int _flux;

	public double _fluxCool;

	public double _lastSettled;
}
