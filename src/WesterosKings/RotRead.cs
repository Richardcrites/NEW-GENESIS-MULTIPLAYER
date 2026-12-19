using System;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;

namespace WesterosKings;

internal static class RotRead
{
	private const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static object _b;

	private static Campaign _for;

	private static object B
	{
		get
		{
			if (!Mods.Rot || Campaign.Current == null)
			{
				return null;
			}
			if (_for != Campaign.Current)
			{
				_for = Campaign.Current;
				_b = null;
				try
				{
					_b = Campaign.Current.CampaignBehaviorManager.GetBehaviors<CampaignBehaviorBase>().FirstOrDefault((CampaignBehaviorBase x) => x != null && x.GetType().FullName == "ROT.CampaignBehaviors.ROTEnlistmentBehavior");
				}
				catch (Exception ex)
				{
					Cfg.Log("ROT lookup: " + ex.Message);
				}
			}
			return _b;
		}
	}

	public static bool Enlisted
	{
		get
		{
			object obj = Field("IsEnlisted");
			return obj is bool && (bool)obj;
		}
	}

	public static Hero EnlistedWith => (!Enlisted) ? null : (Field("EnlistedHero") as Hero);

	private static object Field(string n)
	{
		try
		{
			object b = B;
			if (b == null)
			{
				return null;
			}
			FieldInfo field = b.GetType().GetField(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			return (!(field != null)) ? null : field.GetValue(b);
		}
		catch
		{
			return null;
		}
	}
}
