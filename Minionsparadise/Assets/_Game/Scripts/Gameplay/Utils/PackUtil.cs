public static class PackUtil
{
	public static bool HasPurchasedEnough(global::Kampai.Game.PackDefinition packDefinition, global::Kampai.Game.IPlayerService playerService)
	{
		if (packDefinition == null || playerService == null)
		{
			return false;
		}
		int purchasedCount = playerService.GetPurchasedQuanityByUpsellID(packDefinition.ID);
		if (packDefinition.ID == 50001 || (packDefinition.ID >= 55021 && packDefinition.ID <= 55035) || packDefinition.LocalizedKey == "CodeRedemption")
		{
			return purchasedCount >= 1;
		}
		global::Kampai.Game.SalePackDefinition salePack = packDefinition as global::Kampai.Game.SalePackDefinition;
		if (salePack != null && (salePack.Type == global::Kampai.Game.SalePackType.StarterPack || salePack.Type == global::Kampai.Game.SalePackType.Redeemable))
		{
			return purchasedCount >= 1;
		}
		if (packDefinition.CanBuyThisManyTimes > 0)
		{
			return purchasedCount >= packDefinition.CanBuyThisManyTimes;
		}
		return false;
	}

	public static bool IsAudible(int id, global::Kampai.Game.PackDefinition packDefinition)
	{
		if (packDefinition.AudibleItemList == null)
		{
			return false;
		}
		return packDefinition.AudibleItemList.Contains(id);
	}

	public static bool IsItemExclusive(int id, global::Kampai.Game.PackDefinition packDefinition)
	{
		if (packDefinition.ExclusiveItemList == null)
		{
			return false;
		}
		return packDefinition.ExclusiveItemList.Contains(id);
	}
}
