using System;

namespace WesterosKings;

public class AiAction
{
	public string Name;

	public string Usage;

	public string Description;

	public string Example;

	public Func<string, bool> Who;

	public Action<string, Func<string, string>, string> Run;
}
