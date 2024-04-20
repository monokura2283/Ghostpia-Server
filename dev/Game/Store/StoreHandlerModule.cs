using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Modules;
using dev.Server.StorageTable;
using Microsoft.AspNetCore.Http;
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

        public static async Task<List<FabStore>> GetFabStores()
        {
            if (_fabStores == null)
            {
                var getResult = await TitleDataModule.GetInternalTitleDataAsObjectAsync<List<FabStore>>(
                    GameStoreTitleDataKey);
                if (getResult.Error != null)
                {
                    return new List<FabStore>();
                }

                _fabStores = getResult.Result;
            }

            return _fabStores;
        }


        public const string GameStoreTitleDataKey = "GameStoreData";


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
            var storeResult = await GetStoresAsync(profileId, log);
            if (storeResult.Error != null)
            {
                return ErrorHandler.ThrowError(storeResult.Error);
            }

            return storeResult.Result;
        }

        #endregion

        public static async Task<AzfExecuteResult<GhsStoresResult>> GetStoresAsync(string profileId, ILogger log)
        {
            // var profileResult = await TableProfileHelper.GetProfileDetailAsync(profileId, log);
            // if (profileResult.Error != null)
            // {
            //     return ErrorHandler.ThrowError<GhsStoresResult>(profileResult.Error);
            // }

            log.LogInformation("Get Stores");

            var api = await PFabEconomyInstanceApi();
            var getResult = await api.SearchItemsAsync(new SearchItemsRequest()
            {
                Filter = "type eq 'store'"
            });

            if (getResult.Error != null)
            {
                return ErrorHandler.ThrowError<GhsStoresResult>(getResult.Error);
            }

            // print all store id
            foreach (var storeItem in getResult.Result.Items)
            {
                log.LogInformation($"Store ID: {storeItem.DisplayProperties}");
                log.LogInformation($"The Store has {storeItem.ItemReferences.Count} items");
            }

            #region old code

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


            // for (int i = 0; i < getResult.Result.Items.Count; i++)
            // {
            //     var storeItem = getResult.Result.Items[i];
            //     var storeId = storeItem.DisplayProperties;
            //     var storeObject = new StoreObject()
            //     {
            //         StoreType = i,
            //         Items = new List<StoreItemObject>()
            //     };
            //
            //     for (int j = 0; j < storeItem.ItemReferences.Count; j++)
            //     {
            //         var itemReference = storeItem.ItemReferences[j];
            //         var storeItemObject = new StoreItemObject()
            //         {
            //             StoreItemId = itemReference.Id,
            //             PriceInfos = itemReference.PriceOptions?.Prices?.First()?.Amounts?.ToDictionary(k => k.ItemId,
            //                 v =>
            //                     new PriceInfo
            //                     {
            //                         PriceItemId = v.ItemId,
            //                         Amount = v.Amount
            //                     })
            //         };
            //         storeObject.Items.Add(storeItemObject);
            //     }
            //
            //     stores.Add(storeObject);
            // }

            List<StoreObject> stores = new List<StoreObject>();

            var fabStores = await GetFabStores();

            fabStores.ForEach(fabStore =>
            {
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
            var storeBaseInfo = await GetStoreTitleWithProfileLimitsAsync(profileDetail, storeId, requestDate);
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
            GhsProfileObject profileDetail, string storeId, DateTime requestDate)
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
                        newObject.StoreId = ConfigHandler.ItemLookupDatabase[$"Store_{storeId}"];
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


        public static async void UpdateGameStores(List<FabStore> fabStores)
        {
            await TitleDataModule.SaveInternalTitleDataAsync(GameStoreTitleDataKey,
                JsonConvert.SerializeObject(fabStores));
            _fabStores = fabStores;
        }

        public static void CleanCache()
        {
            _fabStores = null;
        }
    }
}