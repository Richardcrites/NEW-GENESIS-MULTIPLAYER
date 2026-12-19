namespace WesterosKings;

public static class CCPick
{
	public static bool Done;

	public static bool SquireAge;

	public static int Origin;

	public static string LiegeId = string.Empty;

	public static string Childhood = string.Empty;

	public static string Education = string.Empty;

	public static string Youth = string.Empty;

	public static string Deed = string.Empty;

	public static string Start = string.Empty;

	public static void Reset()
	{
		Done = (SquireAge = false);
		Origin = 0;
		LiegeId = (Childhood = (Education = (Youth = (Deed = (Start = string.Empty)))));
	}
}
