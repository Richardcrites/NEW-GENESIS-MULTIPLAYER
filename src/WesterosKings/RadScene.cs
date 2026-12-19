using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;

namespace WesterosKings;

internal class RadScene
{
	public string Type;

	public string Where;

	public string Hook;

	public string Situation;

	public string VoiceId;

	public string ChallengerId;

	public string How;

	public bool Staged;

	public bool Done;

	public bool RoadCol;

	public bool VoiceAtSpot;

	public int MeetBond;

	public string Mech;

	public string DoneText;

	public string Tip;

	public string Place;

	public int Relief;

	public int Twist = -1;

	public bool NoDeed;

	public int Culprits;

	public int Crowd;

	public string CrowdKind;

	public string CulpritKind;

	public Settlement Town;

	public static RadScene Current;

	public Hero Voice
	{
		get
		{
			string id = VoiceId;
			return (!string.IsNullOrEmpty(id)) ? Hero.FindFirst((Hero h) => h.StringId == id) : null;
		}
	}
}
