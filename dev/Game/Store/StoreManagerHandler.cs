using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using cfg;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Store;

/// <summary>
///  Store Manager Handler - update store data by rules
/// </summary>
public class StoreManagerHandler : StoreHandlerModule
{
    #region trigger

    [FunctionName("UpdateStores")]
    public static async Task<dynamic> UpdateStoresTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        CleanCache();
        var database = CreateFabStoreDatabase(log);
        await AddStore(0, database, log);
        UpdateGameStores(database);
        return new OkResult();
    }

    #endregion


    private static List<FabStore> CreateFabStoreDatabase(ILogger log)
    {
        var storeItemsTable = ConfigHandler.Tables.TbStoreItem;
        var ecoDatabase = ConfigHandler.ItemLookupDatabase;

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
                    if (!storeItemData.StoreItemId.StartsWith("4")) // skip map items
                    {
                        travelItems.Add(storeItemData);
                    }

                    break;
            }
        }

        // create store item based on rules
        // - furniture items
        var toPickItemCount = Math.Min(GameConstants.MaxDailyFurnitureStoreCount, furnitureItems.Count);
        furnitureItems.Shuffle();
        var fabShopItem = furnitureItems.GetRange(0, toPickItemCount);
        fabShopItem.ForEach(shopItem =>
        {
            fabStores[(int)EGhostCoinStoreCategory.FurnitureItemStore]
                .AddItems(shopItem, ItemLookupDatabase, false, log);
        });

        // - travel items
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
        petItems.ForEach(shopItem => fabStores[(int)EGhostCoinStoreCategory.PetItemStore]
            .AddItems(shopItem, ItemLookupDatabase, false, log));

        return fabStores;
    }


    private static async Task<dynamic> AddStore(int index, List<FabStore> fabStores, ILogger logger)
    {
        var fabStoresCount = fabStores.Count;

        if (index >= fabStoresCount)
        {
            logger?.LogInformation($"Finish Updating Stores");
        }
        else
        {
            // fab store
            var fabStore = fabStores[index];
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
                logger?.LogInformation($"itemReferences count: {itemReferences.Count}");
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
                if (executeResult.Error != null)
                {
                    logger?.LogError($"Error Adding {index}");
                    logger?.LogError($"{executeResult.Error.GenerateErrorReport()}");
                }
                else
                {
                    fabStores[index].StoreFabId = executeResult.Result.Item.Id;
                }
            }

            await AddStore(index + 1, fabStores, logger);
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
}