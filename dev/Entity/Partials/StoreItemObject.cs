using System.Collections.Generic;
using cfg;
using dev.Utils;

namespace Uholumin.Models;

public partial class StoreItemObject
{
    public static StoreItemObject Build(CfgStoreItem tableData)
    {
        if (tableData == null) return null;
        var priceKey = tableData.Prices.Keys;
        var priceInfo = new Dictionary<string, PriceInfo>();

        // price key is item friendly name
        foreach (var key in priceKey)
        {
            priceInfo.Add(key, new PriceInfo()
            {
                PriceItemId = EconomicUtil.GetEconomicItemId("Currency_" + key), //todo remove hard code
                Amount = tableData.Prices[key]
            });
        }

        var itemTabId = tableData.ResItemTableId;
        var fabId = EconomicUtil.GetEconomicItemId(
            EconomicUtil.GetFriendlyName(((EShopItemType)tableData.ItemType).ToString(), itemTabId));

        return new StoreItemObject
        {
            StoreItemId = fabId,
            StoreDisplayName = tableData.DisplayName,
            StoreDescription = tableData.Description,
            ItemType = (EShopItemType)tableData.ItemType,
            ResItemTableId = itemTabId,
            HasQuantityLimit = tableData.HasQuantityLimit,
            LimitInfo = new StoreLimitInfo()
            {
                LimitPeriod = (DatePeriod)tableData.LimitPeriodType,
                MaxQuantity = tableData.MaxQuantity,
                ResetLimitDate = tableData.ResetLimitDate
            },
            Discounts = tableData.Discounts,
            PriceInfos = priceInfo,
        };
    }
}