using TaleWorlds.CampaignSystem;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class BringKnightLogic : MissionLogic
{
	private readonly Hero _k;

	private float _t;

	private bool _done;

	public BringKnightLogic(Hero k)
	{
		_k = k;
	}

	public override void OnMissionTick(float dt)
	{
		if (!_done && !((_t += dt) < 4f))
		{
			_done = true;
			Agent agent = SceneCast.Bring(_k, 5f);
			if (agent != null && base.Mission.MainAgent != null)
			{
				agent.SetLookAgent(base.Mission.MainAgent);
			}
		}
	}
}
