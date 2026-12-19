using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

internal static class Scheduler
{
	private class Item
	{
		public string Key;

		public int Priority;

		public Action Show;

		public double Expires;
	}

	private static readonly List<Item> Q = new List<Item>();

	private static double _lastShown = -999.0;

	private static double _since = -1.0;

	private static int _today = -1;

	private static int _shownToday;

	private static bool _timeRan;

	private static float _t;

	public static bool Ambient;

	public static double Now => CampaignTime.Now.ToHours;

	public static void NewSession()
	{
		_timeRan = false;
		_since = -1.0;
	}

	public static void Offer(string key, int priority, Action show, double validHours = 48.0)
	{
		if (show == null)
		{
			return;
		}
		lock (Q)
		{
			Q.RemoveAll((Item o) => o.Key == key);
			Q.Add(new Item
			{
				Key = key,
				Priority = priority,
				Show = show,
				Expires = Now + validHours
			});
		}
	}

	public static void Now_(Action show)
	{
		Offer("now_" + Guid.NewGuid(), 99, show, 6.0);
	}

	public static bool ScreenFree()
	{
		if (Mission.Current != null)
		{
			return false;
		}
		ConversationManager conversationManager = ((Campaign.Current == null) ? null : Campaign.Current.ConversationManager);
		if (conversationManager != null && conversationManager.IsConversationInProgress)
		{
			return false;
		}
		try
		{
			if (InformationManager.IsAnyInquiryActive())
			{
				return false;
			}
		}
		catch
		{
		}
		GameState gameState = ((Game.Current == null) ? null : Game.Current.GameStateManager.ActiveState);
		return gameState != null && gameState.GetType().Name == "MapState";
	}

	public static void Tick(float dt)
	{
		if ((_t += dt) < 0.5f)
		{
			return;
		}
		_t = 0f;
		Item item = null;
		lock (Q)
		{
			Q.RemoveAll((Item o) => o.Expires < Now);
			if (Q.Count == 0 || !ScreenFree())
			{
				return;
			}
			int num = (int)CampaignTime.Now.ToDays;
			if (num != _today)
			{
				_today = num;
				_shownToday = 0;
			}
			item = Q.OrderByDescending((Item o) => o.Priority).First();
			bool flag = item.Priority >= 99;
			if (!flag && !_timeRan)
			{
				if (_since < 0.0)
				{
					_since = Now;
				}
				if (Now - _since < 0.25)
				{
					return;
				}
				_timeRan = true;
			}
			if (!flag && ((_shownToday >= Math.Max(1, Cfg.S.MaxPromptsPerDay) && item.Priority < 3) || (Now - _lastShown < (double)Cfg.S.MinHoursBetweenPrompts && item.Priority < 3)))
			{
				return;
			}
			Q.Remove(item);
			if (!flag)
			{
				_shownToday++;
				_lastShown = Now;
			}
		}
		try
		{
			item.Show();
		}
		catch (Exception ex)
		{
			Cfg.Log("prompt " + item.Key + ": " + ex);
		}
	}
}
