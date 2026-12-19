using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Tourneys;

public class JoustLogic : FieldLogic
{
	private readonly string _sid;

	private readonly List<Rider> _riders;

	private readonly bool _mystery;

	private Bracket _b;

	private Entrant _meE;

	private Rider _foeR;

	private Agent _me;

	private Agent _foe;

	private Team _mine;

	private Team _theirs;

	private Vec2 _a;

	private Vec2 _bEnd;

	private int _state;

	private int _pass;

	private int _sMe;

	private int _sFoe;

	private float _t;

	private float _hitAt = -1f;

	private bool _close;

	private bool _hitMe;

	private bool _hitFoe;

	private bool _over;

	private bool _reported;

	private readonly List<string> _story = new List<string>();

	private float _hpMe;

	private float _hpFoe;

	private float _hpMeH;

	private float _hpFoeH;

	private readonly List<KeyValuePair<float, Action>> _later = new List<KeyValuePair<float, Action>>();

	private float _clock;

	private Settlement S => Settlement.Find(_sid);

	public JoustLogic(string sid, List<Rider> riders, bool mystery)
	{
		_sid = sid;
		_riders = riders;
		_mystery = mystery;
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
			Clan playerClan = Clan.PlayerClan;
			_mine = base.Mission.Teams.Add(BattleSideEnum.Defender, (uint)(((int?)playerClan?.Color) ?? (-7706054)), (uint)(((int?)playerClan?.Color2) ?? (-12965350)), _mystery ? null : playerClan?.Banner, isPlayerGeneral: true, isPlayerSergeant: false, isSettingRelations: false);
			_theirs = base.Mission.Teams.Add(BattleSideEnum.Attacker, 4289018426u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
			_mine.SetIsEnemyOf(_theirs, isEnemyOf: true);
			base.Mission.PlayerTeam = _mine;
			_a = C - F * 38f + R * 2.2f;
			_bEnd = C + F * 38f - R * 2.2f;
			if (Cfg.S.Barrier)
			{
				Tilt();
			}
			_b = new Bracket(_riders.Select((Rider r) => r.E), MBRandom.RandomInt(100000));
			_meE = _riders[0].E;
			Hero mainHero = Hero.MainHero;
			_me = Spawn(mainHero.CharacterObject, Gear.ForJoust(mainHero.CharacterObject, mainHero.BattleEquipment, S), _mine, _a, F, player: true, horse: true);
			FieldLogic.Say("The lists at " + ((S == null) ? "the town" : S.Name.ToString()) + " - " + _riders.Count + " knights in the draw" + ((!_mystery) ? string.Empty : ", you under a plain shield") + ". Couch your lance and aim for the man, not the horse. Hold Tab to withdraw.");
			Later(2f, NextMatch);
		}
		catch (Exception ex)
		{
			Cfg.Log("joust: " + ex);
			_over = true;
		}
	}

	private void Tilt()
	{
		string[] array = new string[7] { "bd_fence_a", "fence_a", "bd_wooden_fence_a", "wooden_fence_a", "bd_fence_wood_a", "fence_wood_a", "vlandia_fence_a" };
		string text = null;
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			try
			{
				MatrixFrame frame = Frame(C - F * 32f);
				if (GameEntity.Instantiate(base.Mission.Scene, text2, frame) != null)
				{
					text = text2;
					break;
				}
			}
			catch
			{
			}
		}
		if (text == null)
		{
			Cfg.Log("No fence prefab for a tilt - the lists are open.");
			return;
		}
		for (float num = -28f; num <= 32f; num += 4f)
		{
			try
			{
				GameEntity.Instantiate(base.Mission.Scene, text, Frame(C + F * num));
			}
			catch
			{
			}
		}
		Cfg.Log("Tilt built of " + text + ".");
	}

	private MatrixFrame Frame(Vec2 at)
	{
		MatrixFrame identity = MatrixFrame.Identity;
		identity.rotation.RotateAboutUp((float)Math.Atan2(0f - R.x, R.y));
		identity.origin = new Vec3(at.x, at.y, Terrain(at) - 0.05f);
		return identity;
	}

	private void NextMatch()
	{
		if (_over)
		{
			return;
		}
		Entrant opp = _b.OpponentOf(_meE);
		if (opp == null)
		{
			Settle(null);
			return;
		}
		_foeR = _riders.First((Rider r) => r.E == opp);
		CharacterObject @char = _foeR.Char;
		Equipment own = ((_foeR.Hero == null) ? @char.FirstBattleEquipment : _foeR.Hero.BattleEquipment);
		if (_foe != null && _foe.IsActive())
		{
			try
			{
				_foe.FadeOut(hideInstantly: true, hideMount: true);
			}
			catch
			{
			}
		}
		_foe = Spawn(@char, Gear.ForJoust(@char, own, S), _theirs, _bEnd, -F, player: false, horse: true);
		_sMe = (_sFoe = 0);
		_pass = 0;
		FieldLogic.Say(Cap(_b.RoundName) + ": " + _meE.Name + " against " + opp.Name + ".");
		NextPass();
	}

	private void NextPass()
	{
		_pass++;
		_state = 1;
		_t = 0f;
		_close = false;
		_hitMe = (_hitFoe = false);
		_hitAt = -1f;
		FieldLogic.Heal(_me);
		FieldLogic.Heal(_foe);
		FieldLogic.Put(_me, At(_a));
		FieldLogic.Put(_foe, At(_bEnd));
		Mark();
		try
		{
			_foe.SetIsAIPaused(isPaused: true);
		}
		catch
		{
		}
		FieldLogic.Say("Pass " + _pass + " - to your end of the lists. The marshal raises his baton...");
	}

	public override void OnMissionTick(float dt)
	{
		_clock += dt;
		RunTimers();
		if (_over || _state == 0)
		{
			return;
		}
		try
		{
			_t += dt;
			if (_state == 1)
			{
				Mark();
				if (_t > 3.5f)
				{
					_state = 2;
					_t = 0f;
					try
					{
						_foe.SetIsAIPaused(isPaused: false);
					}
					catch
					{
					}
					FieldLogic.Say("Charge!");
				}
			}
			else
			{
				if (_state != 2)
				{
					return;
				}
				Hits();
				bool flag = _me == null || !_me.IsActive() || _me.MountAgent == null;
				bool flag2 = _foe == null || !_foe.IsActive() || _foe.MountAgent == null;
				if (flag || flag2)
				{
					EndMatch((!flag || flag2) && ((!flag && flag2) || _sMe >= _sFoe), flag != flag2);
					return;
				}
				float num = _me.Position.AsVec2.Distance(_foe.Position.AsVec2);
				if (num < 7f)
				{
					_close = true;
				}
				if ((_hitAt >= 0f && _t - _hitAt > 2f) || (_close && num > 22f) || _t > 20f)
				{
					EndPass();
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("joust tick: " + ex.Message);
		}
	}

	private static float Hp(Agent a)
	{
		try
		{
			return (a == null || !a.IsActive()) ? 0f : a.Health;
		}
		catch
		{
			return 0f;
		}
	}

	private static float HpH(Agent a)
	{
		try
		{
			return (a == null || !a.IsActive() || a.MountAgent == null) ? 0f : a.MountAgent.Health;
		}
		catch
		{
			return 0f;
		}
	}

	private void Mark()
	{
		_hpMe = Hp(_me);
		_hpFoe = Hp(_foe);
		_hpMeH = HpH(_me);
		_hpFoeH = HpH(_foe);
	}

	private void Hits()
	{
		float num = Hp(_me);
		float num2 = Hp(_foe);
		float num3 = HpH(_me);
		float num4 = HpH(_foe);
		if (num2 < _hpFoe - 0.5f && !_hitMe)
		{
			_hitMe = true;
			_sMe++;
			_hitAt = _t;
			FieldLogic.Say("A hit! Your lance takes " + _foeR.E.Name + " square.");
		}
		if (num < _hpMe - 0.5f && !_hitFoe)
		{
			_hitFoe = true;
			_sFoe++;
			_hitAt = _t;
			FieldLogic.Say(_foeR.E.Name + "'s lance finds you.");
		}
		if (num4 < _hpFoeH - 0.5f && !_hitFoe && !_hitMe)
		{
			_hitFoe = true;
			_sFoe++;
			_hitAt = _t;
			FieldLogic.Say("You struck the horse - a foul, and the point to " + _foeR.E.Name + ". The stands hiss.");
		}
		if (num3 < _hpMeH - 0.5f && !_hitMe && !_hitFoe)
		{
			_hitMe = true;
			_sMe++;
			_hitAt = _t;
			FieldLogic.Say(_foeR.E.Name + " struck your horse - a foul, and the point is yours.");
		}
		_hpMe = num;
		_hpFoe = num2;
		_hpMeH = num3;
		_hpFoeH = num4;
	}

	private void EndPass()
	{
		_state = 3;
		FieldLogic.Say("Pass " + _pass + ": " + _sMe + " to " + _sFoe + ".");
		int num = Bracket.Winner(_sMe, _sFoe, aFell: false, bFell: false);
		if (_pass >= Cfg.S.Passes && num >= 0)
		{
			EndMatch(num == 0, fall: false);
		}
		else if (_pass >= Cfg.S.Passes + 2)
		{
			EndMatch(_b.Sim(_meE, _foeR.E) == _meE, fall: false);
		}
		else
		{
			Later(2.5f, NextPass);
		}
	}

	private void EndMatch(bool iWon, bool fall)
	{
		_state = 3;
		string text = (fall ? ((!iWon) ? "was unhorsed by" : "unhorsed") : ((!iWon) ? "lost to" : "beat"));
		string text2 = (fall ? ((!iWon) ? (_foeR.E.Name + " unhorsed " + _meE.Name + ".") : (_meE.Name + " unhorsed " + _foeR.E.Name + ".")) : ((!iWon) ? (_foeR.E.Name + " beat " + _meE.Name + ", " + _sFoe + " to " + _sMe + ".") : (_meE.Name + " beat " + _foeR.E.Name + ", " + _sMe + " to " + _sFoe + ".")));
		_story.Add(text2);
		FieldLogic.Say((!iWon) ? ("You " + text + " " + _foeR.E.Name + ".") : ("You " + text + " " + _foeR.E.Name + "!"));
		if (_foeR.Hero != null)
		{
			Aii.Note(_foeR.Hero.StringId, "In the joust at " + ((S == null) ? "the tourney" : S.Name.ToString()) + " on " + CampaignTime.Now.ToString() + ": " + text2);
		}
		Settle((!iWon) ? _foeR.E : _meE);
		if (_foe == null || !_foe.IsActive())
		{
			return;
		}
		Later(2f, delegate
		{
			try
			{
				_foe.FadeOut(hideInstantly: false, hideMount: true);
			}
			catch
			{
			}
		});
	}

	private void Settle(Entrant iWonOrThey)
	{
		Dictionary<Entrant, Entrant> dictionary = new Dictionary<Entrant, Entrant>();
		if (iWonOrThey != null)
		{
			dictionary[_meE] = iWonOrThey;
		}
		List<Tuple<Entrant, Entrant, Entrant>> source = _b.Settle(dictionary);
		List<string> list = (from r in source
			where r.Item1 != _meE && r.Item2 != _meE
			select r.Item3.Name + " beat " + ((r.Item3 != r.Item1) ? r.Item1 : r.Item2).Name).ToList();
		if (list.Count > 0)
		{
			FieldLogic.Say("Elsewhere in the lists: " + string.Join("; ", list) + ".");
			_story.AddRange(from x in list.Take(3)
				select x + ".");
		}
		if (_meE.Out || _b.Done)
		{
			while (!_b.Done)
			{
				List<Tuple<Entrant, Entrant, Entrant>> source2 = _b.Settle(null);
				_story.AddRange(from x in source2
					where _b.Done
					select x.Item3.Name + " won the final against " + ((x.Item3 != x.Item1) ? x.Item1 : x.Item2).Name + ".");
			}
			_over = true;
			Entrant champion = _b.Champion;
			FieldLogic.Say((champion != _meE) ? (((champion == null) ? "No one" : champion.Name) + " is champion of the joust. Hold Tab to ride back.") : "The heralds cry your name - champion of the joust! Hold Tab to ride back to town.");
		}
		else
		{
			Later(4f, NextMatch);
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
			if (_b == null)
			{
				return;
			}
			if (!_b.Done)
			{
				if (!_meE.Out && _state != 0)
				{
					_story.Add(_meE.Name + " withdrew from the lists.");
					_meE.Out = true;
					Dictionary<Entrant, Entrant> dictionary = new Dictionary<Entrant, Entrant>();
					Entrant entrant = _b.OpponentOf(_meE);
					if (entrant != null)
					{
						dictionary[_meE] = entrant;
					}
					_b.Settle(dictionary);
				}
				while (!_b.Done)
				{
					_b.Settle(null);
				}
			}
			Bracket b = _b;
			Entrant me = _meE;
			List<string> story = _story;
			string sid = _sid;
			bool mystery = _mystery;
			TourneyBehavior.Later(delegate
			{
				if (TourneyBehavior.I != null)
				{
					TourneyBehavior.I.JoustOver(sid, b, me, mystery, story);
				}
			});
		}
		catch (Exception ex)
		{
			Cfg.Log("joust end: " + ex);
		}
	}

	private void Later(float secs, Action a)
	{
		_later.Add(new KeyValuePair<float, Action>(_clock + secs, a));
	}

	private void RunTimers()
	{
		List<KeyValuePair<float, Action>> list = _later.Where((KeyValuePair<float, Action> x) => x.Key <= _clock).ToList();
		if (list.Count == 0)
		{
			return;
		}
		_later.RemoveAll((KeyValuePair<float, Action> x) => x.Key <= _clock);
		foreach (KeyValuePair<float, Action> item in list)
		{
			try
			{
				item.Value();
			}
			catch (Exception ex)
			{
				Cfg.Log("joust: " + ex.Message);
			}
		}
	}

	private static string Cap(string s)
	{
		return (!string.IsNullOrEmpty(s)) ? (char.ToUpper(s[0]) + s.Substring(1)) : s;
	}
}
