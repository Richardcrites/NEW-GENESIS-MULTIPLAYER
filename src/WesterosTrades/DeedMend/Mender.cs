using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using AIInfluence.Modding;

namespace DeedMend;

internal static class Mender
{
	private sealed class Reg
	{
		public string Name;

		public string Usage;

		public string Example;

		public Func<PromptTurn, bool> Avail;

		public Action<ModActionCall> Exec;
	}

	public sealed class Cand
	{
		public bool Att;

		public string Name;

		public string Params;

		public string Cmd;

		public string Id;

		public bool Warm;
	}

	private sealed class Raw
	{
		public string Resp;

		public List<Cand> Cands;

		public DateTime At;
	}

	private sealed class Seen
	{
		public string Speaker;

		public string Name;

		public string Resp;

		public IList<string> Cmds;

		public DateTime At;
	}

	public static string ModId = string.Empty;

	public static bool Core = false;

	public static bool Enabled = true;

	public static bool HintOn = true;

	public static Action<string> Log = delegate
	{
	};

	private static readonly object L = new object();

	private static readonly Dictionary<string, Reg> Acts = new Dictionary<string, Reg>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, KeyValuePair<bool, DateTime>> Offers = new Dictionary<string, KeyValuePair<bool, DateTime>>();

	private static readonly List<Raw> Raws = new List<Raw>();

	private static readonly List<Seen> Replies = new List<Seen>();

	private static readonly Dictionary<string, List<string>> DoneAfterAll = new Dictionary<string, List<string>>();

	private static bool _hooked;

	public static int Mended;

	public static int Missed;

	private static int _shape;

	private static bool _first;

	private static readonly Regex Letters = new Regex("[^a-z]+", RegexOptions.Compiled);

	public static IEnumerable<string> Names
	{
		get
		{
			lock (L)
			{
				return Acts.Keys.ToList();
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static void Register(string modId, ModAction a, string example = null)
	{
		if (a == null || string.IsNullOrEmpty(a.Name))
		{
			return;
		}
		Reg reg = new Reg();
		reg.Name = a.Name;
		reg.Usage = ((!string.IsNullOrWhiteSpace(a.Usage)) ? a.Usage.Trim() : a.Name);
		reg.Avail = a.IsAvailable;
		reg.Exec = a.Execute;
		Reg reg2 = reg;
		reg2.Example = example ?? AutoExample(reg2.Name, reg2.Usage);
		lock (L)
		{
			Acts[reg2.Name] = reg2;
		}
		Func<PromptTurn, bool> avail = reg2.Avail;
		string name = reg2.Name;
		a.IsAvailable = delegate(PromptTurn t)
		{
			bool flag = false;
			try
			{
				flag = avail == null || avail(t);
			}
			catch
			{
				flag = false;
			}
			try
			{
				if (t != null && t.Speaker != null && t.Speaker.Id != null)
				{
					lock (L)
					{
						Offers[t.Speaker.Id + "|" + name] = new KeyValuePair<bool, DateTime>(flag, DateTime.UtcNow);
					}
				}
			}
			catch
			{
			}
			return flag;
		};
		a.Description = Suffix(a.Description, reg2);
		AIInfluenceApi.Actions.Register(modId, a);
	}

	private static string Suffix(string d, Reg r)
	{
		d = Regex.Replace((d ?? string.Empty).TrimEnd(), "\\s*To do it, write in your deeds.*$", string.Empty, RegexOptions.Singleline).TrimEnd();
		if (!d.EndsWith("."))
		{
			d += ".";
		}
		return d + " Write it whole, the name twice, inside \"mod\": [\"" + r.Example + "\"].";
	}

	public static string AutoExample(string name, string usage)
	{
		string text = (usage ?? name).Trim();
		if (text.StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(4);
		}
		if (text.StartsWith(name + ",", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(name.Length + 1);
		}
		string input = (text.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase) ? text.Substring(name.Length + 1) : ((!text.Equals(name, StringComparison.OrdinalIgnoreCase)) ? text : string.Empty));
		input = Regex.Replace(input, "<([^>]*)>", delegate(Match m)
		{
			string text2 = m.Groups[1].Value.Trim();
			if (text2.Contains("|"))
			{
				return text2.Split('|')[0].Trim();
			}
			Match match = Regex.Match(text2, "e\\.g\\.\\s*([^,;]+)", RegexOptions.IgnoreCase);
			if (match.Success)
			{
				return match.Groups[1].Value.Trim();
			}
			Match match2 = Regex.Match(text2, "\\d+");
			return match2.Success ? match2.Value : "...";
		});
		input = NormParams(input);
		return "mod:" + name + "," + name + ((input.Length <= 0) ? string.Empty : (":" + input));
	}

	public static string Hint(PromptTurn t)
	{
		if (!HintOn || t == null || t.Speaker == null)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder();
		try
		{
			List<Reg> list;
			lock (L)
			{
				list = Acts.Values.ToList();
			}
			List<Reg> list2 = new List<Reg>();
			foreach (Reg item in list)
			{
				bool flag = false;
				try
				{
					flag = item.Avail == null || item.Avail(t);
				}
				catch
				{
				}
				if (flag)
				{
					list2.Add(item);
				}
			}
			List<string> value = null;
			lock (L)
			{
				if (DoneAfterAll.TryGetValue(t.Speaker.Id ?? string.Empty, out value))
				{
					DoneAfterAll.Remove(t.Speaker.Id);
				}
			}
			if (value != null && value.Count > 0)
			{
				stringBuilder.Append("Understood after all: in your last reply you wrote " + string.Join(", ", value.Select((string x) => "«" + x + "»")) + " in the wrong form, but it was understood and it HAS been done - whatever the note says. Do not do it again unless you mean to do it a second time. ");
			}
			if (Core)
			{
				stringBuilder.Append("Deeds form: each key of `deeds` is a section name exactly as listed (attitude, lie, where, mod...), and the chosen option goes inside it as a string - \"attitude\": [\"warmer:main_hero\"], never \"warmer\": \"main_hero\" or \"warmer:main_hero\" as a key. ");
			}
			if (list2.Count > 0)
			{
				Reg reg = list2.FirstOrDefault((Reg r) => r.Example.Contains(":" + r.Name + ":")) ?? list2[0];
				stringBuilder.Append("Every `mod` deed is copied whole with its name twice, inside the one \"mod\" list - e.g. \"mod\": [\"" + reg.Example + "\"]. Wrong: \"mod:" + reg.Name + ":...\" (name once), \"" + reg.Name + "\": ... or \"mod:" + reg.Name + "\": ... as a key.");
			}
		}
		catch
		{
		}
		string text = stringBuilder.ToString().Trim();
		return (text.Length <= 0) ? null : text;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static void Hook()
	{
		if (_hooked)
		{
			return;
		}
		_hooked = true;
		AIInfluenceApi.Events.RequestFinished += delegate(AiRequestInfo i)
		{
			try
			{
				OnFinished((i == null || !i.Success) ? null : i.ReplyText);
			}
			catch (Exception ex2)
			{
				Log("mender (answer): " + ex2.Message);
			}
		};
		AIInfluenceApi.Events.ReplyReceived += delegate(NpcReply r)
		{
			try
			{
				OnReply(r);
			}
			catch (Exception ex)
			{
				Log("mender (reply): " + ex.Message);
			}
		};
	}

	private static void OnFinished(string text)
	{
		if (!Enabled || string.IsNullOrEmpty(text))
		{
			return;
		}
		string resp;
		List<Cand> list = Parse(text, out resp);
		if (resp != null && !_first)
		{
			_first = true;
			Log("mender: reading the model's answers (" + ((!text.Contains("\"deeds\"")) ? "no deeds in this one" : "deeds visible") + ").");
		}
		if (text.IndexOf('{') < 0 && _shape++ < 3)
		{
			Log("mender: an answer with no JSON in it (" + Short(text, 90) + ") - nothing to mend.");
		}
		if (list == null || list.Count == 0)
		{
			return;
		}
		lock (L)
		{
			Trim();
			Seen seen = Replies.FirstOrDefault((Seen x) => Same(x.Resp, resp));
			if (seen != null)
			{
				Replies.Remove(seen);
				foreach (Cand item in list.Where((Cand k) => !k.Att))
				{
					Late(seen, item);
				}
				{
					foreach (Cand item2 in list.Where((Cand k) => k.Att))
					{
						Log("mender: " + seen.Name + "'s «" + ((!item2.Warm) ? "colder" : "warmer") + ":" + item2.Id + "» came too late to mend.");
					}
					return;
				}
			}
			Raws.Add(new Raw
			{
				Resp = resp,
				Cands = list,
				At = DateTime.UtcNow
			});
		}
	}

	private static void OnReply(NpcReply r)
	{
		if (!Enabled || r == null)
		{
			return;
		}
		lock (L)
		{
			Trim();
			Raw raw = Raws.LastOrDefault((Raw x) => Same(x.Resp, r.Text));
			if (raw == null && Raws.Count == 1 && (DateTime.UtcNow - Raws[0].At).TotalSeconds < 20.0 && string.IsNullOrEmpty(Raws[0].Resp))
			{
				raw = Raws[0];
			}
			if (raw == null)
			{
				Replies.Add(new Seen
				{
					Speaker = r.SpeakerId,
					Name = r.SpeakerName,
					Resp = r.Text,
					Cmds = ((r.Commands == null) ? new List<string>() : r.Commands.ToList()),
					At = DateTime.UtcNow
				});
				return;
			}
			Raws.Remove(raw);
			if (r.Commands == null)
			{
				r.Commands = new List<string>();
			}
			foreach (Cand i in raw.Cands)
			{
				if (i.Att)
				{
					if ((!(i.Id != "main_hero") || !(i.Id != r.AddressedId)) && !r.Commands.Any((string x) => (x ?? string.Empty).Trim().StartsWith("relation:" + i.Id + ",", StringComparison.OrdinalIgnoreCase)))
					{
						r.Commands.Add(i.Cmd);
						Mended++;
						Log("mender: " + r.SpeakerName + " - attitude written as «" + i.Params + "», added as " + i.Cmd + ".");
					}
				}
				else if (!Has(r.Commands, i.Name))
				{
					if (!Offered(r.SpeakerId, i.Name))
					{
						Missed++;
						Log("mender: " + r.SpeakerName + " wrote «" + i.Name + "», but it was not offered to them this turn - left undone.");
					}
					else
					{
						r.Commands.Add(i.Cmd);
						Mended++;
						Done(r.SpeakerId, i.Cmd);
						Log("mender: " + r.SpeakerName + " wrote " + i.Name + " in the wrong form - added as " + i.Cmd + ".");
					}
				}
			}
		}
	}

	private static void Late(Seen s, Cand k)
	{
		if (Has(s.Cmds, k.Name))
		{
			return;
		}
		Reg value;
		if (!Offered(s.Speaker, k.Name))
		{
			Missed++;
			Log("mender: " + s.Name + " wrote «" + k.Name + "», but it was not offered to them - left undone.");
		}
		else if (Acts.TryGetValue(k.Name, out value) && value.Exec != null)
		{
			ModActionCall modActionCall = new ModActionCall();
			modActionCall.Action = k.Name;
			modActionCall.Raw = k.Cmd;
			modActionCall.Parameters = ParamDict(k.Params);
			modActionCall.Line = new NpcLine
			{
				SpeakerId = s.Speaker,
				SpeakerName = s.Name,
				Text = (s.Resp ?? string.Empty)
			};
			ModActionCall obj = modActionCall;
			try
			{
				value.Exec(obj);
				Mended++;
				Done(s.Speaker, k.Cmd);
				Log("mender: " + s.Name + " wrote " + k.Name + " in the wrong form - run as " + k.Cmd + ".");
			}
			catch (Exception ex)
			{
				Log("mender: " + k.Name + " failed: " + ex.Message);
			}
		}
	}

	private static void Done(string speaker, string cmd)
	{
		if (!string.IsNullOrEmpty(speaker))
		{
			if (!DoneAfterAll.TryGetValue(speaker, out var value))
			{
				value = (DoneAfterAll[speaker] = new List<string>());
			}
			if (!value.Contains(cmd))
			{
				value.Add(cmd);
			}
		}
	}

	private static bool Offered(string speaker, string name)
	{
		KeyValuePair<bool, DateTime> value;
		return speaker != null && Offers.TryGetValue(speaker + "|" + name, out value) && value.Key && (DateTime.UtcNow - value.Value).TotalMinutes < 30.0;
	}

	private static bool Has(IEnumerable<string> cmds, string name)
	{
		if (cmds == null)
		{
			return false;
		}
		string a = "mod:" + name;
		return cmds.Any(delegate(string x)
		{
			string text = (x ?? string.Empty).Trim();
			return text.Equals(a, StringComparison.OrdinalIgnoreCase) || text.StartsWith(a + ",", StringComparison.OrdinalIgnoreCase) || text.StartsWith(a + ":", StringComparison.OrdinalIgnoreCase);
		});
	}

	private static void Trim()
	{
		DateTime now = DateTime.UtcNow;
		Raws.RemoveAll((Raw x) => (now - x.At).TotalSeconds > 90.0);
		Replies.RemoveAll((Seen x) => (now - x.At).TotalSeconds > 30.0);
		if (Replies.Count > 20)
		{
			Replies.RemoveRange(0, Replies.Count - 20);
		}
		if (Offers.Count <= 4000)
		{
			return;
		}
		foreach (string item in (from x in Offers
			where (now - x.Value.Value).TotalMinutes > 30.0
			select x.Key).ToList())
		{
			Offers.Remove(item);
		}
	}

	private static string NormText(string s)
	{
		return Letters.Replace((s ?? string.Empty).ToLowerInvariant(), string.Empty);
	}

	public static bool Same(string a, string b)
	{
		string text = NormText(a);
		string text2 = NormText(b);
		if (text.Length == 0 || text2.Length == 0)
		{
			return false;
		}
		if (text.Length < 16 || text2.Length < 16)
		{
			return text == text2;
		}
		string value = text.Substring(0, Math.Min(40, text.Length));
		string value2 = text2.Substring(0, Math.Min(40, text2.Length));
		return text2.Contains(value) || text.Contains(value2);
	}

	public static List<Cand> Parse(string text, out string resp)
	{
		resp = null;
		List<Cand> list = new List<Cand>();
		int num = text.IndexOf('{');
		int num2 = text.LastIndexOf('}');
		Dictionary<string, object> dictionary = null;
		if (num >= 0 && num2 > num)
		{
			try
			{
				dictionary = new JavaScriptSerializer().DeserializeObject(text.Substring(num, num2 - num + 1)) as Dictionary<string, object>;
			}
			catch
			{
				dictionary = null;
			}
		}
		if (dictionary == null)
		{
			Match match = Regex.Match(text, "\"response\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)");
			if (match.Success)
			{
				resp = Regex.Unescape(match.Groups[1].Value);
			}
			{
				foreach (Match item in Regex.Matches(text, "\"(mod:[^\"]+)\""))
				{
					AddMod(list, item.Groups[1].Value, null);
				}
				return list;
			}
		}
		if (dictionary.TryGetValue("response", out var value) && value is string)
		{
			resp = (string)value;
		}
		if (!dictionary.TryGetValue("deeds", out value))
		{
			return list;
		}
		if (!(value is Dictionary<string, object> dictionary2))
		{
			foreach (string item2 in Strings(value))
			{
				if (item2.TrimStart().StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
				{
					AddMod(list, item2, null);
				}
			}
			return list;
		}
		foreach (KeyValuePair<string, object> item3 in dictionary2)
		{
			string text2 = (item3.Key ?? string.Empty).Trim();
			string text3 = text2.ToLowerInvariant();
			if (text3 == "mod")
			{
				foreach (string item4 in Strings(item3.Value))
				{
					AddMod(list, (!item4.TrimStart().StartsWith("mod:", StringComparison.OrdinalIgnoreCase)) ? ("mod:" + item4) : item4, null);
				}
				if (!(item3.Value is Dictionary<string, object> dictionary3))
				{
					continue;
				}
				foreach (KeyValuePair<string, object> item5 in dictionary3)
				{
					AddMod(list, (!item5.Key.StartsWith("mod:", StringComparison.OrdinalIgnoreCase)) ? ("mod:" + item5.Key) : item5.Key, item5.Value);
				}
				continue;
			}
			if (text3.StartsWith("mod:"))
			{
				AddMod(list, text2, item3.Value);
				continue;
			}
			if (Known(NameOf(text2)))
			{
				AddMod(list, "mod:" + text2, item3.Value);
				continue;
			}
			if (Core && (text3 == "warmer" || text3 == "colder"))
			{
				foreach (string item6 in Strings(item3.Value))
				{
					AddAtt(list, text3, item6, text2 + ": " + item6);
				}
				continue;
			}
			if (Core && (text3.StartsWith("warmer:") || text3.StartsWith("colder:")))
			{
				AddAtt(list, text3.Substring(0, 6), text2.Substring(7), text2);
				continue;
			}
			if (Core && text3 == "attitude")
			{
				foreach (object item7 in Items(item3.Value))
				{
					string text4 = item7 as string;
					Dictionary<string, object> dictionary4 = item7 as Dictionary<string, object>;
					if (text4 != null)
					{
						string[] array = text4.Split(':');
						if (array.Length == 2 && (array[1].Trim() == "warmer" || array[1].Trim() == "colder"))
						{
							AddAtt(list, array[1].Trim(), array[0], text4);
						}
					}
					else
					{
						if (dictionary4 == null)
						{
							continue;
						}
						foreach (KeyValuePair<string, object> item8 in dictionary4)
						{
							string text5 = item8.Key.Trim().ToLowerInvariant();
							string text6 = Convert.ToString(item8.Value ?? string.Empty).Trim();
							if (text5 == "warmer" || text5 == "colder")
							{
								AddAtt(list, text5, text6, item8.Key + ": " + text6);
							}
							else if (text6 == "warmer" || text6 == "colder")
							{
								AddAtt(list, text6, item8.Key, item8.Key + ": " + text6);
							}
						}
					}
				}
				continue;
			}
			foreach (string item9 in Strings(item3.Value))
			{
				if (item9.TrimStart().StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
				{
					AddMod(list, item9, null);
				}
			}
		}
		return list;
	}

	private static IEnumerable<object> Items(object v)
	{
		if (v == null)
		{
			yield break;
		}
		object[] arr = v as object[];
		ArrayList list = v as ArrayList;
		if (arr != null)
		{
			object[] array = arr;
			for (int i = 0; i < array.Length; i++)
			{
				yield return array[i];
			}
			yield break;
		}
		if (list != null)
		{
			IEnumerator enumerator = list.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					yield return enumerator.Current;
				}
				yield break;
			}
			finally
			{
				IDisposable disposable;
				IDisposable disposable2 = (disposable = enumerator as IDisposable);
				if (disposable != null)
				{
					disposable2.Dispose();
				}
			}
		}
		yield return v;
	}

	private static IEnumerable<string> Strings(object v)
	{
		foreach (object x in Items(v))
		{
			string s = x as string;
			if (!string.IsNullOrWhiteSpace(s))
			{
				yield return s;
			}
		}
	}

	private static bool Known(string name)
	{
		lock (L)
		{
			return name != null && Acts.ContainsKey(name);
		}
	}

	private static string NameOf(string s)
	{
		Match match = Regex.Match((s ?? string.Empty).Trim(), "^(?:mod:)?([A-Za-z][A-Za-z0-9_]*)");
		return (!match.Success) ? null : match.Groups[1].Value.ToLowerInvariant();
	}

	private static void AddAtt(List<Cand> c, string which, string id, string as_)
	{
		id = (id ?? string.Empty).Trim().Trim('`', '\'', '"');
		if (Regex.IsMatch(id, "^[A-Za-z0-9_]+$"))
		{
			bool flag = which.StartsWith("warm");
			if (!c.Any((Cand x) => x.Att && x.Id == id))
			{
				c.Add(new Cand
				{
					Att = true,
					Id = id,
					Warm = flag,
					Params = as_,
					Cmd = "relation:" + id + ",change:" + ((!flag) ? "negative" : "positive")
				});
			}
		}
	}

	public static void AddMod(List<Cand> c, string line, object val)
	{
		string text = (line ?? string.Empty).Trim();
		if (text.StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(4).TrimStart();
		}
		Match match = Regex.Match(text, "^([A-Za-z][A-Za-z0-9_]*)");
		if (!match.Success)
		{
			return;
		}
		string name = match.Groups[1].Value.ToLowerInvariant();
		string text2 = text.Substring(match.Length).TrimStart();
		string empty = string.Empty;
		if (!text2.StartsWith(","))
		{
			empty = ((!text2.StartsWith(":")) ? text2 : text2.Substring(1));
		}
		else
		{
			string text3 = text2.Substring(1).TrimStart();
			if (text3.StartsWith(name, StringComparison.OrdinalIgnoreCase))
			{
				string text4 = text3.Substring(name.Length).TrimStart();
				empty = ((!text4.StartsWith(":")) ? text4 : text4.Substring(1));
			}
			else
			{
				empty = text3;
			}
		}
		if (empty.Trim().Length == 0 && val != null && !(val is bool))
		{
			string text5 = val as string;
			Dictionary<string, object> dictionary = val as Dictionary<string, object>;
			if (text5 != null)
			{
				text5 = text5.Trim();
				if (text5.StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
				{
					AddMod(c, text5, null);
					return;
				}
				if (text5.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase))
				{
					text5 = text5.Substring(name.Length + 1);
				}
				if (!text5.Equals("true", StringComparison.OrdinalIgnoreCase) && !text5.Equals("yes", StringComparison.OrdinalIgnoreCase) && !text5.Equals(name, StringComparison.OrdinalIgnoreCase))
				{
					empty = text5;
				}
			}
			else if (dictionary != null)
			{
				empty = string.Join(";", dictionary.Select((KeyValuePair<string, object> e) => e.Key + "=" + Convert.ToString(e.Value)));
			}
			else
			{
				string text6 = Strings(val).FirstOrDefault();
				if (text6 != null)
				{
					AddMod(c, "mod:" + name + "," + name + ":" + ((!text6.StartsWith(name + ":")) ? text6 : text6.Substring(name.Length + 1)), null);
					return;
				}
			}
		}
		Reg value;
		lock (L)
		{
			if (!Acts.TryGetValue(name, out value))
			{
				return;
			}
		}
		if (!c.Any((Cand x) => !x.Att && x.Name == name))
		{
			empty = NormParams(empty);
			if (!value.Usage.Contains(":"))
			{
				empty = string.Empty;
			}
			c.Add(new Cand
			{
				Name = name,
				Params = empty,
				Cmd = "mod:" + name + "," + name + ((empty.Length <= 0) ? string.Empty : (":" + empty))
			});
		}
	}

	public static string NormParams(string p)
	{
		p = (p ?? string.Empty).Trim().Trim('"');
		if (p.Length == 0)
		{
			return string.Empty;
		}
		if (!p.Contains("="))
		{
			p = Regex.Replace(p, "(^|[,;]\\s*)([A-Za-z_][A-Za-z0-9_]*)\\s*:\\s*", "$1$2=");
		}
		p = Regex.Replace(p, "\\s*,\\s*(?=[A-Za-z_][A-Za-z0-9_]*\\s*=)", ";");
		p = Regex.Replace(p, "\\s*;\\s*", ";");
		p = Regex.Replace(p, "([A-Za-z_][A-Za-z0-9_]*)\\s*=\\s*", "$1=");
		return p.Trim().TrimEnd(';').Trim();
	}

	public static Dictionary<string, string> ParamDict(string p)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		string text = null;
		string[] array = (p ?? string.Empty).Split(';');
		foreach (string text2 in array)
		{
			Match match = Regex.Match(text2, "^\\s*([A-Za-z_][A-Za-z0-9_]*)\\s*=(.*)$", RegexOptions.Singleline);
			if (match.Success)
			{
				text = match.Groups[1].Value;
				dictionary[text] = match.Groups[2].Value.Trim();
			}
			else if (text != null)
			{
				dictionary[text] = dictionary[text] + ";" + text2;
			}
		}
		return dictionary;
	}

	private static string Short(string s, int n)
	{
		s = (s ?? string.Empty).Replace('\n', ' ').Replace('\r', ' ');
		return (s.Length > n) ? (s.Substring(0, n) + "...") : s;
	}
}
