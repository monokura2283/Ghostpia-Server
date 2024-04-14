using System.Collections.Generic;

namespace dev.Utils;

public class PlayerDataUtil
{
    public static Dictionary<string, object> CreatePlayerDataObject(string key, object value)
    {
        return new Dictionary<string, object>
        {
            {key, value}
        };
    }
}