using System.Collections.Generic;

namespace WesterosKings;

public class LessonsState
{
	public int LessonDay = -1;

	public int CampDay = -1;

	public int CampHours;

	public List<string> Taught = new List<string>();

	public bool Pending;
}
