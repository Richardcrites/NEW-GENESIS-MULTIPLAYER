using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosTrades;

public class TradeLogic : MissionLogic
{
	private float _scan;

	private Agent _near;

	private Trader _nearT;

	private readonly HashSet<Agent> _told = new HashSet<Agent>();

	private static InputKey _key = InputKey.Invalid;

	private static string _keyFor;

	private static InputKey Key
	{
		get
		{
			if (_keyFor != Cfg.S.TradeKey)
			{
				_keyFor = Cfg.S.TradeKey;
				_key = ((!Enum.TryParse<InputKey>((_keyFor ?? string.Empty).Trim(), ignoreCase: true, out var result)) ? InputKey.Invalid : result);
			}
			return _key;
		}
	}

	private bool Busy
	{
		get
		{
			try
			{
				if (base.Mission.Mode == MissionMode.Conversation || base.Mission.Mode == MissionMode.Battle)
				{
					return true;
				}
				if (Campaign.Current.ConversationManager != null && Campaign.Current.ConversationManager.IsConversationInProgress)
				{
					return true;
				}
				if (InformationManager.IsAnyInquiryActive())
				{
					return true;
				}
			}
			catch
			{
			}
			return false;
		}
	}

	public override void OnMissionTick(float dt)
	{
		try
		{
			Agent mainAgent = base.Mission.MainAgent;
			if (mainAgent == null || !mainAgent.IsActive() || Traders.I == null)
			{
				return;
			}
			if (Traders.OpenRequest != null && !Busy)
			{
				Trader trader = Traders.I.ByKey(Traders.OpenRequest);
				Traders.OpenRequest = null;
				if (trader != null)
				{
					Traders.I.OpenTrade(trader);
					return;
				}
			}
			if ((_scan += dt) > 0.25f)
			{
				_scan = 0f;
				_near = null;
				_nearT = null;
				float num = Cfg.S.NearDistance * Cfg.S.NearDistance;
				Vec3 position = mainAgent.Position;
				foreach (Agent agent in base.Mission.Agents)
				{
					if (agent == null || agent == mainAgent || !agent.IsHuman || !agent.IsActive())
					{
						continue;
					}
					float num2 = agent.Position.DistanceSquared(position);
					if (!(num2 > num))
					{
						Trader trader2 = Traders.I.ByChar(agent.Character);
						if (trader2 != null)
						{
							num = num2;
							_near = agent;
							_nearT = trader2;
						}
					}
				}
				if (_near != null && Cfg.S.Hints && _told.Add(_near))
				{
					InformationManager.DisplayMessage(new InformationMessage(_nearT.Label + ((_nearT.Slot.OwnName.Length <= 0) ? (" " + _nearT.PersonalName) : string.Empty) + " - press " + Cfg.S.TradeKey + " to see what " + ((!_nearT.Female) ? "he" : "she") + " sells.", Color.FromUint(4292397216u)));
				}
			}
			InputKey key = Key;
			if (_nearT != null && key != InputKey.Invalid && Input.IsKeyPressed(key) && !Busy)
			{
				Traders.I.OpenTrade(_nearT);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("trade tick: " + ex.Message);
		}
	}
}
