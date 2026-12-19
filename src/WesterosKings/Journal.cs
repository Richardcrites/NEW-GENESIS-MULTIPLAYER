using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

internal static class Journal
{
	private static string _keyFor;

	private static InputKey _key = InputKey.Invalid;

	public static string Hint => "your journal (" + ((!string.IsNullOrWhiteSpace(Cfg.S.JournalKey)) ? (Cfg.S.JournalKey.Trim().ToUpperInvariant() + " on the map") : "set its key in the mod options") + ")";

	public static void Tick()
	{
		if (Campaign.Current == null || Mission.Current != null)
		{
			return;
		}
		if (_keyFor != Cfg.S.JournalKey)
		{
			_keyFor = Cfg.S.JournalKey;
			_key = ((string.IsNullOrWhiteSpace(_keyFor) || !Enum.TryParse<InputKey>(_keyFor.Trim(), ignoreCase: true, out var result)) ? InputKey.Invalid : result);
		}
		if (_key == InputKey.Invalid || !Input.IsKeyReleased(_key))
		{
			return;
		}
		GameState gameState = ((Game.Current == null) ? null : Game.Current.GameStateManager.ActiveState);
		if (gameState == null || gameState.GetType().Name != "MapState")
		{
			return;
		}
		ConversationManager conversationManager = Campaign.Current.ConversationManager;
		if (conversationManager != null && conversationManager.IsConversationInProgress)
		{
			return;
		}
		try
		{
			if (InformationManager.IsAnyInquiryActive())
			{
				return;
			}
		}
		catch
		{
		}
		Open();
	}

	public static void Open()
	{
		Story story = Story.I;
		List<Pick> list = new List<Pick>();
		if (story == null || !story.St.Set)
		{
			list.Add(new Pick("Tell your story", delegate
			{
				story.TellStory();
			}, "Who you were before your story began."));
		}
		else
		{
			list.Add(new Pick("Knightly standing", delegate
			{
				Squire.I.ShowStanding();
			}, "How far along the road to knighthood you are."));
			Hero knight = Study.Knight;
			Study sy = Study.I;
			if (knight != null && sy != null)
			{
				string whyNot = sy.CantStudy();
				list.Add(new Pick("Study with " + knight.Name, delegate
				{
					sy.Begin("letters");
				}, "Sit down over a book with him - letters, history, heraldry - in the hall, a tavern or by the fire.", whyNot));
			}
			Hero fk = ((Follow.I == null) ? null : Follow.I.Knight);
			if (fk != null && Cfg.S.OwnCamp && KnightMind.I.IsCamped(fk))
			{
				list.Add(new Pick(string.Concat("Go to ", fk.Name, "'s fire"), delegate
				{
					Later.Run(delegate
					{
						CampNight.I.Open(fk);
					});
				}, "His camp for the night: his horse, his arms, the watch, the fire.", (!Follow.I.WithHim) ? "You're away from his company." : CampNight.CantOpen()));
			}
			if (Outing.I != null)
			{
				list.AddRange(Outing.I.Picks());
			}
			if (Cfg.S.OwnCamp)
			{
				list.Add(new Pick("Make camp here", delegate
				{
					Later.Run(delegate
					{
						CampNight.I.Open(null);
					});
				}, "Pitch your own camp where you stand: a fire, your tent, your horse, your companions (if any). Your horse, your gear, the watch; talk by the fire. Sleeping eases wounds and the party stays put for the night.", CampNight.CantOpen()));
			}
			if (Cfg.S.LifeEvents)
			{
				list.Add(new Pick("Reflect on your life", delegate
				{
					Life.I.OpenFromMap("wk_ui_reflect");
				}, "Your years, your bonds, what has happened to you."));
			}
			if (story.Orig == Origin.Bastard && story.House != null)
			{
				list.Add(new Pick("Your true parent (a secret)", delegate
				{
					story.NameTrueParent();
				}, "Who your true father or mother is - the story's choice, or yours."));
			}
		}
		list.Add(new Pick("Close", null));
		Ui.ChooseNow("Journal", (Hero.MainHero == null) ? "Your journal." : string.Concat(Hero.MainHero.Name, "'s journal."), list);
	}
}
