using System;
using System.Collections.Generic;
using cfg;
using Codes.Network.Core.Shared.Defines;
using Microsoft.Extensions.Logging;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Store;

public class FabStore
{
    public Dictionary<string, string> Title;
    public List<FabShopItem> FabShopItems;
    public string FriendlyName;
    public string StoreFabId;

    public void AddItems(CfgStoreItem storeItemData, Dictionary<string, string> itemIdLookups, bool useDiscount,
        ILogger logger)
    {
        if (storeItemData == null) return;
        var fabItemName = $"{(EShopItemType)storeItemData.ItemType}_{storeItemData.ResItemTableId}";
        logger?.LogInformation($"add item reference -> {fabItemName}");
        if (itemIdLookups.TryGetValue(fabItemName, out var itemId))
        {
            logger?.LogInformation($"add item reference -> {fabItemName}：{itemId}");
            var priceKeys = storeItemData.Prices.Keys;
            var prices = new Dictionary<string, PriceAmount>();

            foreach (var key in priceKeys)
            {
                var price = storeItemData.Prices[key];

                if (useDiscount)
                {
                    if (storeItemData.Discounts.TryGetValue(key, out var dis))
                    {
                        price *= (int)(dis / 100f);
                    }
                }

                itemIdLookups.TryGetValue(key, out var id);
                var priceAmount = new PriceAmount
                {
                    ItemId = id,
                    Amount = price
                };
                prices[key] = priceAmount;
            }


            if (prices.Count == 0) return;

            FabShopItems.Add(new FabShopItem()
            {
                Amount = 1,
                FabItemId = itemId,
                Prices = prices,
                FriendlyName = $"{fabItemName}"
            });
        }
    }

    public static FabStore Build(EGhostCoinStoreCategory storeType)
    {
        var newCraftItem = new FabStore();
        newCraftItem.Title = new Dictionary<string, string>()
        {
            { "NEUTRAL", storeType.ToString() },
        };
        newCraftItem.FriendlyName = $"{Catalogs.Store}_{storeType}";
        newCraftItem.FabShopItems = new List<FabShopItem>();
        return newCraftItem;
    }


    public static FabStore Build(CfgStore storeData)
    {
        if (storeData == null)
        {
            return null;
        }

        var newCraftItem = new FabStore();

        newCraftItem.Title = new Dictionary<string, string>()
        {
            { "NEUTRAL", storeData.StoreName.Trim() },
        };
        newCraftItem.FriendlyName = $"{Catalogs.Store}_{storeData.StoreId}";
        newCraftItem.FabShopItems = new List<FabShopItem>();
        return newCraftItem;
    }
}

public class FabShopItem
{
    public string FabItemId { get; set; }
    public Dictionary<string, PriceAmount> Prices { get; set; }
    public int? Amount { get; set; }

    public string FriendlyName;
}

public class PriceAmount
{
    public string ItemId { get; set; }
    public int Amount { get; set; }
}

/// <summary>
/// https://hh4d016s6v.larksuite.com/wiki/QuMAwyrkmimq3NkfXNkuq9alsNf?fromScene=spaceOverview#JQKBdugcxoXyDpxlA1Yu7VtQsZc
/// </summary>
public enum EGhostCoinStoreCategory
{
    PetItemStore = 0,
    FurnitureItemStore = 1,
    TravelItemStore = 2,
}

public class GameStoreUpdateDataInfo
{
    public DateTime LastUpdateTime;
}

public class GameFabStoreDatabase
{
    public List<FabStore> FabStores = new();
}