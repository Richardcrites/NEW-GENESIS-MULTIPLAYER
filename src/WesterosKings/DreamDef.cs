using System;

namespace WesterosKings;

internal class DreamDef
{
	public string Id;

	public string Kind;

	public Func<bool> When = () => true;

	public Func<string> Text;

	public float W = 1f;

	public DreamDef(string id, string kind, Func<string> text, float w = 1f, Func<bool> when = null)
	{
		Id = id;
		Kind = kind;
		Text = text;
		W = w;
		if (when != null)
		{
			When = when;
		}
	}
}
