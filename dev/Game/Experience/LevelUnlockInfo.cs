using System.Collections.Generic;
using System.Linq;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Experience;

public class LevelUnlockInfo
{
}

public class BondLevelUnlockInfo : LevelInfo
{
    public int Rank = 0;
    public List<int> UnlockValue = new List<int>();

    public static BondLevelUnlockInfo Create(cfg.Pet.TbPetBondLevel bondLevelTable, int rank)
    {
        if (bondLevelTable == null)
        {
            return null;
        }

        var info = new BondLevelUnlockInfo();
        var startRankTableId = rank * 10000 + 1;
        for (int i = 0; i < GameConstants.MAX_PET_LEVEL; i++)
        {
            var rankTableId = startRankTableId + i;
            var tableData = bondLevelTable.GetOrDefault(rankTableId.ToString());
            if (tableData == null) continue;
            info.UnlockValue.Add(tableData.RequiredBond);
        }

        return info;
    }
}