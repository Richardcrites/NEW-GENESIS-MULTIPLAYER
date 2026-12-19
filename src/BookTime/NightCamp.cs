using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace BookTime;

public static class NightCamp
{
	private class Threats
	{
		private readonly float _r;

		private readonly Dictionary<long, List<MobileParty>> _cells = new Dictionary<long, List<MobileParty>>();

		public Threats(float r)
		{
			_r = r;
			if (r <= 0f)
			{
				return;
			}
			foreach (MobileParty item in MobileParty.All)
			{
				try
				{
					if (item != null && item.IsActive && item.MapFaction != null && item.CurrentSettlement == null && (item.IsLordParty || item.IsBandit) && (item.Army == null || item.Army.LeaderParty == item))
					{
						Vec2 getPosition2D = item.GetPosition2D;
						long key = Key((int)Math.Floor(getPosition2D.x / r), (int)Math.Floor(getPosition2D.y / r));
						if (!_cells.TryGetValue(key, out var value))
						{
							value = (_cells[key] = new List<MobileParty>());
						}
						value.Add(item);
					}
				}
				catch
				{
				}
			}
		}

		private static long Key(int x, int y)
		{
			return ((long)x << 32) ^ (uint)y;
		}

		private static float Strength(MobileParty p)
		{
			try
			{
				return (p.Army == null || p.Army.LeaderParty != p) ? p.Party.EstimatedStrength : p.Army.EstimatedStrength;
			}
			catch
			{
				return 0f;
			}
		}

		public bool Danger(MobileParty me)
		{
			if (_r <= 0f || me == null || me.MapFaction == null)
			{
				return false;
			}
			Vec2 getPosition2D = me.GetPosition2D;
			int num = (int)Math.Floor(getPosition2D.x / _r);
			int num2 = (int)Math.Floor(getPosition2D.y / _r);
			float num3 = Strength(me);
			float num4 = _r * _r;
			for (int i = -1; i <= 1; i++)
			{
				for (int j = -1; j <= 1; j++)
				{
					if (!_cells.TryGetValue(Key(num + i, num2 + j), out var value))
					{
						continue;
					}
					foreach (MobileParty item in value)
					{
						if (item == me || item.MapFaction == null || item.GetPosition2D.DistanceSquared(getPosition2D) > num4)
						{
							continue;
						}
						bool flag;
						try
						{
							flag = FactionManager.IsAtWarAgainstFaction(item.MapFaction, me.MapFaction);
						}
						catch
						{
							flag = false;
						}
						if (flag)
						{
							if (item.IsLordParty)
							{
								return true;
							}
							if (Strength(item) > num3 * 0.6f)
							{
								return true;
							}
						}
					}
				}
			}
			return false;
		}
	}

	private static Dictionary<string, CampRecord> _camped = new Dictionary<string, CampRecord>();

	private static readonly HashSet<string> _rodeOn = new HashSet<string>();

	private static readonly HashSet<string> _ever = new HashSet<string>();

	private static readonly HashSet<string> _stirred = new HashSet<string>();

	private static int _nightKey = -1;

	private static bool _meCamped;

	private static bool _meRodeOn;

	private static CampRecord _me;

	private static string _hostId = string.Empty;

	private static readonly AiBehavior[] Travelling = new AiBehavior[3]
	{
		AiBehavior.GoToSettlement,
		AiBehavior.GoToPoint,
		AiBehavior.PatrolAroundPoint
	};

	private static readonly AiBehavior[] Urgent = new AiBehavior[8]
	{
		AiBehavior.EngageParty,
		AiBehavior.FleeToPoint,
		AiBehavior.FleeToGate,
		AiBehavior.FleeToParty,
		AiBehavior.AssaultSettlement,
		AiBehavior.RaidSettlement,
		AiBehavior.BesiegeSettlement,
		AiBehavior.DefendSettlement
	};

	private static readonly Dictionary<string, int> _why = new Dictionary<string, int>();

	private static bool _counting;

	private static bool _wk = AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "WesterosKings");

	private static Dictionary<string, MobileParty> _index;

	private static double _indexAt = -1.0;

	private static Settings S => Cfg.S;

	public static int Count => _camped.Count;

	public static bool IsNight(float h)
	{
		int campFromHour = S.CampFromHour;
		int campBreakHour = S.CampBreakHour;
		if (campFromHour == campBreakHour)
		{
			return false;
		}
		return (campFromHour > campBreakHour) ? (h >= (float)campFromHour || h < (float)campBreakHour) : (h >= (float)campFromHour && h < (float)campBreakHour);
	}

	private static int NightKey()
	{
		int num = (int)Math.Floor(CampaignTime.Now.ToDays);
		float currentHourInDay = CampaignTime.Now.CurrentHourInDay;
		return (S.CampFromHour <= S.CampBreakHour || !(currentHourInDay < (float)S.CampBreakHour)) ? num : (num - 1);
	}

	public static void Hourly()
	{
		if (Campaign.Current == null)
		{
			return;
		}
		if (!S.NightCamps)
		{
			if (_camped.Count > 0 || _meCamped)
			{
				Dawn(firstLight: false);
			}
			return;
		}
		float currentHourInDay = CampaignTime.Now.CurrentHourInDay;
		if (!IsNight(currentHourInDay))
		{
			if (_camped.Count > 0 || _meCamped)
			{
				Dawn(firstLight: true);
			}
			_rodeOn.Clear();
			_meRodeOn = false;
			_stirred.Clear();
			return;
		}
		int num = NightKey();
		bool lastHour = !IsNight((currentHourInDay + 1f) % 24f);
		_counting = num != _nightKey;
		_why.Clear();
		if (num != _nightKey)
		{
			_nightKey = num;
			_rodeOn.Clear();
			_meRodeOn = false;
		}
		Threats threats = new Threats(S.CampDangerRange);
		foreach (CampRecord item in _camped.Values.ToList())
		{
			MobileParty mobileParty = Find(item.Id);
			if (mobileParty == null)
			{
				_camped.Remove(item.Id);
			}
			else
			{
				if (!mobileParty.IsActive)
				{
					continue;
				}
				if (mobileParty.MapEvent != null || mobileParty.SiegeEvent != null || mobileParty.CurrentSettlement != null || (mobileParty.Army != null && mobileParty.Army.LeaderParty != mobileParty) || threats.Danger(mobileParty))
				{
					Release(item, mobileParty);
					_camped.Remove(item.Id);
					_rodeOn.Add(item.Id);
					if (item.Id == _hostId)
					{
						Host("breaks camp - there's danger near");
					}
					continue;
				}
				if (_stirred.Contains(item.Id))
				{
					continue;
				}
				if (lastHour && NeedsThink(item))
				{
					Stir(mobileParty);
					_stirred.Add(item.Id);
					continue;
				}
				try
				{
					if (!mobileParty.Ai.DoNotMakeNewDecisions || mobileParty.DefaultBehavior != 0)
					{
						mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
						mobileParty.SetMoveModeHold();
					}
				}
				catch
				{
				}
			}
		}
		MobileParty mobileParty2 = HostParty();
		_hostId = ((mobileParty2 == null) ? string.Empty : mobileParty2.StringId);
		if (S.CampEveryLord)
		{
			foreach (MobileParty item2 in MobileParty.AllLordParties.ToList())
			{
				TryCamp(item2, threats, mobileParty2 != null && item2 == mobileParty2);
			}
		}
		else if (S.CampYourHost && mobileParty2 != null)
		{
			TryCamp(mobileParty2, threats, isHost: true);
		}
		if (S.CampYourParty)
		{
			MeAtNight(threats);
		}
		if (_counting)
		{
			Report();
			_counting = false;
		}
	}

	private static bool TryCamp(MobileParty p, Threats threats, bool isHost)
	{
		string text = Why(p, threats, isHost);
		Tally(text);
		return text == null;
	}

	private static string Why(MobileParty p, Threats threats, bool isHost)
	{
		try
		{
			if (p == null || p == MobileParty.MainParty || !p.IsActive || p.LeaderHero == null)
			{
				return "not a lord's party on the map";
			}
			if (_camped.ContainsKey(p.StringId))
			{
				return "already camped";
			}
			if (_rodeOn.Contains(p.StringId))
			{
				return "riding on tonight";
			}
			if (p.Army != null && p.Army.LeaderParty != p)
			{
				return "in an army (its leader decides)";
			}
			if (p.CurrentSettlement != null)
			{
				return "in a town or castle";
			}
			if (p.MapEvent != null || p.SiegeEvent != null || p.BesiegedSettlement != null)
			{
				return "fighting or besieging";
			}
			try
			{
				if (p.IsCurrentlyAtSea)
				{
					return "at sea";
				}
			}
			catch
			{
			}
			if (!p.IsMoving)
			{
				return "standing still";
			}
			if (!Travelling.Contains(p.DefaultBehavior))
			{
				return "busy: " + p.DefaultBehavior;
			}
			if (Urgent.Contains(p.ShortTermBehavior))
			{
				return "busy: " + p.ShortTermBehavior;
			}
			bool doNotMakeNewDecisions = p.Ai.DoNotMakeNewDecisions;
			if (doNotMakeNewDecisions && !Occasions.Riding(p.StringId))
			{
				return "held by another mod";
			}
			if (NearlyThere(p))
			{
				return "nearly there";
			}
			if (threats.Danger(p))
			{
				_rodeOn.Add(p.StringId);
				return "enemies near";
			}
			CampRecord campRecord = new CampRecord();
			campRecord.Id = p.StringId;
			campRecord.WasLocked = doNotMakeNewDecisions;
			CampRecord campRecord2 = campRecord;
			if (p.DefaultBehavior == AiBehavior.GoToSettlement && p.TargetSettlement != null)
			{
				campRecord2.TargetSettlement = p.TargetSettlement.StringId;
			}
			else if (p.DefaultBehavior == AiBehavior.GoToPoint)
			{
				Vec2 vec = p.TargetPosition.ToVec2();
				campRecord2.HasPoint = true;
				campRecord2.X = vec.x;
				campRecord2.Y = vec.y;
			}
			p.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
			p.SetMoveModeHold();
			_camped[p.StringId] = campRecord2;
			_ever.Add(p.StringId);
			if (isHost)
			{
				Host("makes camp near " + Near(p) + " for the night");
			}
			return null;
		}
		catch (Exception ex)
		{
			Cfg.Log("camp " + ((p == null) ? "?" : p.StringId) + ": " + ex.Message);
			return "error: " + ex.GetType().Name;
		}
	}

	private static void Tally(string why)
	{
		if (_counting)
		{
			string key = why ?? "camped";
			_why.TryGetValue(key, out var value);
			_why[key] = value + 1;
		}
	}

	private static void Report()
	{
		if (_why.Count != 0)
		{
			Cfg.Log("Night falls (" + CampaignTime.Now.ToString() + "): " + string.Join(", ", from x in _why
				orderby x.Value descending
				select x.Key + " " + x.Value) + ".");
			_why.Clear();
		}
	}

	private static bool NearlyThere(MobileParty p)
	{
		if (S.CampPushOn <= 0f)
		{
			return false;
		}
		Vec2 getPosition2D = p.GetPosition2D;
		if (p.DefaultBehavior == AiBehavior.GoToSettlement && p.TargetSettlement != null)
		{
			return p.TargetSettlement.GetPosition2D.Distance(getPosition2D) < S.CampPushOn;
		}
		if (p.DefaultBehavior == AiBehavior.GoToPoint)
		{
			try
			{
				return p.TargetPosition.ToVec2().Distance(getPosition2D) < S.CampPushOn * 0.5f;
			}
			catch
			{
			}
		}
		return false;
	}

	private static bool NeedsThink(CampRecord rec)
	{
		try
		{
			if (Occasions.RidingTo(rec.Id) != null)
			{
				return false;
			}
			Settlement settlement = ((rec.WasLocked || rec.TargetSettlement.Length <= 0) ? null : Settlement.Find(rec.TargetSettlement));
			return (settlement == null || settlement.IsUnderSiege) && (!rec.HasPoint || rec.WasLocked);
		}
		catch
		{
			return false;
		}
	}

	private static void Stir(MobileParty p)
	{
		try
		{
			p.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
			p.Ai.RethinkAtNextHourlyTick = true;
			if (p.StringId == _hostId)
			{
				Cfg.Log("Host stirs before first light: " + p.Name + " will choose his road by dawn.");
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("stir " + p.StringId + ": " + ex.Message);
		}
	}

	private static void Release(CampRecord rec, MobileParty p)
	{
		try
		{
			Settlement settlement = Occasions.RidingTo(rec.Id);
			if (settlement != null)
			{
				p.SetMoveGoToSettlement(settlement, MobileParty.NavigationType.Default, isTargetingThePort: false);
				return;
			}
			Settlement settlement2 = ((rec.WasLocked || rec.TargetSettlement.Length <= 0) ? null : Settlement.Find(rec.TargetSettlement));
			if (settlement2 != null && !settlement2.IsUnderSiege)
			{
				p.SetMoveGoToSettlement(settlement2, MobileParty.NavigationType.Default, isTargetingThePort: false);
			}
			else if (rec.HasPoint && !rec.WasLocked)
			{
				p.SetMoveGoToPoint(new CampaignVec2(new Vec2(rec.X, rec.Y), isOnLand: true), MobileParty.NavigationType.Default);
			}
			p.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
			p.Ai.RethinkAtNextHourlyTick = true;
		}
		catch (Exception ex)
		{
			Cfg.Log("break camp " + rec.Id + ": " + ex.Message);
		}
	}

	private static void Dawn(bool firstLight)
	{
		foreach (CampRecord item in _camped.Values.ToList())
		{
			MobileParty mobileParty = Find(item.Id);
			if (mobileParty != null && mobileParty.IsActive)
			{
				Release(item, mobileParty);
			}
		}
		if (_camped.ContainsKey(_hostId) && firstLight)
		{
			Host("breaks camp at first light");
		}
		_camped.Clear();
		Sweep();
		if (_meCamped)
		{
			MeAtDawn(firstLight);
		}
	}

	private static void Sweep()
	{
		int num = 0;
		foreach (string item in _ever.ToList())
		{
			MobileParty mobileParty = Find(item);
			if (mobileParty == null || !mobileParty.IsActive)
			{
				continue;
			}
			try
			{
				if (mobileParty.DefaultBehavior == AiBehavior.Hold && mobileParty.Ai.DoNotMakeNewDecisions && !Occasions.Riding(item) && mobileParty.MapEvent == null)
				{
					mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
					mobileParty.Ai.RethinkAtNextHourlyTick = true;
					num++;
				}
			}
			catch
			{
			}
		}
		_ever.Clear();
		if (num > 0)
		{
			Cfg.Log("First light: " + num + " parties still held from a camp were let go.");
		}
	}

	private static void MeAtNight(Threats threats)
	{
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty == null)
		{
			return;
		}
		try
		{
			if (_meCamped)
			{
				if (mainParty.DefaultBehavior != 0 || mainParty.MapEvent != null || mainParty.CurrentSettlement != null)
				{
					_meCamped = false;
					_meRodeOn = true;
					if (mainParty.DefaultBehavior != 0 && S.CampMessages)
					{
						Cfg.Say("You ride on through the night.");
					}
				}
			}
			else
			{
				if (_meRodeOn || !mainParty.IsActive || mainParty.CurrentSettlement != null || mainParty.MapEvent != null || mainParty.SiegeEvent != null || mainParty.AttachedTo != null || (mainParty.Army != null && mainParty.Army.LeaderParty != mainParty))
				{
					return;
				}
				try
				{
					if (mainParty.IsCurrentlyAtSea)
					{
						return;
					}
				}
				catch
				{
				}
				if (!mainParty.IsMoving || (mainParty.DefaultBehavior != AiBehavior.GoToSettlement && mainParty.DefaultBehavior != AiBehavior.GoToPoint) || NearlyThere(mainParty))
				{
					return;
				}
				if (threats.Danger(mainParty))
				{
					_meRodeOn = true;
					if (S.CampMessages)
					{
						Cfg.Say("Night falls, but there are enemies close by - you ride on in the dark.");
					}
					return;
				}
				CampRecord campRecord = new CampRecord();
				campRecord.Id = mainParty.StringId;
				CampRecord campRecord2 = campRecord;
				if (mainParty.DefaultBehavior == AiBehavior.GoToSettlement && mainParty.TargetSettlement != null)
				{
					campRecord2.TargetSettlement = mainParty.TargetSettlement.StringId;
				}
				else
				{
					Vec2 vec = mainParty.TargetPosition.ToVec2();
					campRecord2.HasPoint = true;
					campRecord2.X = vec.x;
					campRecord2.Y = vec.y;
				}
				mainParty.SetMoveModeHold();
				_me = campRecord2;
				_meCamped = true;
				if (S.CampMessages)
				{
					Cfg.Say("Night falls. You make camp near " + Near(mainParty) + " and ride on at first light. (Give an order to ride on through the night.)");
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("your camp: " + ex.Message);
		}
	}

	private static void MeAtDawn(bool firstLight)
	{
		MobileParty mainParty = MobileParty.MainParty;
		_meCamped = false;
		try
		{
			if (mainParty != null && _me != null && mainParty.DefaultBehavior == AiBehavior.Hold && mainParty.CurrentSettlement == null && mainParty.MapEvent == null)
			{
				Settlement settlement = ((_me.TargetSettlement.Length <= 0) ? null : Settlement.Find(_me.TargetSettlement));
				if (settlement != null)
				{
					mainParty.SetMoveGoToSettlement(settlement, MobileParty.NavigationType.Default, isTargetingThePort: false);
				}
				else if (_me.HasPoint)
				{
					mainParty.SetMoveGoToPoint(new CampaignVec2(new Vec2(_me.X, _me.Y), isOnLand: true), MobileParty.NavigationType.Default);
				}
				if (firstLight && S.CampMessages)
				{
					Cfg.Say("First light: you break camp and ride on" + ((settlement == null) ? string.Empty : (" for " + settlement.Name)) + ".");
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("your dawn: " + ex.Message);
		}
	}

	public static MobileParty HostParty()
	{
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty == null)
		{
			return null;
		}
		try
		{
			if (mainParty.Army != null && mainParty.Army.LeaderParty != null && mainParty.Army.LeaderParty != mainParty)
			{
				return mainParty.Army.LeaderParty;
			}
			if (mainParty.AttachedTo != null)
			{
				return Lead(mainParty.AttachedTo);
			}
			MobileParty mobileParty = ((Hero.MainHero == null) ? null : Hero.MainHero.PartyBelongedTo);
			if (mobileParty != null && mobileParty != mainParty)
			{
				return Lead(mobileParty);
			}
			if (!mainParty.IsActive || !mainParty.IsVisible)
			{
				Vec2 getPosition2D = mainParty.GetPosition2D;
				MobileParty mobileParty2 = null;
				float num = 1.5f;
				foreach (MobileParty allLordParty in MobileParty.AllLordParties)
				{
					if (allLordParty != mainParty && allLordParty.IsActive)
					{
						float num2 = allLordParty.GetPosition2D.Distance(getPosition2D);
						if (num2 < num)
						{
							num = num2;
							mobileParty2 = allLordParty;
						}
					}
				}
				if (mobileParty2 != null)
				{
					return Lead(mobileParty2);
				}
			}
			if (!_wk && mainParty.DefaultBehavior == AiBehavior.EscortParty && mainParty.TargetParty != null && mainParty.TargetParty.IsLordParty)
			{
				return Lead(mainParty.TargetParty);
			}
		}
		catch
		{
		}
		return null;
	}

	private static MobileParty Lead(MobileParty p)
	{
		return (p == null || p.Army == null || p.Army.LeaderParty == null) ? p : p.Army.LeaderParty;
	}

	private static void Host(string what)
	{
		if (S.CampMessages)
		{
			MobileParty mobileParty = Find(_hostId);
			if (mobileParty != null)
			{
				string text = ((mobileParty.Army != null && mobileParty.Army.LeaderParty == mobileParty) ? ((mobileParty.LeaderHero == null) ? "The army" : string.Concat(mobileParty.LeaderHero.Name, "'s army")) : ((mobileParty.LeaderHero == null) ? "The host" : string.Concat(mobileParty.LeaderHero.Name, "'s host")));
				Cfg.Say(text + " " + what + ".");
			}
		}
	}

	private static MobileParty Find(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		try
		{
			double toHours = CampaignTime.Now.ToHours;
			if (_index == null || toHours != _indexAt)
			{
				_index = new Dictionary<string, MobileParty>();
				foreach (MobileParty item in MobileParty.All)
				{
					if (item != null && item.StringId != null)
					{
						_index[item.StringId] = item;
					}
				}
				_indexAt = toHours;
			}
			MobileParty value;
			return (!_index.TryGetValue(id, out value)) ? null : value;
		}
		catch
		{
			return null;
		}
	}

	private static bool StillHeld(CampRecord rec)
	{
		return Occasions.Riding(rec.Id);
	}

	public static bool IsCamped(string partyId)
	{
		return partyId != null && _camped.ContainsKey(partyId);
	}

	private static string Near(MobileParty p)
	{
		return Near(p.GetPosition2D);
	}

	private static string Near(Vec2 at)
	{
		try
		{
			Settlement settlement = (from x in Settlement.All
				where x.IsTown || x.IsCastle || x.IsVillage
				orderby x.GetPosition2D.DistanceSquared(at)
				select x).FirstOrDefault();
			return (settlement == null) ? "the road" : settlement.Name.ToString();
		}
		catch
		{
			return "the road";
		}
	}

	public static void BattleBegan(MapEvent ev)
	{
		if (ev == null || _camped.Count == 0)
		{
			return;
		}
		Vec2 vec;
		try
		{
			vec = ev.Position.ToVec2();
		}
		catch
		{
			return;
		}
		float num = Math.Max(12f, S.CampDangerRange * 2f);
		float num2 = num * num;
		int num3 = 0;
		foreach (CampRecord item in _camped.Values.ToList())
		{
			MobileParty mobileParty = Find(item.Id);
			if (mobileParty == null)
			{
				_camped.Remove(item.Id);
			}
			else if (!(mobileParty.GetPosition2D.DistanceSquared(vec) > num2))
			{
				Release(item, mobileParty);
				_camped.Remove(item.Id);
				_rodeOn.Add(item.Id);
				num3++;
				if (item.Id == _hostId)
				{
					Host("breaks camp - there's fighting close by");
				}
			}
		}
		if (num3 > 0)
		{
			Cfg.Log("A battle near " + Near(vec) + ": " + num3 + " camps broken.");
		}
	}

	public static void BeforeSave()
	{
		foreach (CampRecord value in _camped.Values)
		{
			MobileParty mobileParty = Find(value.Id);
			if (mobileParty == null)
			{
				continue;
			}
			try
			{
				if (!StillHeld(value))
				{
					mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
				}
			}
			catch
			{
			}
		}
	}

	public static void AfterSave()
	{
		foreach (CampRecord value in _camped.Values)
		{
			MobileParty mobileParty = Find(value.Id);
			if (mobileParty != null && mobileParty.IsActive)
			{
				try
				{
					mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
					mobileParty.SetMoveModeHold();
				}
				catch
				{
				}
			}
		}
	}

	public static string Save()
	{
		List<string> list = _camped.Values.Select((CampRecord r) => r.Line()).ToList();
		list.Add("me:" + ((!_meCamped || _me == null) ? string.Empty : _me.Line()));
		list.Add("night:" + _nightKey);
		return string.Join("\n", list);
	}

	public static void Load(string s)
	{
		_camped = new Dictionary<string, CampRecord>();
		_rodeOn.Clear();
		_meCamped = false;
		_me = null;
		_meRodeOn = false;
		_nightKey = -1;
		if (string.IsNullOrEmpty(s))
		{
			return;
		}
		string[] array = s.Split('\n');
		foreach (string text in array)
		{
			string text2 = text.Trim();
			if (text2.Length == 0)
			{
				continue;
			}
			if (text2.StartsWith("me:"))
			{
				CampRecord campRecord = CampRecord.Parse(text2.Substring(3));
				if (campRecord != null)
				{
					_me = campRecord;
					_meCamped = true;
				}
			}
			else if (text2.StartsWith("night:"))
			{
				int.TryParse(text2.Substring(6), out _nightKey);
			}
			else
			{
				CampRecord campRecord2 = CampRecord.Parse(text2);
				if (campRecord2 != null)
				{
					_camped[campRecord2.Id] = campRecord2;
					_ever.Add(campRecord2.Id);
				}
			}
		}
	}

	public static void Resume()
	{
		if (Campaign.Current != null && S.NightCamps && IsNight(CampaignTime.Now.CurrentHourInDay))
		{
			AfterSave();
		}
	}
}
