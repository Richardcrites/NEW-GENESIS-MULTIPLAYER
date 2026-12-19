using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterCreationContent;
using TaleWorlds.Localization;

namespace WesterosKings;

public class CharacterCreationHook : CampaignBehaviorBase, ICharacterCreationContentHandler
{
	private NarrativeMenuOption _young;

	public static bool PendingSquireStart
	{
		get
		{
			return CCPick.SquireAge;
		}
		set
		{
			CCPick.SquireAge = value;
		}
	}

	public override void RegisterEvents()
	{
		CampaignEvents.OnCharacterCreationInitializedEvent.AddNonSerializedListener(this, OnInit);
	}

	public override void SyncData(IDataStore d)
	{
	}

	private void OnInit(CharacterCreationManager mgr)
	{
		CCPick.Reset();
		BkStarts.Apply();
		try
		{
			mgr.RegisterCharacterCreationContentHandler(this, 1717);
		}
		catch (Exception ex)
		{
			Cfg.Log("register character creation: " + ex);
		}
	}

	public void InitializeContent(CharacterCreationManager mgr)
	{
	}

	public void OnStageCompleted(CharacterCreationStageBase stage)
	{
	}

	public void OnCharacterCreationFinalize(CharacterCreationManager mgr)
	{
		ReadSquireAge(mgr);
		if (Cfg.S.WesterosCreation && BkStarts.Active && CCPick.Origin != 0)
		{
			CCPick.Done = true;
		}
		BkStarts.Apply();
	}

	public void AfterInitializeContent(CharacterCreationManager mgr)
	{
		try
		{
			if (Cfg.S.AddSquireStartOption)
			{
				AddSquireAge(mgr);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("squire age: " + ex);
		}
		if (!Cfg.S.WesterosCreation)
		{
			return;
		}
		try
		{
			new Builder(mgr).Build();
		}
		catch (Exception ex2)
		{
			Cfg.Log("Westeros character creation failed - Realm of Thrones' own pages are used: " + ex2);
		}
	}

	private void AddSquireAge(CharacterCreationManager mgr)
	{
		NarrativeMenu narrativeMenuWithId = mgr.GetNarrativeMenuWithId("narrative_age_selection_menu");
		_young = narrativeMenuWithId?.CharacterCreationMenuOptions.FirstOrDefault((NarrativeMenuOption o) => o.StringId == "age_selection_young_adult_option");
		if (_young == null)
		{
			Cfg.Log("Starting Age page not found - no squire age.");
			return;
		}
		int squireStartAge = Cfg.S.SquireStartAge;
		narrativeMenuWithId.AddNarrativeMenuOption(new NarrativeMenuOption("wk_age_squire_option", new TextObject("{=!}" + squireStartAge + " - Squire"), new TextObject("{=!}Young, unblooded and not yet a knight. You will have to earn your spurs - in the lists, on the battlefield, and in the eyes of a knight willing to dub you."), delegate(NarrativeMenuOptionArgs a)
		{
			a.SetUnspentFocusToAdd(1);
			a.SetUnspentAttributeToAdd(0);
		}, (CharacterCreationManager m) => true, delegate(CharacterCreationManager m)
		{
			try
			{
				_young.OnSelect(m);
				ApplyAge(m, preview: true);
			}
			catch (Exception ex2)
			{
				Cfg.Log("squire select: " + ex2);
			}
		}, delegate(CharacterCreationManager m)
		{
			try
			{
				_young.OnConsequence(m);
				ApplyAge(m, preview: false);
				CCPick.SquireAge = true;
			}
			catch (Exception ex)
			{
				Cfg.Log("squire consequence: " + ex);
			}
		}));
	}

	public static void ReadSquireAge(CharacterCreationManager m)
	{
		try
		{
			NarrativeMenu narrativeMenuWithId = m.GetNarrativeMenuWithId("narrative_age_selection_menu");
			CCPick.SquireAge = narrativeMenuWithId != null && m.SelectedOptions.TryGetValue(narrativeMenuWithId, out var value) && value != null && value.StringId == "wk_age_squire_option";
		}
		catch
		{
		}
	}

	private static void ApplyAge(CharacterCreationManager m, bool preview)
	{
		int squireStartAge = Cfg.S.SquireStartAge;
		m.CharacterCreationContent.StartingAge = squireStartAge;
		if (Hero.MainHero != null)
		{
			Hero.MainHero.SetBirthDay(CampaignTime.YearsFromNow(-squireStartAge));
		}
		if (!preview || m.CurrentMenu == null)
		{
			return;
		}
		foreach (NarrativeMenuCharacter character in m.CurrentMenu.Characters)
		{
			if (character.StringId == "player_age_selection_character")
			{
				character.ChangeAge(squireStartAge);
			}
		}
	}
}
