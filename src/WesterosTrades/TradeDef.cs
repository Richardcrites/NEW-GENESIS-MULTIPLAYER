using System.Collections.Generic;

namespace WesterosTrades;

public class TradeDef
{
	public string Id = string.Empty;

	public string Name = string.Empty;

	public string Shop = string.Empty;

	public string Look = "worker";

	public int FemalePct;

	public int Gold = 2000;

	public List<StockGroup> Groups = new List<StockGroup>();
}
