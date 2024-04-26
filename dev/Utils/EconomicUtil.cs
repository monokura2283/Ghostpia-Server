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
    
    public static string GetTableId(string friendlyName)
    {
        if (friendlyName.IsNullOrEmpty()) return string.Empty;
        var split = friendlyName.Split('_');
        if (split.Length == 2)
        {
            return split[1];
        }

        return string.Empty;
    }

    public static string GetFriendlyName(string resType, string resTableId)
    {
        return $"{resType}_{resTableId}";
    }
}