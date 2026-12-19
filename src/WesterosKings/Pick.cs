using System;

namespace WesterosKings;

public class Pick
{
	public string Label;

	public string Hint;

	public Action Do;

	public string WhyNot;

	public Pick(string label, Action act, string hint = null, string whyNot = null)
	{
		Label = label;
		Do = act;
		Hint = hint;
		WhyNot = whyNot;
	}
}
