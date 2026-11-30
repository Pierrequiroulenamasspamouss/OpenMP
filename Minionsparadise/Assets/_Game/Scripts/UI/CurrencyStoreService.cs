namespace Kampai.UI
{
	public class CurrencyStoreService : global::Kampai.UI.ICurrencyStoreService
	{
		public global::Kampai.Util.IKampaiLogger logger = global::Elevation.Logging.LogManager.GetClassLogger("CurrencyStoreService") as global::Kampai.Util.IKampaiLogger;

		private global::Kampai.UI.CurrencyStoreLocalState localState;

		private global::System.Collections.Generic.Dictionary<int, global::System.Collections.Generic.List<int>> badgeIgnoreList = new global::System.Collections.Generic.Dictionary<int, global::System.Collections.Generic.List<int>>();

		[Inject]
		public global::Kampai.Game.IPlayerService playerService { get; set; }

		[Inject]
		public global::Kampai.Game.IDefinitionService definitionService { get; set; }

		[Inject]
		public ILocalPersistanceService localPersistanceService { get; set; }

		[Inject]
		public global::Kampai.Common.ICoppaService coppaService { get; set; }

		[Inject]
		public global::Kampai.Game.ITimeService timeService { get; set; }

		[Inject]
		public global::Kampai.Main.ILocalizationService localeService { get; set; }

		[Inject]
		public global::Kampai.Game.IQuestService questService { get; set; }

		[PostConstruct]
		public void PostConstruct()
		{
			LoadPersist();
		}

		public void Initialize()
		{
			global::System.Collections.Generic.IList<global::Kampai.Game.CurrencyStoreCategoryDefinition> currencyStoreCategoryDefinitions = definitionService.GetCurrencyStoreCategoryDefinitions();
			for (int i = 0; i < currencyStoreCategoryDefinitions.Count; i++)
			{
				global::Kampai.Game.CurrencyStoreCategoryDefinition currencyStoreCategoryDefinition = currencyStoreCategoryDefinitions[i];
				int iD = currencyStoreCategoryDefinition.ID;
				for (int j = 0; j < currencyStoreCategoryDefinition.StoreItemDefinitionIDs.Count; j++)
				{
					int num = currencyStoreCategoryDefinition.StoreItemDefinitionIDs[j];
					global::Kampai.Game.StoreItemDefinition definition;
					if (!definitionService.TryGet<global::Kampai.Game.StoreItemDefinition>(num, out definition))
					{
						logger.Warning("Unable to find store item def with id: {0}", num);
					}
					else if (!definition.EnableBadging)
					{
						if (badgeIgnoreList.ContainsKey(iD))
						{
							badgeIgnoreList[iD].Add(num);
							continue;
						}
						global::System.Collections.Generic.List<int> list = new global::System.Collections.Generic.List<int>();
						list.Add(num);
						badgeIgnoreList.Add(iD, list);
					}
				}
			}
		}

		public bool IsValidCurrencyItem(int id, global::Kampai.Game.StoreCategoryType type, bool countInLocked = true)
		{
			global::Kampai.Game.StoreItemDefinition def;
			if (!definitionService.TryGet<global::Kampai.Game.StoreItemDefinition>(id, out def))
			{
				return false;
			}
			if (def.Type == global::Kampai.Game.StoreItemType.Redeemable)
			{
				return false;
			}


			global::Kampai.Game.CurrencyItemDefinition currencyDef;
			if (!definitionService.TryGet<global::Kampai.Game.CurrencyItemDefinition>(def.ReferencedDefID, out currencyDef))
			{
				return false;
			}

			if (def.Type == global::Kampai.Game.StoreItemType.SalePack)
			{
				global::Kampai.Game.PackDefinition packDef = GetCurrencyStorePackDefinition(def.ReferencedDefID);
				if (packDef != null)
				{
					global::Kampai.Game.SalePackDefinition salePack = packDef as global::Kampai.Game.SalePackDefinition;
					if (salePack != null && salePack.Type == global::Kampai.Game.SalePackType.Redeemable)
					{
						return false;
					}
					if (packDef.LocalizedKey == "CodeRedemption" || (!string.IsNullOrEmpty(packDef.SKU) && packDef.SKU.IndexOf("REDEMPTION", global::System.StringComparison.OrdinalIgnoreCase) >= 0))
					{
						return false;
					}

					// Check server-updated dates on the Pack itself
					global::Kampai.Util.IUTCRangeable rangeable = packDef as global::Kampai.Util.IUTCRangeable;
					if (rangeable != null && !timeService.WithinRange(rangeable, true))
					{
						return false;
					}

					if (PackUtil.HasPurchasedEnough(packDef, playerService))
					{
						return false;
					}
					
					return true;
				}
				
				// Fallback: If it's a SalePack but no PackDefinition found (e.g. basic currency),
				// use the StoreItemDefinition's own IsOnSale check.
			}
			
			if (!def.IsOnSale(global::UnityEngine.Application.platform, timeService, localeService, logger))
			{
				// For non-packs (or basic currency), use original StoreItem date check
				return false;
			}

			return true;
		}

		public bool ShouldPackBeVisuallyLocked(global::Kampai.Game.PackDefinition packDef)
		{
			if (packDef.UnlockLevel > 0 && (int)playerService.GetQuantity(global::Kampai.Game.StaticItem.LEVEL_ID) < packDef.UnlockLevel)
			{
				return true;
			}
			return false;
		}

		private bool ShouldItemBeMarkedAsViewed(global::Kampai.Game.StoreItemDefinition storeItemDef)
		{
			if (storeItemDef.Type != global::Kampai.Game.StoreItemType.SalePack)
			{
				return true;
			}
			global::Kampai.Game.PackDefinition definition = GetCurrencyStorePackDefinition(storeItemDef.ReferencedDefID);
			return definition != null && !ShouldPackBeVisuallyLocked(definition);
		}

		public bool HasPurchasedEnough(global::Kampai.Game.PackDefinition currencyStorePackDefinition)
		{
			return PackUtil.HasPurchasedEnough(currencyStorePackDefinition, playerService);
		}

		public global::Kampai.Game.PackDefinition GetCurrencyStorePackDefinition(int packDefinitionId)
		{
			global::Kampai.Game.CurrencyStorePackDefinition currencyDef;
			if (definitionService.TryGet<global::Kampai.Game.CurrencyStorePackDefinition>(packDefinitionId, out currencyDef))
			{
				return currencyDef;
			}
			global::Kampai.Game.SalePackDefinition saleDef;
			if (definitionService.TryGet<global::Kampai.Game.SalePackDefinition>(packDefinitionId, out saleDef))
			{
				return saleDef;
			}
			logger.Error("The Store Pack you are trying to find doesn't exist, id: {0}", packDefinitionId);
			return null;
		}

		public int GetBadgeCount(global::Kampai.Game.CurrencyStoreCategoryDefinition currencyStoreCategoryDef)
		{
			int num = 0;
			int iD = currencyStoreCategoryDef.ID;
			for (int i = 0; i < currencyStoreCategoryDef.StoreItemDefinitionIDs.Count; i++)
			{
				int num2 = currencyStoreCategoryDef.StoreItemDefinitionIDs[i];
				if ((!badgeIgnoreList.ContainsKey(iD) || !badgeIgnoreList[iD].Contains(num2)) && (!localState.ItemsViewedMap.ContainsKey(iD) || !localState.ItemsViewedMap[iD].Contains(num2)) && IsValidCurrencyItem(num2, currencyStoreCategoryDef.StoreCategoryType, false) && ShouldItemBeMarkedAsViewed(definitionService.Get<global::Kampai.Game.StoreItemDefinition>(num2)))
				{
					num++;
				}
			}
			return num;
		}

		public void MarkCategoryAsViewed(int categoryDefinitionID)
		{
			global::Kampai.Game.CurrencyStoreCategoryDefinition currencyStoreCategoryDef = definitionService.Get<global::Kampai.Game.CurrencyStoreCategoryDefinition>(categoryDefinitionID);
			MarkCategoryAsViewed(currencyStoreCategoryDef);
		}

		public void MarkCategoryAsViewed(global::Kampai.Game.CurrencyStoreCategoryDefinition currencyStoreCategoryDef)
		{
			int iD = currencyStoreCategoryDef.ID;
			for (int i = 0; i < currencyStoreCategoryDef.StoreItemDefinitionIDs.Count; i++)
			{
				int num = currencyStoreCategoryDef.StoreItemDefinitionIDs[i];
				if ((!badgeIgnoreList.ContainsKey(iD) || !badgeIgnoreList[iD].Contains(num)) && (!localState.ItemsViewedMap.ContainsKey(iD) || !localState.ItemsViewedMap[iD].Contains(num)) && IsValidCurrencyItem(num, currencyStoreCategoryDef.StoreCategoryType, false) && ShouldItemBeMarkedAsViewed(definitionService.Get<global::Kampai.Game.StoreItemDefinition>(num)))
				{
					if (!localState.ItemsViewedMap.ContainsKey(iD))
					{
						global::System.Collections.Generic.List<int> list = new global::System.Collections.Generic.List<int>();
						list.Add(num);
						localState.ItemsViewedMap.Add(iD, list);
					}
					else
					{
						localState.ItemsViewedMap[iD].Add(num);
					}
				}
			}
			PersistLocalState();
		}

		private void PersistLocalState()
		{
			if (localState != null)
			{
				try
				{
					string data = global::Newtonsoft.Json.JsonConvert.SerializeObject(localState);
					localPersistanceService.PutDataPlayer("CurrencyStoreLocalSave", data);
					return;
				}
				catch (global::Newtonsoft.Json.JsonSerializationException ex)
				{
					logger.Error("PersistLocalState(): Json Parse Err: {0}", ex);
					return;
				}
			}
			localPersistanceService.DeleteKeyPlayer("CurrencyStoreLocalSave");
		}

		private void LoadPersist()
		{
			if (localPersistanceService.HasKeyPlayer("CurrencyStoreLocalSave"))
			{
				string dataPlayer = localPersistanceService.GetDataPlayer("CurrencyStoreLocalSave");
				if (dataPlayer != null)
				{
					try
					{
						localState = global::Newtonsoft.Json.JsonConvert.DeserializeObject<global::Kampai.UI.CurrencyStoreLocalState>(dataPlayer);
					}
					catch (global::Newtonsoft.Json.JsonSerializationException e)
					{
						HandleJsonException(e);
					}
					catch (global::Newtonsoft.Json.JsonReaderException e2)
					{
						HandleJsonException(e2);
					}
				}
			}
			if (localState == null)
			{
				localState = new global::Kampai.UI.CurrencyStoreLocalState();
			}
		}

		private void HandleJsonException(global::System.Exception e)
		{
			logger.Error("CurrencyStoreLocalState.LoadFromPersistence(): Json Parse Err: {0}", e);
			localState = new global::Kampai.UI.CurrencyStoreLocalState();
		}
	}
}
