namespace WesterosTrades;

public static class Names
{
	private static readonly string[] M = new string[24]
	{
		"Harwin", "Wat", "Willam", "Hal", "Tom", "Alyn", "Cley", "Dick", "Gage", "Hod",
		"Jeren", "Lew", "Mudge", "Osmund", "Pate", "Ralf", "Rob", "Todder", "Tim", "Will",
		"Ben", "Colin", "Garth", "Merrett"
	};

	private static readonly string[] F = new string[14]
	{
		"Alys", "Bella", "Jeyne", "Lanna", "Mya", "Nella", "Sarra", "Tansy", "Ella", "Kella",
		"Marei", "Jonquil", "Hilly", "Willow"
	};

	private static readonly string[] DM = new string[12]
	{
		"Dagos", "Joss", "Mellos", "Nymor", "Qoren", "Timoth", "Talar", "Arron", "Ormond", "Dickon",
		"Edric", "Lewyn"
	};

	private static readonly string[] DF = new string[10] { "Jayne", "Sylva", "Nym", "Ynys", "Tyana", "Lamora", "Elya", "Myria", "Obella", "Larra" };

	private static readonly string[] NM = new string[12]
	{
		"Hallis", "Hod", "Jonnel", "Wyl", "Cley", "Osric", "Hother", "Lew", "Gage", "Ben",
		"Harwood", "Rickard"
	};

	private static readonly string[] NF = new string[10] { "Beth", "Jonelle", "Morra", "Nan", "Wylla", "Lyra", "Meggett", "Alys", "Alla", "Sarra" };

	private static readonly string[] IM = new string[10] { "Dagmer", "Harrag", "Tarle", "Wex", "Rolfe", "Ulf", "Gorm", "Rus", "Torwold", "Maron" };

	private static readonly string[] IF = new string[8] { "Gwin", "Sigrin", "Esgred", "Gyleen", "Hilde", "Ragna", "Sela", "Thora" };

	public static string Pick(string culture, bool female, int seed)
	{
		string[] array;
		switch (culture)
		{
		case "aserai":
			array = ((!female) ? DM : DF);
			break;
		case "battania":
		case "skagosi":
		case "freefolk":
		case "nightswatch":
			array = ((!female) ? NM : NF);
			break;
		case "sturgia":
			array = ((!female) ? IM : IF);
			break;
		default:
			array = ((!female) ? M : F);
			break;
		}
		return array[seed % array.Length];
	}
}
