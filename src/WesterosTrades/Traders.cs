using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Helpers;
using SandBox.Missions.AgentBehaviors;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace WesterosTrades;

public class Traders : CampaignBehaviorBase
{
	private class Purse : InventoryListener
	{
		private readonly Trader _t;

		public Purse(Trader t)
		{
			_t = t;
		}

		public override int GetGold()
		{
			return _t.Gold;
		}

		public override void SetGold(int gold)
		{
			_t.Gold = Math.Max(0, gold);
		}

		public override TextObject GetTraderName()
		{
			return new TextObject("{=!}" + _t.Label);
		}

		public override PartyBase GetOppositeParty()
		{
			return _t.Settlement?.Party;
		}

		public override void OnTransaction()
		{
		}
	}

	public static Traders I;

	private readonly Dictionary<string, Trader> _all = new Dictionary<string, Trader>();

	private readonly Dictionary<BasicCharacterObject, Trader> _byChar = new Dictionary<BasicCharacterObject, Trader>();

	private Dictionary<string, string> _saved = new Dictionary<string, string>();

	private readonly HashSet<Location> _reserved = new HashSet<Location>();

	private static readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();

	private static volatile Dictionary<string, string> _byCharId = new Dictionary<string, string>();

	private static volatile Dictionary<string, string> _notes = new Dictionary<string, string>();

	private bool _aii;

	private int _tries;

	private float _t;

	public static string OpenRequest;

	private static readonly MethodInfo SetName = typeof(BasicCharacterObject).GetMethod("SetName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(TextObject) }, null);

	private static readonly Dictionary<string, string[]> Tags = new Dictionary<string, string[]>
	{
		{
			"horse",
			new string[2] { "sp_horse_merchant", "npc_common" }
		},
		{
			"smith",
			new string[3] { "sp_blacksmith", "sp_weaponsmith", "npc_common" }
		},
		{
			"armorer",
			new string[3] { "sp_armorer", "sp_weaponsmith", "npc_common" }
		},
		{
			"merchant",
			new string[3] { "sp_merchant", "sp_shop_seller", "npc_common" }
		},
		{
			"worker",
			new string[3] { "sp_shop_seller", "sp_merchant", "npc_common" }
		}
	};

	private static readonly string[] Indoor = new string[3] { "npc_common", "sp_notable", "npc_common_limited" };

	private static List<ItemObject> _items;

	private static readonly HashSet<string> WesterosCultures = new HashSet<string>
	{
		"aserai", "battania", "crownlands", "dragonstone", "freefolk", "nightswatch", "reach", "river", "skagosi", "stormlands",
		"sturgia", "vale", "vlandia"
	};

	private static double Now => CampaignTime.Now.ToDays;

	public Traders()
	{
		I = this;
	}

	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, delegate
		{
			try
			{
				if (Settlement.CurrentSettlement != null)
				{
					Arrive(Settlement.CurrentSettlement);
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("session: " + ex.Message);
			}
		});
		CampaignEvents.SettlementEntered.AddNonSerializedListener(this, delegate(MobileParty p, Settlement s, Hero h)
		{
			if (p == MobileParty.MainParty && s != null)
			{
				Safe(delegate
				{
					Arrive(s);
				}, "arrive");
			}
		});
		CampaignEvents.OnSettlementLeftEvent.AddNonSerializedListener(this, delegate(MobileParty p, Settlement s)
		{
			if (p == MobileParty.MainParty && s != null)
			{
				Safe(delegate
				{
					Leave(s);
				}, "leave");
			}
		});
		CampaignEvents.LocationCharactersAreReadyToSpawnEvent.AddNonSerializedListener(this, delegate(Dictionary<string, int> unused)
		{
			Safe(delegate
			{
				Spawn(unused);
			}, "spawn");
		});
		CampaignEvents.OnBeforeSaveEvent.AddNonSerializedListener(this, delegate
		{
			Safe(Unreserve, "before save");
		});
		CampaignEvents.OnSaveOverEvent.AddNonSerializedListener(this, delegate
		{
			Safe(delegate
			{
				Settlement currentSettlement = Settlement.CurrentSettlement;
				if (currentSettlement != null)
				{
					Reserve(currentSettlement);
				}
			}, "after save");
		});
		CampaignEvents.TickEvent.AddNonSerializedListener(this, Tick);
	}

	private static void Safe(Action a, string what)
	{
		try
		{
			a();
		}
		catch (Exception ex)
		{
			Cfg.Log(what + ": " + ex);
		}
	}

	public override void SyncData(IDataStore dataStore)
	{
		string data = null;
		if (dataStore.IsSaving)
		{
			foreach (Trader value in _all.Values)
			{
				_saved[value.Key] = Pack(value);
			}
			data = string.Join("\n", _saved.Select((KeyValuePair<string, string> kv) => kv.Key + "\t" + kv.Value));
		}
		dataStore.SyncData("wtrades_state", ref data);
		if (!dataStore.IsLoading)
		{
			return;
		}
		_saved = new Dictionary<string, string>();
		_all.Clear();
		_byChar.Clear();
		if (string.IsNullOrEmpty(data))
		{
			return;
		}
		string[] array = data.Split('\n');
		foreach (string text in array)
		{
			int num = text.IndexOf('\t');
			if (num > 0)
			{
				_saved[text.Substring(0, num)] = text.Substring(num + 1).TrimEnd('\r');
			}
		}
	}

	private static string Pack(Trader t)
	{
		List<string> list = new List<string>();
		for (int i = 0; i < t.Stock.Count; i++)
		{
			ItemRosterElement elementCopyAtIndex = t.Stock.GetElementCopyAtIndex(i);
			if (!elementCopyAtIndex.IsEmpty && elementCopyAtIndex.Amount > 0 && elementCopyAtIndex.EquipmentElement.Item != null)
			{
				ItemModifier itemModifier = elementCopyAtIndex.EquipmentElement.ItemModifier;
				list.Add(elementCopyAtIndex.EquipmentElement.Item.StringId + "~" + ((itemModifier == null) ? string.Empty : itemModifier.StringId) + "*" + elementCopyAtIndex.Amount);
			}
		}
		return t.Gold + "\t" + t.Stocked.ToString("R", CultureInfo.InvariantCulture) + "\t" + string.Join(",", list);
	}

	private static void Unpack(Trader t, string s)
	{
		string[] array = s.Split('\t');
		if (array.Length < 3)
		{
			return;
		}
		if (int.TryParse(array[0], out var result))
		{
			t.Gold = result;
		}
		if (double.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			t.Stocked = result2;
		}
		t.Stock = new ItemRoster();
		string[] array2 = array[2].Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array2)
		{
			int num = text.LastIndexOf('*');
			int num2 = text.IndexOf('~');
			if (num > 0 && num2 > 0 && num2 <= num && int.TryParse(text.Substring(num + 1), out var result3) && result3 > 0)
			{
				ItemObject @object = MBObjectManager.Instance.GetObject<ItemObject>(text.Substring(0, num2));
				if (@object != null)
				{
					string text2 = text.Substring(num2 + 1, num - num2 - 1);
					ItemModifier itemModifier = ((text2.Length <= 0) ? null : MBObjectManager.Instance.GetObject<ItemModifier>(text2));
					t.Stock.AddToCounts(new EquipmentElement(@object, itemModifier), result3);
				}
			}
		}
	}

	public List<Trader> Of(Settlement s)
	{
		List<Trader> list = new List<Trader>();
		if (s == null || !Data.Places.TryGetValue(s.StringId, out var value))
		{
			return list;
		}
		int num = 0;
		for (int i = 0; i < value.Slots.Count; i++)
		{
			Slot slot = value.Slots[i];
			string key = s.StringId + ":" + i;
			if (!_all.TryGetValue(key, out var value2))
			{
				if (!Data.Trades.TryGetValue(slot.Trade, out var value3))
				{
					if (slot.Shop)
					{
						num++;
					}
					continue;
				}
				value2 = Make(s, slot, value3, key, (!slot.Shop) ? "center" : ("house_" + (num + 1)));
				if (value2 == null)
				{
					if (slot.Shop)
					{
						num++;
					}
					continue;
				}
				_all[key] = value2;
				_byChar[value2.Char] = value2;
				Snapshot();
			}
			if (slot.Shop)
			{
				num++;
			}
			if ((!slot.Shop || Cfg.S.Shops) && (slot.Shop || Cfg.S.Street))
			{
				list.Add(value2);
			}
		}
		return list;
	}

	private Trader Make(Settlement s, Slot slot, TradeDef def, string key, string loc)
	{
		int num = Hash(key);
		Trader trader = new Trader();
		trader.Key = key;
		trader.SettlementId = s.StringId;
		trader.Def = def;
		trader.Slot = slot;
		trader.HomeLoc = loc;
		trader.Loc = loc;
		trader.Seed = num;
		Trader trader2 = trader;
		trader2.Female = slot.OwnName.Length == 0 && Math.Abs(num % 100) < def.FemalePct;
		trader2.Label = ((slot.OwnName.Length <= 0) ? def.Name : slot.OwnName);
		trader2.PersonalName = ((slot.OwnName.Length <= 0) ? Names.Pick((s.Culture == null) ? string.Empty : s.Culture.StringId, trader2.Female, num) : slot.OwnName);
		trader2.Char = Character(s, def, trader2.Female, trader2.Label);
		if (trader2.Char == null)
		{
			Cfg.Log(string.Concat("No townsfolk to make a ", def.Name, " of at ", s.Name, "."));
			return null;
		}
		if (_saved.TryGetValue(key, out var value))
		{
			Unpack(trader2, value);
		}
		return trader2;
	}

	private static CharacterObject Character(Settlement s, TradeDef def, bool female, string label)
	{
		CultureObject culture = s.Culture;
		CharacterObject characterObject = null;
		try
		{
			if (culture != null)
			{
				characterObject = (female ? culture.Townswoman : (def.Look switch
				{
					"horse" => culture.HorseMerchant, 
					"smith" => culture.Blacksmith, 
					"armorer" => culture.Armorer ?? culture.Blacksmith, 
					"merchant" => culture.Merchant ?? culture.ShopWorker, 
					_ => culture.ShopWorker ?? culture.Merchant, 
				}));
				if (characterObject == null)
				{
					characterObject = ((!female) ? culture.Townsman : culture.Townswoman);
				}
				if (characterObject == null)
				{
					characterObject = culture.Townsman ?? culture.ShopWorker;
				}
			}
			if (characterObject == null)
			{
				return null;
			}
			CharacterObject characterObject2 = CharacterObject.CreateFrom(characterObject);
			if (SetName != null)
			{
				SetName.Invoke(characterObject2, new object[1]
				{
					new TextObject("{=!}" + label)
				});
			}
			return characterObject2;
		}
		catch (Exception ex)
		{
			Cfg.Log(string.Concat("make ", label, " at ", s.Name, ": ", ex.Message));
			return null;
		}
	}

	private static int Hash(string s)
	{
		int num = -2128831035;
		foreach (char c in s)
		{
			num = (num ^ c) * 16777619;
		}
		return num & 0x7FFFFFFF;
	}

	public static string ShopName(Trader t)
	{
		return (t.Slot.OwnName.Length <= 0) ? t.Def.Shop : (t.Slot.OwnName + "'s Shop");
	}

	private void Arrive(Settlement s)
	{
		List<Trader> list = Of(s);
		if (list.Count == 0)
		{
			return;
		}
		foreach (Trader item in list)
		{
			Restock(item);
		}
		Reserve(s);
		Snapshot();
	}

	private void Leave(Settlement s)
	{
		foreach (Trader item in Of(s))
		{
			if (item.LC == null)
			{
				continue;
			}
			try
			{
				Location location = ((s.LocationComplex == null) ? null : s.LocationComplex.GetLocationWithId(item.Loc));
				if (location != null && location.ContainsCharacter(item.LC))
				{
					location.RemoveLocationCharacter(item.LC);
				}
			}
			catch
			{
			}
			item.LC = null;
		}
		Unreserve();
	}

	private void Reserve(Settlement s)
	{
		if (!Cfg.S.Shops || s.LocationComplex == null)
		{
			return;
		}
		foreach (Trader item in from x in Of(s)
			where x.Slot.Shop
			select x)
		{
			item.Loc = item.HomeLoc;
			Location locationWithId = s.LocationComplex.GetLocationWithId(item.HomeLoc);
			if (locationWithId == null)
			{
				item.Loc = "center";
			}
			else if (!_reserved.Contains(locationWithId) && Shut(s, locationWithId, out var why))
			{
				item.Loc = "center";
				Cfg.Log(string.Concat(item.HomeLoc, " at ", s.Name, " can't be entered (", why, ") - the ", item.Label, " trades in the square."));
			}
			else if (locationWithId.IsReserved && !_reserved.Contains(locationWithId))
			{
				item.Loc = "center";
				Cfg.Log(string.Concat(item.HomeLoc, " at ", s.Name, " is someone else's - the ", item.Label, " trades in the square."));
			}
			else if (!_reserved.Contains(locationWithId))
			{
				try
				{
					locationWithId.ReserveLocation(new TextObject("{=!}" + ShopName(item)), new TextObject("{=!}" + ShopName(item)));
					if (!locationWithId.CanPlayerEnter())
					{
						locationWithId.RemoveReservation();
						item.Loc = "center";
						Cfg.Log(string.Concat(item.HomeLoc, " at ", s.Name, " can't be entered (the game doesn't let the player in) - the ", item.Label, " trades in the square."));
					}
					else
					{
						_reserved.Add(locationWithId);
						Cfg.Log(string.Concat(item.HomeLoc, " at ", s.Name, " is the ", item.Label, "'s shop."));
					}
				}
				catch (Exception ex)
				{
					item.Loc = "center";
					Cfg.Log("reserve " + item.HomeLoc + ": " + ex.Message);
				}
			}
		}
	}

	// A house door can only be a shop if the player can actually walk through it.
	private static bool Shut(Settlement s, Location l, out string why)
	{
		why = string.Empty;
		try
		{
			int num = ((s.Town == null) ? 1 : s.Town.GetWallLevel());
			string sceneName = l.GetSceneName(num);
			if (string.IsNullOrEmpty(sceneName) && l.GetSceneCount() > 0)
			{
				sceneName = l.GetSceneName(Math.Max(0, Math.Min(num, l.GetSceneCount()) - 1));
			}
			if (string.IsNullOrEmpty(sceneName))
			{
				why = "no interior scene in this town";
				return true;
			}
		}
		catch (Exception ex)
		{
			why = ex.Message;
			return true;
		}
		return false;
	}

	private void Unreserve()
	{
		foreach (Location item in _reserved.ToList())
		{
			try
			{
				item.RemoveReservation();
			}
			catch
			{
			}
		}
		_reserved.Clear();
	}

	private void Spawn(Dictionary<string, int> unused)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		Location loc = ((CampaignMission.Current == null) ? null : CampaignMission.Current.Location);
		if (currentSettlement == null || loc == null)
		{
			return;
		}
		List<Trader> list = Of(currentSettlement);
		if (list.Count == 0)
		{
			return;
		}
		if (loc.StringId == "center")
		{
			Reserve(currentSettlement);
		}
		Dictionary<string, int> free = ((unused == null) ? new Dictionary<string, int>() : new Dictionary<string, int>(unused));
		int num = 0;
		foreach (Trader item in list.Where((Trader x) => x.Loc == loc.StringId))
		{
			Restock(item);
			if (item.LC == null || !loc.ContainsCharacter(item.LC))
			{
				string[] value;
				if (loc.StringId != "center")
				{
					value = Indoor;
				}
				else if (!Tags.TryGetValue(item.Def.Look, out value))
				{
					value = Tags["worker"];
				}
				int value3;
				string text = value.FirstOrDefault((string x) => free.TryGetValue(x, out value3) && value3 > 0) ?? "npc_common";
				if (free.TryGetValue(text, out var value2))
				{
					free[text] = value2 - 1;
				}
				LocationCharacter locationCharacter = MakeLC(item, text);
				if (locationCharacter != null)
				{
					loc.AddCharacter(locationCharacter);
					item.LC = locationCharacter;
					num++;
				}
			}
		}
		if (num > 0)
		{
			Cfg.Log(string.Concat(currentSettlement.Name, " (", loc.StringId, "): ", num, " traders."));
		}
	}

	private static LocationCharacter MakeLC(Trader t, string tag)
	{
		try
		{
			CharacterObject @char = t.Char;
			Monster monsterWithSuffix = FaceGen.GetMonsterWithSuffix(@char.Race, "_settlement");
			AgentData agentData = new AgentData(new SimpleAgentOrigin(@char)).Monster(monsterWithSuffix).BodyProperties(@char.GetBodyProperties(@char.FirstCivilianEquipment, t.Seed)).IsFemale(@char.IsFemale)
				.CivilianEquipment(civilianEquipment: true);
			return new LocationCharacter(agentData, BehaviorSets.AddFixedCharacterBehaviors, tag, fixedLocation: true, LocationCharacter.CharacterRelations.Neutral, null, useCivilianEquipment: true);
		}
		catch (Exception ex)
		{
			Cfg.Log("spawn " + t.Label + ": " + ex.Message);
			return null;
		}
	}

	private static List<ItemObject> Items()
	{
		if (_items != null)
		{
			return _items;
		}
		_items = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
			where i != null && !i.NotMerchandise && i.Value > 0 && !i.IsCraftedByPlayer && i.StringId != null && i.StringId.IndexOf("test", StringComparison.OrdinalIgnoreCase) < 0 && i.StringId.IndexOf("dummy", StringComparison.OrdinalIgnoreCase) < 0
			select i).ToList();
		Cfg.Log("Goods to choose from: " + _items.Count + " items.");
		return _items;
	}

	private void Restock(Trader t)
	{
		if (Now - t.Stocked < (double)Cfg.S.RestockDays && t.Stocked > -999.0)
		{
			return;
		}
		bool flag = t.Stocked <= -999.0;
		Settlement settlement = t.Settlement;
		if (settlement == null)
		{
			return;
		}
		ItemRoster itemRoster = new ItemRoster();
		if (!flag)
		{
			for (int i = 0; i < t.Stock.Count; i++)
			{
				ItemRosterElement elementCopyAtIndex = t.Stock.GetElementCopyAtIndex(i);
				if (elementCopyAtIndex.Amount / 2 > 0)
				{
					itemRoster.AddToCounts(elementCopyAtIndex.EquipmentElement, elementCopyAtIndex.Amount / 2);
				}
			}
		}
		int maxTier = TierCap(settlement);
		string cul = ((settlement.Culture == null) ? string.Empty : settlement.Culture.StringId);
		foreach (StockGroup g in t.Def.Groups)
		{
			List<ItemObject> cand = (from it in Items()
				where g.Fits(it.Type.ToString(), it.StringId, (it.ItemCategory == null) ? string.Empty : it.ItemCategory.StringId, (!(it.Name != null)) ? string.Empty : it.Name.ToString(), (int)it.Tier, it.IsCivilian, maxTier)
				select it).ToList();
			int n = Math.Max(1, (int)Math.Round((float)g.Kinds * Cfg.S.StockScale));
			foreach (ItemObject item in Pick(cand, n, (ItemObject x) => Weight(x, cul, g.Local)))
			{
				itemRoster.AddToCounts(item, MBRandom.RandomInt(g.QMin, g.QMax + 1));
			}
		}
		t.Stock = itemRoster;
		float num = 1f;
		try
		{
			num = ((!settlement.IsCastle) ? Math.Max(0.5f, Math.Min(1.6f, settlement.Town.Prosperity / 4000f)) : 0.6f);
		}
		catch
		{
		}
		int num2 = (int)((float)t.Def.Gold * Cfg.S.PurseScale * num);
		t.Gold = ((!flag) ? Math.Max(t.Gold, (int)((float)num2 * 0.7f)) : num2);
		t.Stocked = Now;
		t.Notes = NotesFor(t);
		if (t.Stock.Count == 0)
		{
			Cfg.Log(string.Concat("The ", t.Label, " at ", settlement.Name, " found nothing to sell (no items match the trade in traders.txt)."));
		}
	}

	private static int TierCap(Settlement s)
	{
		if (s.IsCastle)
		{
			return 3;
		}
		float num = 3000f;
		try
		{
			num = s.Town.Prosperity;
		}
		catch
		{
		}
		return (num < 1500f) ? 2 : ((num < 3000f) ? 3 : ((!(num < 5000f)) ? 5 : 4));
	}

	private static float Weight(ItemObject it, string cul, bool local)
	{
		string text = ((it.Culture == null) ? null : it.Culture.StringId);
		if (text == null)
		{
			return 1.5f;
		}
		if (text == cul)
		{
			return (!local) ? 3f : 8f;
		}
		if (WesterosCultures.Contains(text))
		{
			return (!local) ? 1f : 0.6f;
		}
		return (!local) ? 0.3f : 0.1f;
	}

	private static IEnumerable<ItemObject> Pick(List<ItemObject> cand, int n, Func<ItemObject, float> w)
	{
		List<KeyValuePair<ItemObject, float>> pool = cand.Select((ItemObject x) => new KeyValuePair<ItemObject, float>(x, Math.Max(0.01f, w(x)))).ToList();
		for (int i = 0; i < n; i++)
		{
			if (pool.Count <= 0)
			{
				break;
			}
			float sum = pool.Sum((KeyValuePair<ItemObject, float> x) => x.Value);
			float r = MBRandom.RandomFloat * sum;
			int idx;
			for (idx = 0; idx < pool.Count - 1; idx++)
			{
				r -= pool[idx].Value;
				if (r <= 0f)
				{
					break;
				}
			}
			yield return pool[idx].Key;
			pool.RemoveAt(idx);
		}
	}

	public void OpenTrade(Trader t)
	{
		Settlement s = t.Settlement;
		if (s == null)
		{
			return;
		}
		Restock(t);
		InventoryState inventoryState = Game.Current.GameStateManager.CreateState<InventoryState>();
		inventoryState.InventoryMode = InventoryScreenHelper.InventoryMode.Trade;
		InventoryLogic inventoryLogic = new InventoryLogic(s.Party);
		IMarketData marketData = null;
		try
		{
			marketData = ((s.Town == null) ? null : s.Town.MarketData);
		}
		catch
		{
		}
		if (marketData == null)
		{
			Settlement settlement = (from x in Settlement.All
				where x.IsTown && x.Town != null
				orderby x.GetPosition2D.DistanceSquared(s.GetPosition2D)
				select x).FirstOrDefault();
			if (settlement != null)
			{
				marketData = settlement.Town.MarketData;
			}
		}
		if (marketData == null)
		{
			Cfg.Log(string.Concat("No market to price goods at ", s.Name, "."));
			return;
		}
		inventoryLogic.Initialize(t.Stock, PartyBase.MainParty.ItemRoster, PartyBase.MainParty.MemberRoster, isTrading: true, isSpecialActionsPermitted: true, CharacterObject.PlayerCharacter, InventoryScreenHelper.InventoryCategoryType.All, marketData, useBasePrices: false, inventoryState.InventoryMode, new TextObject("{=!}" + t.Label + ((t.Slot.OwnName.Length <= 0) ? (" (" + t.PersonalName + ")") : string.Empty)));
		inventoryLogic.SetInventoryListener(new Purse(t));
		inventoryState.InventoryLogic = inventoryLogic;
		inventoryState.DoneLogicExtrasDelegate = delegate
		{
			t.Notes = NotesFor(t);
			Snapshot();
		};
		Game.Current.GameStateManager.PushState(inventoryState);
	}

	public Trader ByChar(BasicCharacterObject c)
	{
		Trader value;
		return (c == null || !_byChar.TryGetValue(c, out value)) ? null : value;
	}

	public Trader ByKey(string key)
	{
		Trader value;
		return (key == null || !_all.TryGetValue(key, out value)) ? null : value;
	}

	private static string NotesFor(Trader t)
	{
		Settlement settlement = t.Settlement;
		string text = ((!t.Female) ? "He" : "She");
		string value = ((!t.Female) ? "his" : "her");
		List<string> list = new List<string>();
		for (int i = 0; i < t.Stock.Count; i++)
		{
			if (list.Count >= 8)
			{
				break;
			}
			ItemRosterElement elementCopyAtIndex = t.Stock.GetElementCopyAtIndex(i);
			if (elementCopyAtIndex.Amount > 0 && elementCopyAtIndex.EquipmentElement.Item != null)
			{
				list.Add(elementCopyAtIndex.EquipmentElement.Item.Name.ToString());
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(t.PersonalName).Append((t.Slot.OwnName.Length <= 0) ? (", the " + t.Def.Name.ToLowerInvariant()) : (", " + t.Def.Name.ToLowerInvariant())).Append(" - smallfolk, ")
			.Append(text.ToLowerInvariant())
			.Append(" ")
			.Append(t.Where)
			.Append(". ");
		stringBuilder.Append(text).Append(" sells what a ").Append(t.Def.Name.ToLowerInvariant())
			.Append(" sells")
			.Append((list.Count <= 0) ? string.Empty : (" - today: " + string.Join(", ", list)))
			.Append(". ");
		stringBuilder.Append(text).Append(" knows ").Append(value)
			.Append(" trade and ")
			.Append(value)
			.Append(" town, speaks plainly, is proud of good work and haggles a little; prices are the town's.");
		if (t.Slot.OwnName == "Tobho Mott")
		{
			stringBuilder.Append(" A master armourer of the Street of Steel, trained in Qohor; he can fold Valyrian-style steel and colour it, and charges accordingly.");
		}
		if (t.Slot.OwnName == "Mikken")
		{
			stringBuilder.Append(" Smith of Winterfell, in the service of House Stark.");
		}
		if (t.Slot.OwnName == "Donal Noye")
		{
			stringBuilder.Append(" The one-armed armourer of Castle Black, a man of the Night's Watch who once smithed for Robert Baratheon.");
		}
		return stringBuilder.ToString();
	}

	private void Snapshot()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>();
		foreach (Trader value in _all.Values)
		{
			if (value.Char != null && value.Char.StringId != null)
			{
				dictionary[value.Char.StringId] = value.Key;
				if (Cfg.S.AiNotes)
				{
					dictionary2[value.Char.StringId] = ((!string.IsNullOrEmpty(value.Notes)) ? value.Notes : NotesFor(value));
				}
			}
		}
		_byCharId = dictionary;
		_notes = dictionary2;
	}

	public static string KeyForCharId(string id)
	{
		string value;
		return (id == null || !_byCharId.TryGetValue(id, out value)) ? null : value;
	}

	public static string NotesForCharId(string id)
	{
		string value;
		return (id == null || !_notes.TryGetValue(id, out value)) ? null : value;
	}

	private void Tick(float dt)
	{
		try
		{
			Pump();
			if (_aii || (_t += dt) < 2f)
			{
				return;
			}
			_t = 0f;
			if (_tries++ > 60)
			{
				_aii = true;
				Cfg.Log("AI Influence never became ready: the traders trade, but AI Influence won't know them.");
			}
			else if (!Aii.Loaded)
			{
				if (_tries > 5)
				{
					_aii = true;
				}
			}
			else if (Aii.Register())
			{
				_aii = true;
				Cfg.Log("AI Influence: traders known by name and trade; show_wares offered.");
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("tick: " + ex.Message);
		}
	}

	public static void Later(Action a)
	{
		Pending.Enqueue(a);
	}

	public static void Pump()
	{
		int num = 0;
		Action result;
		while (num++ < 8 && Pending.TryDequeue(out result))
		{
			try
			{
				result();
			}
			catch (Exception ex)
			{
				Cfg.Log("later: " + ex);
			}
		}
	}
}
