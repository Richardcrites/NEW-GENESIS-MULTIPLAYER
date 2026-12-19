using System;

namespace WesterosKings;

internal static class Drills
{
	public static bool Available => PracticeDrills.Available;

	public static bool CampHere => PracticeDrills.CampPitched;

	public static bool DrillActive => PracticeDrills.InScene;

	public static string CanStart()
	{
		return PracticeDrills.CanStart();
	}

	public static void StartMarch()
	{
		Shims.MarchAt = DateTime.UtcNow;
		if (!PracticeDrills.Start(march: true))
		{
			throw new Exception("Practice Drills couldn't start the scene");
		}
	}

	public static void StartDrill()
	{
		Shims.MarchAt = DateTime.UtcNow;
		if (!PracticeDrills.Start(march: false))
		{
			throw new Exception("Practice Drills couldn't start the drill");
		}
	}

	public static void Start(bool visit)
	{
		if (visit)
		{
			StartMarch();
		}
		else
		{
			StartDrill();
		}
	}
}
