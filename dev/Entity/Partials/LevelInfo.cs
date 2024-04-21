using System.Linq;
using Uholumin.Ghostmon.Experience;

namespace Uholumin.Models;

public partial class LevelInfo
{
    public bool ReachMaxLevel => CurrentExp >= NextLevelExp && CurrentExp != 0;

    public TExpResult ConvertToAzfAddExpResult<TExpResult>(bool newLevelReached)
        where TExpResult : AzfAddExpResult, new()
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