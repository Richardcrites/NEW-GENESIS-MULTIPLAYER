using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using AIInfluence.Modding;

namespace Tourneys;

internal static class Aii
{
	private static bool Loaded => AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding");

	public static void Note(string heroId, string text)
	{
		if (Loaded)
		{
			try
			{
				NoteImpl(heroId, text);
			}
			catch (Exception ex)
			{
				Cfg.Log("note: " + ex.Message);
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void NoteImpl(string heroId, string text)
	{
		if (AIInfluenceApi.IsReady)
		{
			AIInfluenceApi.Npcs.Initialize("WesterosTourneys", heroId);
			AIInfluenceApi.Npcs.AddHistoryNote("WesterosTourneys", heroId, text);
		}
	}
}
