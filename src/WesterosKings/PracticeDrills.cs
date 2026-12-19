using System;
using System.Linq;
using System.Reflection;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

internal static class PracticeDrills
{
	private static Assembly _asm;

	private static bool _looked;

	private const BindingFlags PS = BindingFlags.Static | BindingFlags.Public;

	private static Assembly Asm
	{
		get
		{
			if (!_looked)
			{
				_looked = true;
				_asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(delegate(Assembly a)
				{
					try
					{
						return a.GetName().Name == "IPPracticeDrills" || a.GetType("PracticeDrills.Drill") != null;
					}
					catch
					{
						return false;
					}
				});
			}
			return _asm;
		}
	}

	public static bool Available => M("PracticeDrills.Drill", "Start", new Type[2]
	{
		typeof(bool),
		typeof(bool)
	}) != null && M("PracticeDrills.Drill", "CanStart") != null;

	public static bool InScene
	{
		get
		{
			try
			{
				Mission current = Mission.Current;
				Assembly a = Asm;
				return current != null && a != null && current.MissionBehaviors.Any((MissionBehavior b) => b != null && b.GetType().Assembly == a);
			}
			catch
			{
				return false;
			}
		}
	}

	public static bool CampPitched
	{
		get
		{
			try
			{
				MethodInfo methodInfo = M("PracticeDrills.CampState", "Here");
				return methodInfo != null && (bool)methodInfo.Invoke(null, null);
			}
			catch
			{
				return false;
			}
		}
	}

	private static Type T(string n)
	{
		Assembly asm = Asm;
		return (!(asm != null)) ? null : asm.GetType(n);
	}

	private static MethodInfo M(string type, string name, Type[] args = null)
	{
		Type type2 = T(type);
		if (type2 == null)
		{
			return null;
		}
		return (args != null) ? type2.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, args, null) : type2.GetMethod(name, BindingFlags.Static | BindingFlags.Public);
	}

	public static void PitchCamp()
	{
		try
		{
			MethodInfo methodInfo = M("PracticeDrills.CampState", "StartPitching");
			if (methodInfo != null)
			{
				methodInfo.Invoke(null, null);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("Practice Drills pitch: " + ex.Message);
		}
	}

	public static string CanStart()
	{
		try
		{
			MethodInfo methodInfo = M("PracticeDrills.Drill", "CanStart");
			if (methodInfo == null)
			{
				return "Practice Drills isn't installed.";
			}
			object[] array = new object[1];
			return (!(bool)methodInfo.Invoke(null, array)) ? ((array[0] as string) ?? "Practice Drills can't start now.") : null;
		}
		catch (Exception ex)
		{
			return "Practice Drills: " + ex.Message;
		}
	}

	public static bool Start(bool march)
	{
		try
		{
			MethodInfo methodInfo = M("PracticeDrills.Drill", "Start", new Type[2]
			{
				typeof(bool),
				typeof(bool)
			});
			if (methodInfo == null)
			{
				return false;
			}
			methodInfo.Invoke(null, new object[2] { march, march });
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log("Practice Drills start: " + (ex.InnerException ?? ex).Message);
			return false;
		}
	}
}
