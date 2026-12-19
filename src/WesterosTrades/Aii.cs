using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using AIInfluence.Modding;
using DeedMend;
using TaleWorlds.MountAndBlade;

namespace WesterosTrades;

internal static class Aii
{
	public const string ModId = "WesterosTrades";

	public static bool Loaded => AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding");

	private static string KeyOf(PromptSubject s)
	{
		if (s == null)
		{
			return null;
		}
		return Traders.KeyForCharId(s.CharacterId) ?? Traders.KeyForCharId(s.Id);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static bool Register()
	{
		if (!AIInfluenceApi.IsReady)
		{
			return false;
		}
		AIInfluenceApi.Prompt.RegisterCharacterNotes("WesterosTrades", delegate(PromptSubject s)
		{
			try
			{
				if (s == null)
				{
					return (string)null;
				}
				return Traders.NotesForCharId(s.CharacterId) ?? Traders.NotesForCharId(s.Id);
			}
			catch
			{
				return (string)null;
			}
		});
		Mender.ModId = "WesterosTrades";
		Mender.Log = delegate(string m)
		{
			Cfg.Log(m);
		};
		Mender.Register("WesterosTrades", new ModAction
		{
			Name = "show_wares",
			Usage = "show_wares",
			Description = "Use when the player wants to see, buy or sell your goods and you are willing - you set out your wares for them.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					return t != null && t.PlayerPresent && KeyOf(t.Speaker) != null;
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				try
				{
					string id = ((c == null || c.Line == null) ? null : c.Line.SpeakerId);
					string key = Traders.KeyForCharId(id);
					Traders.Later(delegate
					{
						if (key == null)
						{
							Mission current = Mission.Current;
							Agent me = current?.MainAgent;
							if (me == null || Traders.I == null)
							{
								return;
							}
							Agent agent = (from a in current.Agents
								where a != null && a != me && a.IsHuman && a.IsActive() && Traders.I.ByChar(a.Character) != null
								orderby a.Position.DistanceSquared(me.Position)
								select a).FirstOrDefault();
							if (agent == null || agent.Position.DistanceSquared(me.Position) > 100f)
							{
								return;
							}
							key = Traders.I.ByChar(agent.Character).Key;
						}
						Traders.OpenRequest = key;
					});
				}
				catch (Exception ex2)
				{
					Cfg.Log("show_wares: " + ex2.Message);
				}
			}
		}, "mod:show_wares,show_wares");
		AIInfluenceApi.Prompt.RegisterTurnContext("WesterosTrades", delegate(PromptTurn t)
		{
			try
			{
				return Mender.Hint(t);
			}
			catch
			{
				return (string)null;
			}
		});
		try
		{
			Mender.Hook();
		}
		catch (Exception ex)
		{
			Cfg.Log("deed mender: " + ex.Message);
		}
		return true;
	}
}
