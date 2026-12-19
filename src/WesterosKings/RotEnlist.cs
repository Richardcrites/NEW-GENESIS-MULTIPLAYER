using TaleWorlds.CampaignSystem;

namespace WesterosKings;

internal static class RotEnlist
{
	public static bool Available => true;

	public static bool IsEnlisted => Follow.I?.WithHim ?? false;

	public static Hero EnlistedHero
	{
		get
		{
			Follow i = Follow.I;
			return (i == null || !i.WithHim) ? null : i.Knight;
		}
	}

	public static bool IsEnlistedWith(Hero h)
	{
		return Follow.I?.IsFollowing(h) ?? false;
	}
}
