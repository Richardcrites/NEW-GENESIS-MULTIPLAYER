namespace WesterosKings;

public class Plan
{
	public string Kind = string.Empty;

	public string DestId = string.Empty;

	public string Why = string.Empty;

	public double Until;

	public double StayUntil = -1.0;

	public double StayHours = 12.0;

	public float Score = 1f;

	public bool Promised;

	public bool Arrived;
}
