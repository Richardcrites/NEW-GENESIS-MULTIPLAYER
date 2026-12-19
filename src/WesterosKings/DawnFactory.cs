using System;
using System.Linq;
using System.Reflection;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

internal static class DawnFactory
{
	public static EquipmentElement Find()
	{
		MBReadOnlyList<ItemObject> objectTypeList = MBObjectManager.Instance.GetObjectTypeList<ItemObject>();
		ItemObject itemObject = objectTypeList.FirstOrDefault((ItemObject i) => i != null && i.StringId.IndexOf("dawnbreaker", StringComparison.OrdinalIgnoreCase) < 0 && (string.Equals((!(i.Name != null)) ? string.Empty : i.Name.ToString(), "Dawn", StringComparison.OrdinalIgnoreCase) || i.StringId.Equals("dawn", StringComparison.OrdinalIgnoreCase) || i.StringId.IndexOf("_dawn", StringComparison.OrdinalIgnoreCase) >= 0 || i.StringId.StartsWith("dawn_", StringComparison.OrdinalIgnoreCase)));
		if (itemObject != null)
		{
			return new EquipmentElement(itemObject);
		}
		ItemObject itemObject2 = null;
		foreach (ItemObject item in objectTypeList)
		{
			if (item != null && item.WeaponComponent != null && item.PrimaryWeapon != null && item.PrimaryWeapon.WeaponClass == WeaponClass.TwoHandedSword && !item.IsCraftedByPlayer && (itemObject2 == null || item.Tier > itemObject2.Tier || (item.Tier == itemObject2.Tier && item.Value > itemObject2.Value)))
			{
				itemObject2 = item;
			}
		}
		if (itemObject2 == null)
		{
			return default(EquipmentElement);
		}
		return new EquipmentElement(itemObject2, MBObjectManager.Instance.GetObject<ItemModifier>("wk_dawn") ?? CreateModifier());
	}

	private static ItemModifier CreateModifier()
	{
		try
		{
			ItemModifier itemModifier = new ItemModifier();
			itemModifier.StringId = "wk_dawn";
			Set(itemModifier, "Name", new TextObject("{=wkDawnName}Dawn"));
			Set(itemModifier, "Damage", 12);
			Set(itemModifier, "Speed", 6);
			Set(itemModifier, "PriceMultiplier", 25f);
			Set(itemModifier, "ItemQuality", ItemQuality.Legendary);
			MBObjectManager.Instance.RegisterObject(itemModifier);
			return itemModifier;
		}
		catch (Exception ex)
		{
			Cfg.Log("Dawn modifier: " + ex.Message);
			return null;
		}
	}

	private static void Set(object o, string prop, object v)
	{
		PropertyInfo property = o.GetType().GetProperty(prop, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo methodInfo = ((!(property != null)) ? null : property.GetSetMethod(nonPublic: true));
		if (methodInfo != null)
		{
			methodInfo.Invoke(o, new object[1] { v });
		}
	}
}
