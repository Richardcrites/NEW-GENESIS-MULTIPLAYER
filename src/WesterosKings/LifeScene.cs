using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;

namespace WesterosKings;

internal class LifeScene
{
	public string Id;

	public string HeroId;

	public string Where;

	public string Title;

	public string Text;

	public string Situation;

	public List<string> Keys = new List<string>();

	public bool Staged;

	public bool Done;

	public Action<int> Apply;

	public Action Fallback;

	public static LifeScene Current;

	public Hero Hero
	{
		get
		{
			string id = HeroId;
			return (!string.IsNullOrEmpty(id)) ? Hero.FindFirst((Hero h) => h.StringId == id) : null;
		}
	}
}
