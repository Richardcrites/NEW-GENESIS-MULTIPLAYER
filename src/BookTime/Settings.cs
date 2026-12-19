namespace BookTime;

public class Settings
{
	public int SettingsVersion = 5;

	public bool BookCalendar = true;

	public bool LongDates;

	public float DayScale = 1f;

	public int StartYearAC = 298;

	public bool NightCamps = true;

	public bool CampYourParty = true;

	public bool CampYourHost = true;

	public bool CampEveryLord = true;

	public int CampFromHour = 21;

	public int CampBreakHour = 6;

	public float CampPushOn = 10f;

	public float CampDangerRange = 6f;

	public bool CampMessages = true;

	public bool OccasionTourneys = true;

	public bool VanillaTournaments;

	public float TourneysPerYear = 6f;

	public float TourneyLeadDays = 21f;

	public float TourneyDays = 3f;

	public int LordsToTourney = 6;

	public bool OccasionFeasts = true;

	public bool HostToFeasts = true;

	public float FeastLeadDays = 7f;

	public bool Announce = true;

	public bool PaceMatchCamps = true;

	public bool PaceSieges = true;

	public float SiegeLength = 1.5f;

	public bool PaceArmies = true;

	public float ArmyGatherWait = 1f;

	public float ArmyCohesionLoss = 1f;

	public bool SteadyMarches = true;

	public float SteadyCommit = 0.35f;

	public float SteadyMaxDays = 6f;

	public float DistanceCare = 0.5f;
}
