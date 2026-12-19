namespace WesterosKings;

internal class RadType
{
	public string Type;

	public string Hook;

	public string Mech;

	public string CrowdKind = "folk";

	public string CulpritKind = "folk";

	public string Voice = "any";

	public string Situation;

	public string Done;

	public string Tip;

	public string Region = "any";

	public int Culprits;

	public int Crowd;

	public float Weight = 1f;

	public bool NoDeed;

	public bool Outlaws;

	public int Relief;

	public RadType(string type, string mech, int culprits, int crowd, string hook, string situation, string done, string tip = null)
	{
		Type = type;
		Mech = mech;
		Culprits = culprits;
		Crowd = crowd;
		Hook = hook;
		Situation = situation;
		Done = done;
		Tip = tip;
	}
}
