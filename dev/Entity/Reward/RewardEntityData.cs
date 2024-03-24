using System;
using System.Collections.Generic;

namespace dev.Entity.Reward
{
    public enum RewardedStatus
    {
        Unrewarded,
        Rewarded
    }

    public class RewardResData
    {
        public ERewardItemType ERewardItemType;
        public string ResTableId;
        public int Amount;
    }

    public enum ERewardItemType
    {
        PetItem,
        FurnitureItem,
        TravelItem,
        PostCard,
        GhostCoin,
        SPower,
        RewardPet // read from pet pool id
    }


    public class RewardUserEntityData
    {
        public string RewardId;
        public DateTime ExploredStartTime;
        public DateTime ExploredEndTime;
        public RewardedStatus RewardedStatus;
        public List<RewardResData> RewardItems;

        public static RewardUserEntityData Build(string rewardId, DateTime exploredStartTime, DateTime exploredEndTime, RewardedStatus rewardedStatus, List<RewardResData> rewardItems)
        {
            return new RewardUserEntityData()
            {
                RewardId = rewardId,
                ExploredStartTime = exploredStartTime,
                ExploredEndTime = exploredEndTime,
                RewardedStatus = rewardedStatus,
                RewardItems = rewardItems
            };
        }
       
    }
}