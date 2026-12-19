using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public abstract class WkSystem
{
	public abstract string Name { get; }

	public virtual bool Enabled => true;

	public virtual void Register()
	{
	}

	public virtual void Session(CampaignGameStarter st)
	{
	}

	public virtual void Hourly()
	{
	}

	public virtual void Daily()
	{
	}

	public virtual void Tick(float dt)
	{
	}

	public virtual void OnMission(Mission m)
	{
	}

	public virtual string Notes(Hero h)
	{
		return null;
	}

	public virtual IEnumerable<Hero> Subjects()
	{
		yield break;
	}

	public virtual object SaveState()
	{
		return null;
	}

	public virtual void LoadState(string json)
	{
	}

	protected static T FromJson<T>(string json) where T : class, new()
	{
		try
		{
			return (!string.IsNullOrEmpty(json)) ? (Store.Js.Deserialize<T>(json) ?? new T()) : new T();
		}
		catch (Exception ex)
		{
			Cfg.Log("state read: " + ex.Message);
			return new T();
		}
	}
}
