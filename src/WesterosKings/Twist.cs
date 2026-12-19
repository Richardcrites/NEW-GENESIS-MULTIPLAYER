namespace WesterosKings;

internal class Twist
{
	public string Text;

	public string Hook;

	public string Done;

	public int Cul;

	public int Crowd;

	public Twist(string text, string hook = null, int cul = 0, int crowd = 0, string done = null)
	{
		Text = text;
		Hook = hook;
		Cul = cul;
		Crowd = crowd;
		Done = done;
	}
}
