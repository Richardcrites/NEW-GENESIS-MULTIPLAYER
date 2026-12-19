using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace Tourneys;

public static class Gear
{
	private static List<ItemObject> _lances;

	private static List<ItemObject> _shields;

	private static List<ItemObject> _horses;

	private static bool Couch(ItemObject i)
	{
		try
		{
			return i != null && i.WeaponComponent != null && i.WeaponComponent.Weapons.Any((WeaponComponentData w) => (w.ItemUsage ?? string.Empty).IndexOf("couch", StringComparison.OrdinalIgnoreCase) >= 0);
		}
		catch
		{
			return false;
		}
	}

	public static ItemObject Lance(CharacterObject c, Settlement s)
	{
		try
		{
			foreach (Equipment battleEquipment in c.BattleEquipments)
			{
				for (int i = 0; i < 4; i++)
				{
					ItemObject item = battleEquipment[i].Item;
					if (Couch(item))
					{
						return item;
					}
				}
			}
		}
		catch
		{
		}
		List<ItemObject> source = Lances();
		CultureObject cul = s?.Culture;
		return (from x in source
			where x.Culture == cul
			orderby x.Tier
			select x).FirstOrDefault() ?? source.OrderBy((ItemObject x) => x.Tier).FirstOrDefault();
	}

	private static List<ItemObject> Lances()
	{
		return _lances ?? (_lances = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
			where i.Type == ItemObject.ItemTypeEnum.Polearm && Couch(i)
			select i).ToList());
	}

	private static List<ItemObject> Shields()
	{
		return _shields ?? (_shields = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
			where i.Type == ItemObject.ItemTypeEnum.Shield
			select i).ToList());
	}

	private static List<ItemObject> Horses()
	{
		return _horses ?? (_horses = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
			where i.Type == ItemObject.ItemTypeEnum.Horse && i.StringId.IndexOf("chariot", StringComparison.OrdinalIgnoreCase) < 0 && i.StringId.IndexOf("camel", StringComparison.OrdinalIgnoreCase) < 0 && !i.NotMerchandise
			select i).ToList());
	}

	public static Equipment ForJoust(CharacterObject c, Equipment own, Settlement s)
	{
		Equipment equipment = ((own == null) ? new Equipment(Equipment.EquipmentType.Battle) : own.Clone());
		ItemObject itemObject = Lance(c, s);
		EquipmentElement value = default(EquipmentElement);
		for (int i = 0; i < 4; i++)
		{
			ItemObject item = equipment[i].Item;
			if (item != null && item.Type == ItemObject.ItemTypeEnum.Shield && value.Item == null)
			{
				value = equipment[i];
			}
		}
		if (value.Item == null)
		{
			ItemObject itemObject2 = (from x in Shields()
				where x.Culture == ((s == null) ? null : s.Culture)
				orderby x.Tier
				select x).FirstOrDefault() ?? Shields().FirstOrDefault();
			if (itemObject2 != null)
			{
				value = new EquipmentElement(itemObject2);
			}
		}
		for (int j = 0; j < 4; j++)
		{
			equipment[j] = default(EquipmentElement);
		}
		if (itemObject != null)
		{
			equipment[0] = new EquipmentElement(itemObject);
		}
		if (value.Item != null)
		{
			equipment[1] = value;
		}
		if (equipment[EquipmentIndex.ArmorItemEndSlot].Item == null)
		{
			CultureObject cul = ((s == null) ? null : s.Culture);
			ItemObject itemObject3 = (from x in Horses()
				where x.Culture == cul && x.Tier >= ItemObject.ItemTiers.Tier2
				orderby Math.Abs((int)(x.Tier - 3))
				select x).FirstOrDefault() ?? (from x in Horses()
				orderby Math.Abs((int)(x.Tier - 3))
				select x).FirstOrDefault();
			if (itemObject3 != null)
			{
				equipment[EquipmentIndex.ArmorItemEndSlot] = new EquipmentElement(itemObject3);
			}
		}
		return equipment;
	}

	public static Equipment ForMelee(Equipment own)
	{
		Equipment equipment = ((own == null) ? new Equipment(Equipment.EquipmentType.Battle) : own.Clone());
		for (int i = 0; i < 4; i++)
		{
			ItemObject item = equipment[i].Item;
			if (item != null && (item.Type == ItemObject.ItemTypeEnum.Bow || item.Type == ItemObject.ItemTypeEnum.Crossbow || item.Type == ItemObject.ItemTypeEnum.Arrows || item.Type == ItemObject.ItemTypeEnum.Bolts || item.Type == ItemObject.ItemTypeEnum.Thrown))
			{
				equipment[i] = default(EquipmentElement);
			}
		}
		equipment[EquipmentIndex.ArmorItemEndSlot] = default(EquipmentElement);
		equipment[EquipmentIndex.HorseHarness] = default(EquipmentElement);
		return equipment;
	}
}
