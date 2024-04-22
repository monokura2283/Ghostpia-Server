using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Utils;

public static class DataTableExtension
{
    public static Dictionary<ETerrainType, float> GetSpeedModifier(this cfg.CfgTravelItem data)
    {
        var modifierDictionary = new Dictionary<ETerrainType, float>();

        foreach (var speedModifier in data.TeamSpeedModifier)
        {
            if (speedModifier.Value > 0)
            {
                modifierDictionary.Add((ETerrainType)speedModifier.Key, speedModifier.Value);
            }
        }
        return modifierDictionary;
    }
}