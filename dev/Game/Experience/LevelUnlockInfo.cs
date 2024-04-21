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

public class LevelInfo
{
    public string TargetId;
    public EGhsEntityType EGhsEntityType;
    public int CurrentLevel;
    public int PrevLevelExp;
    public int NextLevelExp;
    public float CurrentExp;
    public BundledRewardDataObject NextLevelReward;

    public bool ReachMaxLevel => CurrentExp >= NextLevelExp && CurrentExp != 0;

    public TExpResult ConvertToAzfAddExpResult<TExpResult>(bool newLevelReached) where TExpResult : AzfAddExpResult, new()
    {
        return new TExpResult
        {
            NewLevelReached = newLevelReached,
            LevelInfo = this
        };
    }

    public static LevelInfo Create(BondLevelUnlockInfo unlockInfo, float currentExp, string gameEntityId)
    {
        int prevLevelExp = 0;
        int nextLevelExp = 0;
        int currentLevel = 0;

        if (unlockInfo != null)
        {
            var experienceArray = unlockInfo.UnlockValue;
            experienceArray.Sort();
            experienceArray.Reverse();
            prevLevelExp = experienceArray.FirstOrDefault(a => a <= currentExp);
            experienceArray.Reverse();

            // left value
            if (prevLevelExp != 0)
            {
                currentLevel = experienceArray.IndexOf((int) prevLevelExp) + 1;
            }
            else
            {
                prevLevelExp = 0;
            }

            // right value
            var nextLevel = currentLevel + 1;
            var nextLevelReward = new BundledRewardDataObject();

            if (nextLevel > experienceArray.Count)
            {
                nextLevelExp = prevLevelExp;
            }
            else
            {
                nextLevelExp = experienceArray[(int) nextLevel - 1];
                // nextLevelReward = levelData.Table[(int)nextLevel - 1].Reward;
            }

            var result = new LevelInfo
            {
                TargetId = gameEntityId,
                CurrentLevel = currentLevel,
                PrevLevelExp = prevLevelExp,
                NextLevelExp = nextLevelExp,
                CurrentExp = currentExp,
                NextLevelReward = nextLevelReward
            };

            return result;
        }

        return new LevelInfo();
    }
}