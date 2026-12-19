using System.Globalization;

namespace BookTime;

public class CampRecord
{
	public string Id = string.Empty;

	public string TargetSettlement = string.Empty;

	public bool WasLocked;

	public bool HasPoint;

	public float X;

	public float Y;

	public string Line()
	{
		return string.Join("|", Id, (!WasLocked) ? "0" : "1", TargetSettlement, (!HasPoint) ? "0" : "1", X.ToString("R", CultureInfo.InvariantCulture), Y.ToString("R", CultureInfo.InvariantCulture));
	}

	public static CampRecord Parse(string s)
	{
		string[] array = (s ?? string.Empty).Split('|');
		if (array.Length < 6 || array[0].Length == 0)
		{
			return null;
		}
		float.TryParse(array[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
		float.TryParse(array[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2);
		CampRecord campRecord = new CampRecord();
		campRecord.Id = array[0];
		campRecord.WasLocked = array[1] == "1";
		campRecord.TargetSettlement = array[2];
		campRecord.HasPoint = array[3] == "1";
		campRecord.X = result;
		campRecord.Y = result2;
		return campRecord;
	}
}
