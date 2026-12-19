using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Tourneys;

public class MeleeLogic : FieldLogic
{
	private readonly string _sid;

	private readonly List<Rider> _riders;

	private readonly Dictionary<Agent, Rider> _in = new Dictionary<Agent, Rider>();

	private readonly List<string> _story = new List<string>();

	private Agent _me;

	private Entrant _champ;

	private int _place;

	private int _field;

	private float _t;

	private bool _over;

	private bool _reported;

	private bool _started;

	public MeleeLogic(string sid, List<Rider> riders)
	{
		_sid = sid;
		_riders = riders;
	}

	public override void AfterStart()
	{
		base.AfterStart();
		try
		{
			try
			{
				base.Mission.SetMissionMode(MissionMode.Battle, atStart: true);
			}
			catch
			{
			}
			Lay();
			int num = Math.Min(_riders.Count, 12);
			List<Team> list = new List<Team>();
			Clan playerClan = Clan.PlayerClan;
			for (int i = 0; i < num; i++)
			{
				uint color = ((i != 0) ? (0xFF000000u | (uint)MBRandom.RandomInt(2105376, 14737632)) : ((uint)(((int?)playerClan?.Color) ?? (-7706054))));
				Team item = base.Mission.Teams.Add((i % 2 != 0) ? BattleSideEnum.Attacker : BattleSideEnum.Defender, color, uint.MaxValue, null, i == 0, isPlayerSergeant: false, isSettingRelations: false);
				list.Add(item);
			}
			for (int j = 0; j < list.Count; j++)
			{
				for (int k = 0; k < list.Count; k++)
				{
					if (j != k)
					{
						list[j].SetIsEnemyOf(list[k], isEnemyOf: true);
					}
				}
			}
			base.Mission.PlayerTeam = list[0];
			_field = _riders.Count;
			for (int l = 0; l < _riders.Count; l++)
			{
				Rider rider = _riders[l];
				double num2 = (double)(l * 2) * Math.PI / (double)_riders.Count;
				Vec2 vec = new Vec2((float)Math.Cos(num2), (float)Math.Sin(num2));
				Vec2 at = C + vec * 11f;
				Equipment own = ((rider.Hero == null) ? rider.Char.FirstBattleEquipment : rider.Hero.BattleEquipment);
				Agent agent = Spawn(rider.Char, Gear.ForMelee(own), list[l % list.Count], at, -vec, rider.E.IsPlayer, horse: false);
				if (agent != null)
				{
					_in[agent] = rider;
					if (rider.E.IsPlayer)
					{
						_me = agent;
					}
				}
			}
			_started = true;
			FieldLogic.Say("The grand melee at " + ((Settlement.Find(_sid) == null) ? "the tourney" : Settlement.Find(_sid).Name.ToString()) + " - " + _field + " knights, every man for himself. A beaten man yields; the last one standing wins. Hold Tab to leave the field.");
		}
		catch (Exception ex)
		{
			Cfg.Log("melee: " + ex);
			_over = true;
		}
	}

	public override void OnMissionTick(float dt)
	{
		if (_over || !_started)
		{
			return;
		}
		_t += dt;
		try
		{
			foreach (KeyValuePair<Agent, Rider> item in _in.ToList())
			{
				Agent key = item.Key;
				Rider value = item.Value;
				if (key == null || !key.IsActive() || key.Health <= key.HealthLimit * Cfg.S.YieldAt)
				{
					Yield(key, value);
				}
				if (_over)
				{
					return;
				}
			}
			if (_in.Count <= 1 || _t > 300f)
			{
				Finish();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("melee tick: " + ex.Message);
		}
	}

	private void Yield(Agent a, Rider r)
	{
		_in.Remove(a);
		if (r.E.IsPlayer)
		{
			_place = _in.Count + 1;
			FieldLogic.Say("You yield. The marshals lead you from the field.");
			_story.Add(r.E.Name + " yielded, " + Ord(_place) + " of " + _field + ".");
			List<Rider> source = _in.Values.ToList();
			Random rnd = new Random();
			_champ = (from x in source
				orderby x.E.Skill + rnd.Next(0, 120) descending
				select x.E).FirstOrDefault();
			End();
		}
		else
		{
			try
			{
				a.SetIsAIPaused(isPaused: true);
				a.FadeOut(hideInstantly: false, hideMount: true);
			}
			catch
			{
			}
			FieldLogic.Say(r.E.Name + " yields.");
			if (_in.Count <= 3)
			{
				_story.Add(r.E.Name + " yielded among the last " + (_in.Count + 1) + ".");
			}
		}
	}

	private void Finish()
	{
		if (!_over)
		{
			KeyValuePair<Agent, Rider> keyValuePair = _in.OrderByDescending((KeyValuePair<Agent, Rider> kv) => kv.Key.Health / Math.Max(1f, kv.Key.HealthLimit)).FirstOrDefault();
			_champ = ((keyValuePair.Value == null) ? null : keyValuePair.Value.E);
			if (_champ != null && _champ.IsPlayer)
			{
				_place = 1;
			}
			End();
		}
	}

	private void End()
	{
		_over = true;
		if (_champ != null)
		{
			_story.Add(_champ.Name + " was the last man standing and won the melee.");
		}
		FieldLogic.Say(((_champ != null && _champ.IsPlayer) ? "You are the last man standing - the melee is yours!" : ((_champ == null) ? "The melee is over." : (_champ.Name + " wins the melee."))) + " Hold Tab to go back.");
		foreach (Agent item in _in.Keys.ToList())
		{
			try
			{
				if (item != _me)
				{
					item.SetIsAIPaused(isPaused: true);
				}
			}
			catch
			{
			}
		}
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		if (_reported)
		{
			return;
		}
		_reported = true;
		try
		{
			if (!_over)
			{
				_place = ((_place <= 0) ? _in.Count : _place);
				_story.Add("You left the field.");
			}
			Entrant c = _champ;
			int p = _place;
			int f = _field;
			List<string> s = _story;
			string sid = _sid;
			TourneyBehavior.Later(delegate
			{
				if (TourneyBehavior.I != null)
				{
					TourneyBehavior.I.MeleeOver(sid, c, p, f, s);
				}
			});
		}
		catch (Exception ex)
		{
			Cfg.Log("melee end: " + ex);
		}
	}

	private static string Ord(int n)
	{
		int num = n % 100;
		if (num >= 11 && num <= 13)
		{
			return n + "th";
		}
		return (n % 10) switch
		{
			1 => n + "st", 
			2 => n + "nd", 
			3 => n + "rd", 
			_ => n + "th", 
		};
	}
}
