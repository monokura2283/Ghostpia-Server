using System;
using System.Collections.Generic;
using Uholumin.Ghostmon.Travel;
using Uholumin.Models;

namespace dev.Entity.Reward
{
    public class TravelRewardUserEntityDataObject : BundledRewardDataObject
    {
        public string RewardId;
        public DateTime ExploredStartTime;
        public DateTime ExploredEndTime;
        public ClaimStatus ClaimStatus;

        /// <summary>
        ///   var rewardGameId = $"{profileId}_{rewardTravelEventId}_{beginTime}_{endTime}";
        /// </summary>
        /// <param name="rewardId"></param>
        /// <param name="exploredStartTime"></param>
        /// <param name="exploredEndTime"></param>
        /// <param name="completeTravelRewardBundle"></param>
        /// <param name="claimStatus"></param>
        /// <returns></returns>
        public static TravelRewardUserEntityDataObject Build(string rewardId, DateTime exploredStartTime,
            DateTime exploredEndTime, CompleteTravelRewardBundle completeTravelRewardBundle,
            ClaimStatus claimStatus = ClaimStatus.Unrewarded)
        {
            // 判断是否测试模式，进行快速完成旅行 Start
            if (TravelRewardDefine.IsDebugMode && TravelRewardDefine.IsQuicklyComplete)
            {
                exploredEndTime = exploredStartTime + TravelRewardDefine.QuicklyCompleteTime;
            }
            // End
            
            return new TravelRewardUserEntityDataObject
            {
                ExperienceValue = 0,
                RewardId = rewardId,
                ClaimStatus = claimStatus,
                RewardItems = completeTravelRewardBundle?.RewardItems,
                BondRewardData = completeTravelRewardBundle?.BondRewardData,
                ExploredStartTime = exploredStartTime,
                ExploredEndTime = exploredEndTime,
                CurrencyPacks = new List<CurrencyPackObject>()
                {
                    new()
                    {
                        CurrencyType = EGameFabResType.GhostCoin,
                        Amount = completeTravelRewardBundle?.GhostCoin ?? 1
                    },
                    new()
                    {
                        CurrencyType = EGameFabResType.GameSpiritualPower,
                        Amount = completeTravelRewardBundle?.GameSpiritualPower ?? 1
                    }
                },
            };
        }
    }
}