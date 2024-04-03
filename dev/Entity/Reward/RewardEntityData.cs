using System;
using System.Collections.Generic;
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
        /// <param name="rewardItems"></param>
        /// <param name="claimStatus"></param>
        /// <returns></returns>
        public static TravelRewardUserEntityDataObject Build(string rewardId, DateTime exploredStartTime,
            DateTime exploredEndTime,
            List<RewardResDataObject> rewardItems, ClaimStatus claimStatus = ClaimStatus.Unrewarded)
        {
            return new TravelRewardUserEntityDataObject()
            {
                RewardId = rewardId,
                ClaimStatus = claimStatus,
                RewardItems = rewardItems,
                ExploredStartTime = exploredStartTime,
                ExploredEndTime = exploredEndTime
            };
        }
    }
}