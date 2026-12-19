using System;

namespace WesterosKings;

internal class Arche
{
	public string Key;

	public string Desc;

	public string Region = "any";

	public string Gear = "none";

	public bool? Female;

	public int AgeLo = 20;

	public int AgeHi = 40;

	public string[] Epithets;

	public string Prefix;

	public bool SandIfDorne;

	public bool Bastard;

	public Tuple<string, int, int>[] Skills;
}
