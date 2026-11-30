namespace Kampai.UI
{
	public class BuildMenuService : global::Kampai.UI.IBuildMenuService
	{
		public global::Kampai.Util.IKampaiLogger logger = global::Elevation.Logging.LogManager.GetClassLogger("BuildMenuService") as global::Kampai.Util.IKampaiLogger;

		private global::Kampai.UI.BuildMenuLocalState localState;

		private global::System.Collections.Generic.Dictionary<int, int> storeItemDefinitionMap;

		[Inject]
		public global::Kampai.Game.IPlayerService playerService { get; set; }

		[Inject]
		public global::Kampai.Game.IDefinitionService definitionService { get; set; }

		[Inject]
		public ILocalPersistanceService localPersistanceService { get; set; }

		[Inject]
		public global::Kampai.Game.IMasterPlanService masterPlanService { get; set; }

		[Inject]
		public global::Kampai.UI.View.SetBadgeForStoreTabSignal setBadgeForTabSignal { get; set; }

		[Inject]
		public global::Kampai.UI.View.SetNewUnlockForStoreTabSignal setNewUnlockForTabSignal { get; set; }

		[Inject]
		public global::Kampai.UI.View.SetNewUnlockForBuildMenuSignal setNewUnlockForBuildMenuSignal { get; set; }

		[Inject]
		public global::Kampai.UI.View.SetInventoryCountForBuildMenuSignal setInventoryCountForBuildMenuSignal { get; set; }

		[Inject]
		public global::Kampai.Game.ITimeService timeService { get; set; }

		[Inject]
		public global::Kampai.Main.ILocalizationService localeService { get; set; }

		[Inject]
		public global::Kampai.UI.View.UpdateUIButtonsSignal updateStoreButtonsSignal { get; set; }

		[Inject]
		public global::Kampai.UI.View.IncreaseInventoryCountForBuildMenuSignal increaseInventoryCountSignal { get; set; }

		[Inject(optional = true)]
		public global::Kampai.Game.IUserSessionService userSessionService { get; set; }

		[PostConstruct]
		public void PostConstruct()
		{
			LoadPersist();
		}

		public void RetoreBuidMenuState(global::System.Collections.Generic.Dictionary<global::Kampai.Game.StoreItemType, global::System.Collections.Generic.List<global::Kampai.UI.View.StoreButtonView>> buttonViews)
		{
			UpdateNewUnlockList(buttonViews);
			if (localState.UncheckedInventoryItemOnTabs.Count <= 0)
			{
				return;
			}
			global::System.Collections.Generic.Dictionary<int, int> onBoardMap = playerService.GetBuildingOnBoardCountMap();
			int num = 0;
			foreach (global::System.Collections.Generic.KeyValuePair<global::Kampai.Game.StoreItemType, global::System.Collections.Generic.IDictionary<int, bool>> uncheckedInventoryItemOnTab in localState.UncheckedInventoryItemOnTabs)
			{
				int num2 = 0;
				foreach (global::System.Collections.Generic.KeyValuePair<int, bool> item in uncheckedInventoryItemOnTab.Value)
				{
					int unlockedQty = playerService.GetUnlockedQuantityOfID(item.Key);
					int placedQty = onBoardMap.ContainsKey(item.Key) ? onBoardMap[item.Key] : 0;
					if (!item.Value && unlockedQty > 0 && placedQty < unlockedQty)
					{
						num2++;
					}
				}
				if (num2 > 0)
				{
					setBadgeForTabSignal.Dispatch(uncheckedInventoryItemOnTab.Key, num2);
					num += num2;
				}
			}
			if (num > 0)
			{
				setInventoryCountForBuildMenuSignal.Dispatch(num);
			}
		}

		public void SetStoreUnlockChecked()
		{
			global::System.Collections.Generic.List<global::Kampai.Util.Tuple<global::Kampai.Game.StoreItemType, int>> list = new global::System.Collections.Generic.List<global::Kampai.Util.Tuple<global::Kampai.Game.StoreItemType, int>>();
			foreach (global::System.Collections.Generic.KeyValuePair<global::Kampai.Game.StoreItemType, global::System.Collections.Generic.IDictionary<int, bool>> uncheckedInventoryItemOnTab in localState.UncheckedInventoryItemOnTabs)
			{
				foreach (global::System.Collections.Generic.KeyValuePair<int, bool> item in uncheckedInventoryItemOnTab.Value)
				{
					list.Add(new global::Kampai.Util.Tuple<global::Kampai.Game.StoreItemType, int>(uncheckedInventoryItemOnTab.Key, item.Key));
				}
			}
			foreach (global::Kampai.Util.Tuple<global::Kampai.Game.StoreItemType, int> item2 in list)
			{
				localState.UncheckedInventoryItemOnTabs[item2.Item1][item2.Item2] = true;
			}
			PersistLocalState();
		}

		public void AddNewUnlockedItem(global::Kampai.Game.StoreItemType type, int buildingDefinitionID)
		{
			if (localState.NewUnlockedItemOnTabs.ContainsKey(type))
			{
				if (!localState.NewUnlockedItemOnTabs[type].Contains(buildingDefinitionID))
				{
					localState.NewUnlockedItemOnTabs[type].Add(buildingDefinitionID);
				}
				else
				{
					logger.Warning("New unlock list already contains this item {0}", buildingDefinitionID);
				}
			}
			else
			{
				global::System.Collections.Generic.List<int> list = new global::System.Collections.Generic.List<int>();
				list.Add(buildingDefinitionID);
				localState.NewUnlockedItemOnTabs.Add(type, list);
			}
			PersistLocalState();
		}

		public bool RemoveNewUnlockedItem(global::Kampai.Game.StoreItemType type, int buildingDefinitionID)
		{
			bool result = false;
			if (localState.NewUnlockedItemOnTabs.ContainsKey(type) && localState.NewUnlockedItemOnTabs[type].Contains(buildingDefinitionID))
			{
				localState.NewUnlockedItemOnTabs[type].Remove(buildingDefinitionID);
				if (localState.NewUnlockedItemOnTabs[type].Count == 0)
				{
					localState.NewUnlockedItemOnTabs.Remove(type);
					result = true;
					if (localState.UncheckedTabs.Contains(type))
					{
						setNewUnlockForTabSignal.Dispatch(type, 0);
						localState.UncheckedTabs.Remove(type);
					}
				}
				PersistLocalState();
			}
			return result;
		}

		public void ClearAllNewUnlockItems()
		{
			localState.UncheckedTabs.Clear();
			localState.NewUnlockedItemOnTabs.Clear();
		}

		public static bool IsLimitedBuildingID(int refId)
		{
			if ((refId >= 4101 && refId <= 4105) || (refId >= 4201 && refId <= 4216) || (refId >= 1000021206 && refId <= 1000021221))
			{
				return true;
			}
			if (refId == 3113 || refId == 1000009345 || refId == 1000010729 || refId == 1000010970 || refId == 1000011021 || refId == 1000011117 || refId == 1000011349 || refId == 1000011652 || refId == 1000011700 || refId == 1000011706 || refId == 1000012546 || refId == 1000012942 || refId == 1000012966 || refId == 1000012972 || refId == 1000012978 || refId == 1000012984)
			{
				return true;
			}
			return false;
		}

		public bool ShouldRenderStoreDef(global::Kampai.Game.StoreItemDefinition storeDef)
		{
			if (storeDef == null || storeDef.Disabled)
			{
				return false;
			}

			bool isEventOrLimited = IsLimitedBuildingID(storeDef.ReferencedDefID) || storeDef.SpecialEventID > 0 || storeDef.Type == global::Kampai.Game.StoreItemType.SpecialEvent;
			int limitedOverride = global::UnityEngine.PlayerPrefs.GetInt("limited_buildings_override", 0);

			if (isEventOrLimited)
			{
				if (limitedOverride != 1)
				{
					// If override is off, only show if player already owns it
					global::System.Collections.Generic.ICollection<global::Kampai.Game.Building> owned = playerService.GetByDefinitionId<global::Kampai.Game.Building>(storeDef.ReferencedDefID);
					return owned != null && owned.Count > 0;
				}
			}

			bool flag = true;
			int unlockedQuantityOfID = playerService.GetUnlockedQuantityOfID(storeDef.ReferencedDefID);
			if (storeDef.OnlyShowIfUnlocked || isEventOrLimited)
			{
				flag = (isEventOrLimited && limitedOverride == 1) || (unlockedQuantityOfID > 0);
			}
			global::System.Collections.Generic.ICollection<global::Kampai.Game.Building> byDefinitionId = playerService.GetByDefinitionId<global::Kampai.Game.Building>(storeDef.ReferencedDefID);
			int count = byDefinitionId.Count;
			if (storeDef.OnlyShowIfOwned)
			{
				flag = count > 0;
			}
			if (storeDef.OnlyShowIfInInventory)
			{
				flag = false;
				foreach (global::Kampai.Game.Building item in byDefinitionId)
				{
					if (item.State == global::Kampai.Game.BuildingState.Inventory)
					{
						flag = true;
					}
				}
			}

			// If no transaction is defined, it shouldn't be for sale.
			if (storeDef.TransactionID == 0 && count == 0)
			{
				return false;
			}

			// Check date-based availability (Sales/Events)
			bool isOnSale = storeDef.IsOnSale(global::UnityEngine.Application.platform, timeService, localeService, logger);
			if (!isOnSale && count == 0 && (!isEventOrLimited || limitedOverride != 1))
			{
				return false;
			}

			if (storeDef.SpecialEventID > 0 && flag && (!isEventOrLimited || limitedOverride != 1))
			{
				global::Kampai.Game.SpecialEventItemDefinition definition;
				bool flag2 = definitionService.TryGet<global::Kampai.Game.SpecialEventItemDefinition>(storeDef.SpecialEventID, out definition);
				if ((flag2 && !definition.IsActive) || !flag2)
				{
					flag = count > 0;
				}
			}
			return flag;
		}

		public bool ShowingAChild(global::System.Collections.Generic.List<global::Kampai.UI.View.StoreButtonView> children, bool notifyShouldBeRendered = true)
		{
			if (children == null)
			{
				return false;
			}
			bool flag = false;
			foreach (global::Kampai.UI.View.StoreButtonView child in children)
			{
				if (child.storeItemDefinition.OnlyShowIfInInventory || child.storeItemDefinition.OnlyShowIfOwned || child.storeItemDefinition.OnlyShowIfUnlocked || child.storeItemDefinition.SpecialEventID > 0 || IsLimitedBuildingID(child.storeItemDefinition.ReferencedDefID) || child.storeItemDefinition.Type == global::Kampai.Game.StoreItemType.SpecialEvent)
				{
					bool flag2 = ShouldRenderStoreDef(child.storeItemDefinition);
					flag = flag || flag2;
					if (notifyShouldBeRendered)
					{
						child.SetShouldBerendered(flag2);
					}
				}
				else
				{
					flag = true;
				}
			}
			return flag;
		}

		public void UpdateNewUnlockList(global::System.Collections.Generic.Dictionary<global::Kampai.Game.StoreItemType, global::System.Collections.Generic.List<global::Kampai.UI.View.StoreButtonView>> buttonViews, bool updateBuildMenuButton = true, bool updateBadge = true)
		{
			global::System.Collections.Generic.Dictionary<int, int> buildingOnBoardCountMap = playerService.GetBuildingOnBoardCountMap();
			int num = 0;
			foreach (global::System.Collections.Generic.KeyValuePair<global::Kampai.Game.StoreItemType, global::System.Collections.Generic.List<global::Kampai.UI.View.StoreButtonView>> buttonView in buttonViews)
			{
				int num2 = 0;
				int num3 = 0;
				int num4 = 0;
				global::Kampai.Game.StoreItemType key = buttonView.Key;
				if (!ShowingAChild(buttonView.Value, false) && key == global::Kampai.Game.StoreItemType.SpecialEvent)
				{
					continue;
				}
				foreach (global::Kampai.UI.View.StoreButtonView item in buttonView.Value)
				{
					if (key == global::Kampai.Game.StoreItemType.Featured)
					{
						continue;
					}
					num3++;
					bool newlyUnlocked = global::Kampai.UI.View.StoreButtonBuilder.DetermineUnlock(item, playerService, buildingOnBoardCountMap, definitionService, logger, timeService, localeService, masterPlanService, this);
					int unlockedQty = playerService.GetUnlockedQuantityOfID(item.definition.ID);
					int placedQty = buildingOnBoardCountMap.ContainsKey(item.definition.ID) ? buildingOnBoardCountMap[item.definition.ID] : 0;
					bool isAtLimit = (unlockedQty > 0 && placedQty >= unlockedQty) || !item.IsUnlocked() || !ShouldRenderStoreDef(item.storeItemDefinition);
					if (isAtLimit)
					{
						if (localState.NewUnlockedItemOnTabs.ContainsKey(key))
						{
							localState.NewUnlockedItemOnTabs[key].Remove(item.definition.ID);
						}
						item.SetNewUnlockState(false);
					}
					else if (newlyUnlocked)
					{
						if (!localState.UncheckedTabs.Contains(key))
						{
							localState.UncheckedTabs.Add(key);
						}
						AddNewUnlockedItem(key, item.definition.ID);
						num4++;
						num++;
						item.SetNewUnlockState(true);
					}
					else if (localState.NewUnlockedItemOnTabs.ContainsKey(key) && localState.NewUnlockedItemOnTabs[key].Contains(item.definition.ID))
					{
						item.SetNewUnlockState(true);
						num4++;
						num++;
					}
					if (!ShouldRenderStoreDef(item.storeItemDefinition))
					{
						item.SetShouldBerendered(false);
						continue;
					}
					item.SetShouldBerendered(true);
					bool flag = item.IsUnlocked();
					if (flag)
					{
						num2++;
					}
					if (!flag)
					{
						item.ItemIcon.gameObject.SetActive(false);
					}
					if (num3 - num2 > 4 && !flag && item.storeItemDefinition.Type != global::Kampai.Game.StoreItemType.MasterPlanLeftOvers)
					{
						item.SetShouldBerendered(false);
					}
				}
				if (updateBadge)
				{
					setNewUnlockForTabSignal.Dispatch(buttonView.Key, num4);
				}
			}
			if (updateBadge && updateBuildMenuButton)
			{
				setNewUnlockForBuildMenuSignal.Dispatch(num);
			}
		}

		public void AddUncheckedInventoryItem(global::Kampai.Game.StoreItemType type, int buildingDefinitionID)
		{
			if (localState.UncheckedInventoryItemOnTabs.ContainsKey(type))
			{
				if (!localState.UncheckedInventoryItemOnTabs[type].ContainsKey(buildingDefinitionID))
				{
					localState.UncheckedInventoryItemOnTabs[type][buildingDefinitionID] = false;
				}
				else
				{
					logger.Warning("Unchecked list already contains this item {0}", buildingDefinitionID);
				}
			}
			else
			{
				localState.UncheckedInventoryItemOnTabs[type] = new global::System.Collections.Generic.Dictionary<int, bool>();
				localState.UncheckedInventoryItemOnTabs[type][buildingDefinitionID] = false;
			}
			int count = 0;
			foreach (global::System.Collections.Generic.KeyValuePair<int, bool> item in localState.UncheckedInventoryItemOnTabs[type])
			{
				if (!item.Value && playerService.GetUnlockedQuantityOfID(item.Key) > 0)
				{
					count++;
				}
			}
			setBadgeForTabSignal.Dispatch(type, count);
			PersistLocalState();
		}

		public void RemoveUncheckedInventoryItem(global::Kampai.Game.StoreItemType type, int buildingDefinitionID)
		{
			if (localState.UncheckedInventoryItemOnTabs.ContainsKey(type))
			{
				if (localState.UncheckedInventoryItemOnTabs[type].ContainsKey(buildingDefinitionID))
				{
					localState.UncheckedInventoryItemOnTabs[type].Remove(buildingDefinitionID);
					int count = 0;
					foreach (global::System.Collections.Generic.KeyValuePair<int, bool> item in localState.UncheckedInventoryItemOnTabs[type])
					{
						if (!item.Value && playerService.GetUnlockedQuantityOfID(item.Key) > 0)
						{
							count++;
						}
					}
					if (localState.UncheckedInventoryItemOnTabs[type].Count == 0)
					{
						localState.UncheckedInventoryItemOnTabs.Remove(type);
					}
					setBadgeForTabSignal.Dispatch(type, count);
				}
				else
				{
					logger.Warning("Unchecked list doesn't contain this item {0}", buildingDefinitionID);
				}
				int num = 0;
				foreach (global::System.Collections.Generic.KeyValuePair<global::Kampai.Game.StoreItemType, global::System.Collections.Generic.IDictionary<int, bool>> uncheckedInventoryItemOnTab in localState.UncheckedInventoryItemOnTabs)
				{
					foreach (global::System.Collections.Generic.KeyValuePair<int, bool> item in uncheckedInventoryItemOnTab.Value)
					{
						if (!item.Value && playerService.GetUnlockedQuantityOfID(item.Key) > 0)
						{
							num++;
						}
					}
				}
				setInventoryCountForBuildMenuSignal.Dispatch(num);
				PersistLocalState();
			}
			else
			{
				logger.Warning("Unchecked list doesn't contain this type {0}", type);
			}
		}

		public void ClearTab(global::Kampai.Game.StoreItemType type)
		{
			localState.NewUnlockedItemOnTabs.Remove(type);
			if (localState.UncheckedInventoryItemOnTabs.ContainsKey(type))
			{
				localState.UncheckedInventoryItemOnTabs.Remove(type);
			}
			if (localState.UncheckedTabs.Contains(type))
			{
				localState.UncheckedTabs.Remove(type);
			}
			PersistLocalState();
		}

		public int GetStoreItemDefinitionIDFromBuildingID(int buildingID)
		{
			if (storeItemDefinitionMap == null)
			{
				storeItemDefinitionMap = new global::System.Collections.Generic.Dictionary<int, int>();
				global::System.Collections.Generic.IList<global::Kampai.Game.StoreItemDefinition> all = definitionService.GetAll<global::Kampai.Game.StoreItemDefinition>();
				foreach (global::Kampai.Game.StoreItemDefinition item in all)
				{
					if (item.ReferencedDefID != 0)
					{
						storeItemDefinitionMap[item.ReferencedDefID] = item.ID;
					}
				}
			}
			if (storeItemDefinitionMap.ContainsKey(buildingID))
			{
				return storeItemDefinitionMap[buildingID];
			}
			return 0;
		}

		public void CompleteBuildMenuUpdate(BuildingType.BuildingTypeIdentifier buildingDefType, int buildingDefinitionID)
		{
			if (IsLimitedBuildingID(buildingDefinitionID))
			{
				AddUncheckedInventoryItem(global::Kampai.Game.StoreItemType.SpecialEvent, buildingDefinitionID);
				increaseInventoryCountSignal.Dispatch();
				return;
			}
			switch (buildingDefType)
			{
			case BuildingType.BuildingTypeIdentifier.RESOURCE:
				AddUncheckedInventoryItem(global::Kampai.Game.StoreItemType.BaseResource, buildingDefinitionID);
				increaseInventoryCountSignal.Dispatch();
				break;
			case BuildingType.BuildingTypeIdentifier.LEISURE:
				AddUncheckedInventoryItem(global::Kampai.Game.StoreItemType.Leisure, buildingDefinitionID);
				increaseInventoryCountSignal.Dispatch();
				break;
			case BuildingType.BuildingTypeIdentifier.CRAFTING:
				AddUncheckedInventoryItem(global::Kampai.Game.StoreItemType.Crafting, buildingDefinitionID);
				increaseInventoryCountSignal.Dispatch();
				break;
			case BuildingType.BuildingTypeIdentifier.DECORATION:
				AddUncheckedInventoryItem(global::Kampai.Game.StoreItemType.Decoration, buildingDefinitionID);
				increaseInventoryCountSignal.Dispatch();
				break;
			case BuildingType.BuildingTypeIdentifier.MASTER_LEFTOVER:
				AddUncheckedInventoryItem(global::Kampai.Game.StoreItemType.MasterPlanLeftOvers, buildingDefinitionID);
				updateStoreButtonsSignal.Dispatch(false);
				increaseInventoryCountSignal.Dispatch();
				break;
			}
		}

		private void PersistLocalState()
		{
			if (localState != null)
			{
				try
				{
					string data = global::Newtonsoft.Json.JsonConvert.SerializeObject(localState);
					localPersistanceService.PutDataPlayer("BuildMenuLocalSave", data);
					return;
				}
				catch (global::Newtonsoft.Json.JsonSerializationException ex)
				{
					logger.Error("PersistLocalState(): Json Parse Err: {0}", ex);
					return;
				}
			}
			localPersistanceService.DeleteKeyPlayer("BuildMenuLocalSave");
		}

		private void LoadPersist()
		{
			if (localPersistanceService.HasKeyPlayer("BuildMenuLocalSave"))
			{
				string dataPlayer = localPersistanceService.GetDataPlayer("BuildMenuLocalSave");
				if (dataPlayer != null)
				{
					try
					{
						localState = global::Newtonsoft.Json.JsonConvert.DeserializeObject<global::Kampai.UI.BuildMenuLocalState>(dataPlayer);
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
				localState = new global::Kampai.UI.BuildMenuLocalState();
			}
		}

		private void HandleJsonException(global::System.Exception e)
		{
			logger.Error("BuildMenuService.LoadFromPersistence(): Json Parse Err: {0}", e);
		}
	}
}
