using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BannerKings;
using BannerKings.Managers.CampaignStart;
using TaleWorlds.Localization;

namespace WesterosKings;

internal static class BkStarts
{
	private class Card
	{
		public string Name;

		public string Flavour;

		public string Start;

		public Card(string n, string f, string s)
		{
			Name = n;
			Flavour = f;
			Start = s;
		}
	}

	private static readonly Dictionary<string, Card> Cards = new Dictionary<string, Card>
	{
		{
			"Adventurer",
			new Card("Squire on the Road", "Squire to a knight sworn to your house's lord, already riding in his company (in the North and on the Iron Islands, a sworn sword in your lord's company).", "squire")
		},
		{
			"IndebtedLord",
			new Card("Landed Knight", "A holdfast, a village and a name in a realm of your people - and a debt that came with them.", "landed")
		},
		{
			"Mercenary",
			new Card("Sellsword of the Free Cities", "A free company across the Narrow Sea, hungry for a contract.", "sellsword_bk")
		},
		{
			"Outlaw",
			new Card("Outlaw of the Kingswood", "Broken men and worse, living off the kingsroad.", "outlaw")
		},
		{
			"Caravaneer",
			new Card("Robbed on the Kingsroad", "Outlaws took most of what you carried; what's left is yours to save.", "merchant")
		},
		{
			"Gladiator",
			new Card("A Hedge Knight's Ward", "A hedge knight took you on. He rides with you and your couple of sworn swords, from tourney to tourney.", "ward")
		},
		{
			"Mariner",
			new Card("Master of a Ship", "A ship of your own and a crew that answers to you.", "mariner")
		}
	};

	private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
	{
		{ "Gladiator lifestyle", "Tourney Knight lifestyle" },
		{ "Mercenary lifestyle", "Sellsword lifestyle" },
		{ "Caravaneer lifestyle", "Merchant Venturer lifestyle" },
		{ "Gladiator", "Tourney Knight" },
		{ "Calradia", "Westeros" },
		{ "Redcued", "Reduced" }
	};

	private static readonly HashSet<object> _done = new HashSet<object>();

	public static bool Active => Mods.BannerKings && Cfg.S.WesterosBkStarts;

	public static void Apply()
	{
		if (Active)
		{
			try
			{
				ApplyImpl();
			}
			catch (Exception ex)
			{
				Cfg.Log("BK starts: " + ex.Message);
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ApplyImpl()
	{
		DefaultStartOptions instance = DefaultTypeInitializer<DefaultStartOptions, StartOption>.Instance;
		if (instance == null)
		{
			return;
		}
		int num = 0;
		foreach (KeyValuePair<string, Card> card in Cards)
		{
			PropertyInfo property = instance.GetType().GetProperty(card.Key);
			StartOption startOption = ((!(property != null)) ? null : (property.GetValue(instance) as StartOption));
			if (startOption == null || _done.Contains(startOption))
			{
				continue;
			}
			Card value = card.Value;
			Action bkAction = startOption.Action;
			string start = value.Start;
			string text = ((!(startOption.Description != null)) ? string.Empty : startOption.Description.ToString());
			foreach (KeyValuePair<string, string> word in Words)
			{
				text = text.Replace(word.Key, word.Value);
			}
			string text2 = ((!(startOption.ShortDescription != null)) ? string.Empty : startOption.ShortDescription.ToString());
			startOption.Initialize(new TextObject("{=!}" + value.Name), new TextObject("{=!}" + value.Flavour + " " + text), new TextObject("{=!}" + ((text2.Length <= 0) ? value.Flavour : text2)), startOption.Gold, startOption.Food, startOption.Troops, startOption.Morale, startOption.Influence, delegate
			{
				if (bkAction != null)
				{
					bkAction();
				}
				Begin(start);
			}, startOption.Criminal, startOption.Culture, startOption.Lifestyle);
			_done.Add(startOption);
			num++;
		}
		if (num > 0)
		{
			Cfg.Log("Banner Kings starts: " + num + " made Westerosi.");
		}
	}

	private static void Begin(string start)
	{
		try
		{
			Starts.I.Queue(start);
		}
		catch (Exception ex)
		{
			Cfg.Log("BK start: " + ex.Message);
		}
	}
}
