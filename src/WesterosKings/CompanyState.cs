using System.Collections.Generic;

namespace WesterosKings;

public class CompanyState
{
	public bool _coFounded;

	public string _coName = string.Empty;

	public int _coRep;

	public int _coContracts;

	public int _coBroken;

	public int _coBattles;

	public string _coKingdomId = string.Empty;

	public double _coEnds;

	public int _coBonus;

	public List<string> _contracts = new List<string>();

	public string _purpose = string.Empty;

	public List<string> _upgrades = new List<string>();

	public List<string> _officers = new List<string>();

	public int _fame;
}
