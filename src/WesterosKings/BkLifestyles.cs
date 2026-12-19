using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace WesterosKings;

internal static class BkLifestyles
{
	private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
	{
		{ "LifestyleGladiatorTourDeCalradia", "The Tourney Circuit" },
		{ "LifestyleFianFennid", "Greenwood Archer" },
		{ "LifestyleFianHighlander", "Wolfswood Stride" },
		{ "LifestyleKheshigRaider", "Herd-Master" },
		{ "LifestyleKheshigHonorGuard", "Bloodrider" },
		{ "LifestyleJawwalGhazw", "Sand Raid" },
		{ "LifestyleJawwalCamelMaster", "Sand Steed Master" },
		{ "LifestyleCataphractEquites", "Lancer's Charge" },
		{ "LifestyleCataphractKlibanophori", "Barded Steel" },
		{ "LifestyleVaryagDrengr", "What Is Dead May Never Die" },
		{ "LifestyleRitterPettySuzerain", "Landed Knight" },
		{ "LifestyleAugustKingOfKings", "Lord of Lords" }
	};

	public static void RenamePerks()
	{
		if (!Mods.BannerKings || !Cfg.S.WesterosLifestyles)
		{
			return;
		}
		try
		{
			FieldInfo field = typeof(PropertyObject).GetField("_name", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				Cfg.Log("BK lifestyles: perk names can't be changed in this game version.");
				return;
			}
			int num = 0;
			foreach (PerkObject item in PerkObject.All.Where((PerkObject x) => x != null && Names.ContainsKey(x.StringId)))
			{
				field.SetValue(item, new TextObject("{=!}" + Names[item.StringId]));
				num++;
			}
			Cfg.Log("BK lifestyles: " + num + " perk names made Westerosi.");
		}
		catch (Exception ex)
		{
			Cfg.Log("BK lifestyles: " + ex.Message);
		}
	}
}
