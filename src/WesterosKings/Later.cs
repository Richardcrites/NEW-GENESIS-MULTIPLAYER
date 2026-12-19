using System;
using System.Collections.Generic;

namespace WesterosKings;

public static class Later
{
	private static readonly List<KeyValuePair<float, Action>> Q = new List<KeyValuePair<float, Action>>();

	private static float _t;

	public static void Run(Action a)
	{
		if (a == null)
		{
			return;
		}
		if (Scheduler.Ambient)
		{
			Action inner = a;
			a = delegate
			{
				bool ambient = Scheduler.Ambient;
				Scheduler.Ambient = true;
				try
				{
					inner();
				}
				finally
				{
					Scheduler.Ambient = ambient;
				}
			};
		}
		lock (Q)
		{
			Q.Add(new KeyValuePair<float, Action>(_t + 0.2f, a));
		}
	}

	public static void Tick(float dt)
	{
		_t += dt;
		List<Action> list = null;
		lock (Q)
		{
			for (int num = Q.Count - 1; num >= 0; num--)
			{
				if (Q[num].Key <= _t)
				{
					(list ?? (list = new List<Action>())).Add(Q[num].Value);
					Q.RemoveAt(num);
				}
			}
		}
		if (list == null)
		{
			return;
		}
		for (int num2 = list.Count - 1; num2 >= 0; num2--)
		{
			try
			{
				list[num2]();
			}
			catch (Exception ex)
			{
				Cfg.Log("later: " + ex);
			}
		}
	}
}
