using Newtonsoft.Json;
using PlayFab.EconomyModels;

namespace Uholumin.Models;

public partial class InventoryItemObject
{
    public static InventoryItemObject Build(InventoryItem item)
    {
        if (item == null) return null;
        var blob = item.DisplayProperties == null ? string.Empty : item.DisplayProperties.ToString();
        return new InventoryItemObject
        {
            Property = item.DisplayProperties,
            StackId = item.StackId,
            Amount = item.Amount,
            ExpirationDate = item.ExpirationDate
        };
    }

    public class FriendlyNamePair
    {
        public string FriendlyName;
    }
}