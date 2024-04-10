using System.Collections.Generic;
using cfg;

namespace Uholumin.Models;

public partial class StoreItemObject
{
    public static StoreItemObject Build(CfgStoreItem tableData)
    {
        if (tableData == null) return null;
        return new StoreItemObject
        {
            StoreItemId = tableData.StoreItemId.ToString(),
            StoreDisplayName = tableData.DisplayName,
            StoreDescription = tableData.Description,
            ItemType = (EShopItemType)tableData.StoreItemId,
            ResItemTableId = tableData.ResItemTableId,
            HasQuantityLimit = tableData.HasQuantityLimit,
            LimitInfo = new StoreLimitInfo()
            {
                LimitPeriod = (DatePeriod)tableData.LimitPeriodType,
                MaxQuantity = tableData.MaxQuantity,
                ResetLimitDate = tableData.ResetLimitDate
            },
            Discounts = tableData.Discounts,
            Prices = tableData.Prices
        };
    }
}