using Uholumin.Ghostmon;

namespace dev.Utils;

public class EconomicUtil
{
    public static string GetEconomicItemId(string friendlyName)
    {
        if (friendlyName.IsNullOrEmpty()) return string.Empty;
        if (ConfigHandler.ItemLookupDatabase.TryGetValue(friendlyName, out var itemId))
        {
            return itemId;
        }

        return string.Empty;
    }

    public static string GetFriendlyName(string resType, string resTableId)
    {
        return $"{resType}_{resTableId}";
    }
}