using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using cfg;
using dev.Modules;
using dev.Server.StorageTable;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Store
{
    public class StoreHandlerModule : BaseAzureModule
    {
        private static List<FabStore> _fabStores;

        #region Trigger

        [FunctionName(AFunctions.GetAllStoresMethod)]
        public static async Task<dynamic> GetAllStoresTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req, ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfGetStoresRequest>();
            var profileId = request.ProfileId;

            var isNeedUpdateGameStores = await CheckIfNeedUpdateGameStores(log);

            // 设置为强制刷新
            //isNeedUpdateGameStores = true;
            
            log?.LogInformation($"Check if need update game stores -> {isNeedUpdateGameStores}");
            if (isNeedUpdateGameStores)
            {
                await UpdateGameStores(log);
            }

            log?.LogInformation($"Get Stores for {profileId}");
            var storeResult = await GetPlayFabStoresAsync(profileId, log);
            if (storeResult.Error != null)
            {
                return ErrorHandler.ThrowError(storeResult.Error);
            }

            return storeResult.Result;
        }

        #endregion

        /// <summary>
        ///  get economy stores data 
        /// </summary>
        /// <param name="profileId"></param>
        /// <param name="log"></param>
        /// <returns></returns>
        public static async Task<AzfExecuteResult<GhsStoresResult>> GetPlayFabStoresAsync(string profileId, ILogger log)
        {
            log.LogInformation("Get Stores");

            #region fab internal system code

            // var api = await PFabEconomyInstanceApi();
            // var getResult = await api.SearchItemsAsync(new SearchItemsRequest()
            // {
            //     Filter = "type eq 'store'"
            // });
            //
            // if (getResult.Error != null)
            // {
            //     return ErrorHandler.ThrowError<GhsStoresResult>(getResult.Error);
            // }

            // print all store id
            // foreach (var storeItem in getResult.Result.Items)
            // {
            //     log.LogInformation($"Store ID: {storeItem.DisplayProperties}");
            //     log.LogInformation($"The Store has {storeItem.ItemReferences.Count} items");
            // }

            // // var profileDetail = profileResult.Result;
            // // get stores
            // var storeDatas = ConfigHandler.Tables.TbStore.DataList;
            // var storeIDs = storeDatas.Select(x => x.StoreId).ToList();
            //
            // var taskList = new List<Task<AzfExecuteResult<StoreObject>>>();
            // var stores = new List<StoreObject>();
            // // generate store data with user profile limits
            // foreach (var id in storeIDs)
            // {
            //     var storeTask = GetStoreWithProfileLimitsAsync(null, id, log);
            //     taskList.Add(storeTask);
            // }
            //
            // if (taskList.Count > 0)
            // {
            //     var storeResult = await Task.WhenAll(taskList);
            //     stores = storeResult.Where(x => x.Error == null).Select(x => x.Result).ToList();
            // }

            #endregion


            var stores = new List<StoreObject>();
            var fabStores = await GetFabStores();

            fabStores.ForEach(fabStore =>
            {
                log.LogInformation($"GetPlayFabStoresAsync: Get Store Id {fabStore.StoreFabId}");
                StoreObject newStoreObject = new StoreObject
                {
                    StoreType = 0,
                    StoreName = fabStore.Title?.Values?.First()?.ToString(),
                    Items = fabStore.FabShopItems.ConvertAll(fItem =>
                    {
                        var splits = fItem.FriendlyName.Split("_");

                        var newObject = new StoreItemObject
                        {
                            StoreId = fabStore.StoreFabId,
                            StoreItemId = fItem.FabItemId,
                            StoreDisplayName = null,
                            StoreDescription = null,
                            ItemTypeValue = splits[0],
                            ResItemTableId = splits[1],
                            HasQuantityLimit = false,
                            LimitInfo = null,
                            Discounts = null,
                        };
                        var priceOptions = fItem.Prices;
                        newObject.PriceInfos = priceOptions.ToDictionary(k => k.Key, v => new PriceInfo
                        {
                            PriceItemId = v.Value.ItemId,
                            Amount = v.Value.Amount
                        });
                        return newObject;
                    })
                };
                stores.Add(newStoreObject);
            });


            return new AzfExecuteResult<GhsStoresResult>()
            {
                Result = new GhsStoresResult
                {
                    Stores = stores
                }
            };
        }

        private static async Task<AzfExecuteResult<StoreObject>> GetStoreWithProfileLimitsAsync(
            GhsProfileObject profileDetail,
            string storeId, ILogger log)
        {
            var requestDate = ServerTimeUtc;
            // get store data -> also check if store enabled under conditions
            var storeBaseInfo = await GetStoreTitleWithProfileLimitsAsync(profileDetail, storeId, requestDate, log);
            if (storeBaseInfo.Error != null)
            {
                return ErrorHandler.ThrowError<StoreObject>(storeBaseInfo.Error);
            }

            var ghsStore = storeBaseInfo.Result;

            return new AzfExecuteResult<StoreObject>()
            {
                Result = ghsStore
            };
        }

        private static async Task<AzfExecuteResult<StoreObject>> GetStoreTitleWithProfileLimitsAsync(
            GhsProfileObject profileDetail, string storeId, DateTime requestDate, ILogger log = null)
        {
            var storeItemTable = ConfigHandler.Tables.TbStoreItem;
            var storeTable = ConfigHandler.Tables.TbStore;
            if (!storeTable.DataMap.ContainsKey(storeId))
            {
                return ErrorHandler.StoreNotFound<StoreObject>();
            }

            var store = storeTable[storeId];
            var storeTitle = store.StoreType == 0 ? "Normal" : "Special";

            // check if the store is enabled

            // check if has the level limits


            // 2. if valid -> assign store items
            var storeItemObjects = new List<StoreItemObject>();
            for (int i = 0; i < store.Items.Count; i++)
            {
                var item = store.Items[i];
                if (item.IsNullOrEmpty()) continue;
                // if get store item data 
                if (storeItemTable.DataMap.TryGetValue(item, out var storeItemData))
                {
                    var newObject = StoreItemObject.Build(storeItemData);
                    if (newObject != null)
                    {
                        var currentStoreId = ConfigHandler.ItemLookupDatabase[$"Store_{storeId}"];
                        log?.LogInformation($"GetStoreTitleWithProfileLimitsAsync: Get Store Id {currentStoreId}");
                        
                        newObject.StoreId = currentStoreId;
                        storeItemObjects.Add(newObject);
                    }
                }
            }

            return new AzfExecuteResult<StoreObject>()
            {
                Result = new StoreObject()
                {
                    StoreTableId = storeId.ToString(),
                    StoreType = store.StoreType,
                    Items = storeItemObjects
                }
            };
        }

        #region title data

        protected static async Task<bool> CheckIfNeedUpdateGameStores(ILogger log)
        {
            // get title data of last update store time
            var titleDataResult =
                await TitleDataModule.GetInternalTitleDataAsObjectAsync<GameStoreUpdateDataInfo>(TitleDataConstants
                    .GameStoreUpdateTime);

            if (titleDataResult.Error != null)
            {
                log?.LogError(titleDataResult.Error.Message);
                return false;
            }

            if (titleDataResult.Result == null)
            {
                return true;
            }

            var lastUpdate = titleDataResult.Result.LastUpdateTime;
            // if last update time is over 30 minutes
            if (ServerTimeUtc - lastUpdate > TimeSpan.FromMinutes(30))
            {
                return true;
            }

            return false;
        }

        protected static async Task<dynamic> UpdateGameStores(ILogger log)
        {
            //delete all stores in PlayFab Economy
            await DeleteAllStores(log);

            var database = CreateFabStoreDatabase(log);
            await AddStore(0, database, log);
            await TitleDataModule.SaveInternalTitleDataAsync(TitleDataConstants.GameStoreTitleDataKey,
                JsonConvert.SerializeObject(database));
            _fabStores = database.FabStores;

            GameStoreUpdateDataInfo updateData = new()
            {
                LastUpdateTime = ServerTimeUtc
            };
            await TitleDataModule.SaveInternalTitleDataAsync(TitleDataConstants.GameStoreUpdateTime,
                JsonConvert.SerializeObject(updateData));

            return _fabStores;
        }

        private static async Task DeleteAllStores(ILogger log)
        {
            var fabStores = await GetFabStores();
            var api = await PFabEconomyInstanceApi();
            // create a task list to delete all stores
            var deleteTasks = new List<Task>();

            foreach (var fabStore in fabStores)
            {
                if (!string.IsNullOrEmpty(fabStore.StoreFabId))
                {
                    var deleteTask = api.DeleteItemAsync(new DeleteItemRequest()
                    {
                        Id = fabStore.StoreFabId
                    });
                    deleteTasks.Add(deleteTask);
                }
            }

            log?.LogInformation($"Delete {deleteTasks.Count} stores");
            // when all the tasks are done
            if (deleteTasks.Count > 0)
            {
                await Task.WhenAll(deleteTasks);
            }
        }

        public static async Task<List<FabStore>> GetFabStores()
        {
            if (_fabStores == null)
            {
                var getResult = await TitleDataModule.GetInternalTitleDataAsObjectAsync
                    <GameFabStoreDatabase>(TitleDataConstants.GameStoreTitleDataKey);

                if (getResult.Error != null)
                {
                    return new List<FabStore>();
                }

                _fabStores = getResult.Result?.FabStores ?? new List<FabStore>();
            }

            return _fabStores;
        }

        #endregion

        #region update stores

        protected static GameFabStoreDatabase CreateFabStoreDatabase(ILogger log)
        {
            var database = new GameFabStoreDatabase();
            var storeItemsTable = ConfigHandler.Tables.TbStoreItem;
            var fabStores = new List<FabStore>()
            {
                FabStore.Build(EGhostCoinStoreCategory.PetItemStore), // 
                FabStore.Build(EGhostCoinStoreCategory.FurnitureItemStore), // 每天随机选取6个物品 - 1
                FabStore.Build(EGhostCoinStoreCategory.TravelItemStore), // 除了Map To XX以外其他都能买。每天随机挑选3个物品打折（30% off）。- 2
            };

            log?.LogInformation($"Store Items -> {storeItemsTable.DataList.Count} ");

            // prepare store items 
            var furnitureItems = new List<CfgStoreItem>();
            var travelItems = new List<CfgStoreItem>();
            var petItems = new List<CfgStoreItem>();

            foreach (var storeItemData in storeItemsTable.DataList)
            {
                var eshopItemType = (EShopItemType)storeItemData.ItemType;
                switch (eshopItemType)
                {
                    case EShopItemType.PetItem:
                        petItems.Add(storeItemData);
                        break;
                    case EShopItemType.FurnitureItem:
                        furnitureItems.Add(storeItemData);
                        break;
                    case EShopItemType.TravelItem:
                        if (!storeItemData.StoreItemId.StartsWith(DataTableConstants.MAP_TRAVEL_ITEM_PREFIX))
                        {
                            travelItems.Add(storeItemData);
                        }
                        break;
                }
            }

            // create store item based on rules
            // - furniture items
            log?.LogInformation($"Furniture Item Count -> {furnitureItems.Count} ");
            var toPickItemCount = Math.Min(GameConstants.MaxDailyFurnitureStoreCount, furnitureItems.Count);
            furnitureItems.Shuffle();
            var fabShopItem = furnitureItems.GetRange(0, toPickItemCount);
            fabShopItem.ForEach(shopItem =>
            {
                fabStores[(int)EGhostCoinStoreCategory.FurnitureItemStore]
                    .AddItems(shopItem, ItemLookupDatabase, false, log);
            });

            // - travel items
            log?.LogInformation($"Travel Item Count -> {travelItems.Count} ");
            travelItems.Shuffle();
            var fabDiscount = travelItems.GetRange(0, GameConstants.MaxDailyTravelItemCount);
            fabDiscount.ForEach(shopItem =>
            {
                fabStores[(int)EGhostCoinStoreCategory.TravelItemStore]
                    .AddItems(shopItem, ItemLookupDatabase, true, log);
            });

            for (int i = fabDiscount.Count; i < travelItems.Count; i++)
            {
                var tItem = travelItems[i];
                fabStores[(int)EGhostCoinStoreCategory.TravelItemStore]
                    .AddItems(tItem, ItemLookupDatabase, false, log);
            }

            // pet items
            log?.LogInformation($"Pet Item Count -> {petItems.Count} ");
            petItems.ForEach(shopItem => fabStores[(int)EGhostCoinStoreCategory.PetItemStore]
                .AddItems(shopItem, ItemLookupDatabase, false, log));

            database.FabStores = fabStores;

            return database;
        }


        protected static async Task<dynamic> AddStore(int index, GameFabStoreDatabase database, ILogger log)
        {
            var fabStoresCount = database.FabStores.Count;

            if (index >= fabStoresCount)
            {
                log?.LogInformation($"Finish Updating Stores");
            }
            else
            {
                // fab store
                var fabStore = database.FabStores[index];
                var itemReferences = new List<CatalogItemReference>();
                // create item references
                for (var i = 0; i < fabStore.FabShopItems.Count; i++)
                {
                    var shopItem = fabStore.FabShopItems[i];
                    var priceOptions = shopItem.Prices;
                    var itemRef = new CatalogItemReference()
                    {
                        Id = shopItem.FabItemId,
                        PriceOptions = new CatalogPriceOptions()
                        {
                            Prices = new List<CatalogPrice>()
                        }
                    };
                    foreach (var priceOption in priceOptions)
                    {
                        itemRef.PriceOptions.Prices.Add(new CatalogPrice()
                        {
                            Amounts = new List<CatalogPriceAmount>()
                            {
                                new() { Amount = priceOption.Value.Amount, ItemId = priceOption.Value.ItemId }
                            }
                        });
                    }

                    itemReferences.Add(itemRef);
                }

                if (itemReferences.Count > 0)
                {
                    log?.LogInformation($"itemReferences count: {itemReferences.Count}");
                    // create new craft  store request
                    CreateDraftItemRequest newRequest = new()
                    {
                        Item = new CatalogItem()
                        {
                            AlternateIds = new List<CatalogAlternateId>()
                            {
                                new() { Type = EconomicSystemConstants.FriendlyId, Value = fabStore.FriendlyName }
                            },
                            Type = "store",
                            Title = fabStore.Title,
                            StartDate = DateTime.Now,
                            ItemReferences = itemReferences
                        },
                        Publish = true,
                    };
                    
                    var api = await PFabEconomyInstanceApi();
                    var executeResult = await api.CreateDraftItemAsync(newRequest);
                    var executeResultJson = JsonConvert.SerializeObject(executeResult);
                    log?.LogInformation($"AddStore: CreateDraftItemAsync {executeResultJson}");
                    
                    if (executeResult.Error != null)
                    {
                        log?.LogInformation($"Error Adding {index}");
                        log?.LogInformation($"{executeResult.Error.GenerateErrorReport()}");
                    }
                    else
                    {
                        database.FabStores[index].StoreFabId = executeResult.Result.Item.Id;
                    }
                }

                await AddStore(index + 1, database, log);
            }

            //     response =>
            //     {
            //         Debug.Log($"PlayFab Create Store Success: {response.ToJson()}");
            //         Debug.Log($"{fabStore.FriendlyName}| {response.Item.Id}");
            //         fabCatalogMappingData.ItemIdLookups[fabStore.FriendlyName] = response.Item.Id;
            //         AddStore(index + 1, fabStores);
            //     }, error =>
            //     {
            //         AddErrorLog(error);
            //         EditorUtility.DisplayDialog("Add Store Error", $"Error Adding {index}", "OK");
            //     });
            // }
            return new OkResult();
        }

        #endregion
    }
}