using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterCreationContent;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

internal static class StartingKit
{
	private static List<ItemObject> _all;

	private static List<ItemObject> All => _all ?? (_all = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
		where i != null && !i.IsCraftedByPlayer && !i.NotMerchandise
		select i).ToList());

	private static ItemObject Id(params string[] ids)
	{
		foreach (string text in ids)
		{
			if (!string.IsNullOrWhiteSpace(text))
			{
				ItemObject @object = MBObjectManager.Instance.GetObject<ItemObject>(text.Trim());
				if (@object != null)
				{
					return @object;
				}
			}
		}
		return null;
	}

	private static string Cult(ItemObject i)
	{
		return (i.Culture == null) ? string.Empty : i.Culture.StringId;
	}

	private static ItemObject Pick(CultureObject c, Func<ItemObject, bool> kind, int minTier, int maxTier, bool cheapest = false)
	{
		Func<IEnumerable<ItemObject>, ItemObject> func = delegate(IEnumerable<ItemObject> l)
		{
			List<ItemObject> list2 = l.OrderBy((ItemObject i) => i.Value).ToList();
			return (list2.Count == 0) ? null : ((!cheapest) ? list2[list2.Count / 2] : list2[0]);
		};
		List<ItemObject> list = All.Where(delegate(ItemObject i)
		{
			try
			{
				return kind(i) && (int)i.Tier >= minTier && (int)i.Tier <= maxTier;
			}
			catch
			{
				return false;
			}
		}).ToList();
		string cid = ((c == null) ? string.Empty : c.StringId);
		return func(list.Where((ItemObject i) => Cult(i) == cid)) ?? func(list);
	}

	private static ItemObject Boots(CultureObject c)
	{
		string cid = ((c == null) ? string.Empty : c.StringId);
		ItemObject itemObject = (from i in All
			where i.ItemType == ItemObject.ItemTypeEnum.LegArmor && Cult(i) == cid && i.StringId.Contains("boot") && i.ArmorComponent != null && i.ArmorComponent.LegArmor <= 22
			orderby i.ArmorComponent.LegArmor
			select i).FirstOrDefault();
		return itemObject ?? Id("strapped_leather_boots", "rhoynar_boots", "riverlands_boots", "leather_boots");
	}

	private static ItemObject Gambeson(CultureObject c)
	{
		string cid = ((c == null) ? string.Empty : c.StringId);
		return (from i in All
			where i.ItemType == ItemObject.ItemTypeEnum.BodyArmor && Cult(i) == cid && i.StringId.EndsWith("_gambeson") && !i.StringId.Contains("nightswatch")
			orderby i.StringId.Length
			select i).FirstOrDefault();
	}

	private static ItemObject Cloak(CultureObject c)
	{
		string cid = ((c == null) ? string.Empty : c.StringId);
		return (from i in All
			where i.ItemType == ItemObject.ItemTypeEnum.Cape && Cult(i) == cid && (i.StringId.EndsWith("_cape") || i.StringId.EndsWith("_cloak")) && i.ArmorComponent != null && i.ArmorComponent.ArmArmor == 0 && !i.StringId.StartsWith("nw_")
			orderby i.Value
			select i).FirstOrDefault();
	}

	public static Equipment[] Build(string start, CultureObject c, int origin)
	{
		Settings s = Cfg.S;
		bool flag = origin == 1 || origin == 3 || origin == 7;
		ItemObject itemObject = null;
		ItemObject itemObject2;
		if (start == "sellsword")
		{
			itemObject2 = Id(s.StartArmorSellsword, s.StartArmor);
		}
		else if ((start == "seat" && flag) || start == "landed")
		{
			itemObject2 = Gambeson(c) ?? Id(s.StartArmor);
			itemObject = Cloak(c);
		}
		else
		{
			itemObject2 = Id(s.StartArmor);
		}
		ItemObject itemObject3 = Boots(c);
		ItemObject itemObject4 = Id("leather_gloves");
		ItemObject itemObject5 = Pick(c, (ItemObject i) => i.ItemType == ItemObject.ItemTypeEnum.OneHandedWeapon && i.PrimaryWeapon != null && i.PrimaryWeapon.WeaponClass == WeaponClass.OneHandedSword, 2, 3);
		ItemObject itemObject6 = Pick(c, (ItemObject i) => i.ItemType == ItemObject.ItemTypeEnum.Shield, 1, 2);
		ItemObject itemObject7 = ((!string.IsNullOrWhiteSpace(s.StartHorse)) ? Id(s.StartHorse.Trim()) : null);
		ItemObject itemObject8 = null;
		Equipment equipment = new Equipment(Equipment.EquipmentType.Battle);
		Put(equipment, EquipmentIndex.WeaponItemBeginSlot, itemObject5);
		Put(equipment, EquipmentIndex.Weapon1, itemObject6);
		Put(equipment, EquipmentIndex.Body, itemObject2);
		Put(equipment, EquipmentIndex.Leg, itemObject3);
		Put(equipment, EquipmentIndex.Gloves, itemObject4);
		Put(equipment, EquipmentIndex.Cape, itemObject);
		Put(equipment, EquipmentIndex.ArmorItemEndSlot, itemObject7);
		Equipment equipment2 = new Equipment(Equipment.EquipmentType.Civilian);
		Put(equipment2, EquipmentIndex.WeaponItemBeginSlot, itemObject5);
		object i2;
		if (itemObject2 != null && itemObject2.IsCivilian)
		{
			i2 = itemObject2;
		}
		else
		{
			object obj = Id(s.StartArmor) as ItemObject;
			ItemObject itemObject9 = default(ItemObject);
			if (obj != null)
			{
				itemObject9 = (ItemObject)obj;
				obj = itemObject9;
			}
			i2 = ((obj == null || !itemObject9.IsCivilian) ? null : itemObject9);
		}
		Put(equipment2, EquipmentIndex.Body, (ItemObject)i2);
		Put(equipment2, EquipmentIndex.Leg, (itemObject3 == null || !itemObject3.IsCivilian) ? null : itemObject3);
		Put(equipment2, EquipmentIndex.Cape, (itemObject == null || !itemObject.IsCivilian) ? null : itemObject);
		Cfg.Log("Starting kit (" + start + "): " + string.Join(", ", from i in new ItemObject[7] { itemObject2, itemObject3, itemObject4, itemObject, itemObject5, itemObject6, itemObject7 }
			where i != null
			select i.Name.ToString()));
		return new Equipment[2] { equipment, equipment2 };
	}

	private static void Put(Equipment e, EquipmentIndex slot, ItemObject i)
	{
		if (i != null)
		{
			e[slot] = new EquipmentElement(i);
		}
	}

	public static void Apply(Equipment[] kit)
	{
		if (kit == null || !Cfg.S.StartOutfits)
		{
			return;
		}
		try
		{
			CharacterObject playerCharacter = CharacterObject.PlayerCharacter;
			Equipment equipment = playerCharacter.Equipment;
			bool flag = !kit[0][EquipmentIndex.ArmorItemEndSlot].IsEmpty;
			for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex < EquipmentIndex.NumEquipmentSetSlots; equipmentIndex++)
			{
				if ((equipmentIndex != EquipmentIndex.ArmorItemEndSlot && equipmentIndex != EquipmentIndex.HorseHarness) || flag)
				{
					equipment[equipmentIndex] = kit[0][equipmentIndex];
				}
			}
			Equipment firstCivilianEquipment = playerCharacter.FirstCivilianEquipment;
			for (EquipmentIndex equipmentIndex2 = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex2 < EquipmentIndex.NumEquipmentSetSlots; equipmentIndex2++)
			{
				if (!kit[1][equipmentIndex2].IsEmpty)
				{
					firstCivilianEquipment[equipmentIndex2] = kit[1][equipmentIndex2];
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("starting kit: " + ex.Message);
		}
	}

	public static void Preview(List<NarrativeMenuCharacter> chars, Equipment[] kit)
	{
		if (kit == null || chars == null || !Cfg.S.StartOutfits)
		{
			return;
		}
		try
		{
			MBEquipmentRoster mBEquipmentRoster = new MBEquipmentRoster();
			FieldInfo field = typeof(MBEquipmentRoster).GetField("_equipments", BindingFlags.Instance | BindingFlags.NonPublic);
			IList list = (field.GetValue(mBEquipmentRoster) as IList) ?? ((IList)Activator.CreateInstance(field.FieldType));
			list.Clear();
			list.Add(kit[0]);
			list.Add(kit[1]);
			field.SetValue(mBEquipmentRoster, list);
			foreach (NarrativeMenuCharacter @char in chars)
			{
				if (@char.IsHuman && @char.StringId == "player_age_selection_character")
				{
					@char.SetEquipment(mBEquipmentRoster);
					@char.SetRightHandItem((!kit[0][EquipmentIndex.WeaponItemBeginSlot].IsEmpty) ? kit[0][EquipmentIndex.WeaponItemBeginSlot].Item.StringId : string.Empty);
					@char.SetLeftHandItem(string.Empty);
				}
				else if (!@char.IsHuman)
				{
					EquipmentElement equipmentElement = kit[0][EquipmentIndex.ArmorItemEndSlot];
					EquipmentElement equipmentElement2 = kit[0][EquipmentIndex.HorseHarness];
					if (!equipmentElement.IsEmpty)
					{
						@char.SetHorseItemId(equipmentElement.Item.StringId);
						@char.SetHarnessItemId((!equipmentElement2.IsEmpty) ? equipmentElement2.Item.StringId : string.Empty);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("kit preview: " + ex.Message);
		}
	}
}
