using System;
using System.Collections.Generic;
using dev.Entity.Reward;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Reward;

public class RewardHandler : BaseAzureModule
{
    /// <summary>
    ///  Generate the travel reward data for the user
    ///  from the reward event id, read the reward condition
    ///  check the travel item, furniture, pet, post card and generate the reward data
    /// </summary>
    /// <param name="profileId"></param>
    /// <param name="rewardTravelEventId"></param>
    /// <param name="travelTeamEntity"></param>
    /// <param name="beginTime"></param>
    /// <param name="endTime"></param>
    /// <returns></returns>
    public static RewardUserEntityData GenerateUserRewardData(string profileId, string rewardTravelEventId,
        TravelTeamEntityObject travelTeamEntity, DateTime beginTime, DateTime endTime)
    {
        var tableReward = ConfigHandler.Tables.TbTravelReward;
        var rewardData = tableReward.Get(rewardTravelEventId);
        if (rewardData == null)
        {
            return null;
        }

        var rewardResList = new List<RewardResData>();
        var teamTravelTools = new Dictionary<string, TravelItemObject>();

        if (travelTeamEntity != null)
        {
            foreach (var travelItem in travelTeamEntity.TravelItems)
            {
                if (travelItem == null) continue;
                teamTravelTools[travelItem.TableId] = travelItem;
            }
        }

        // assign the reward item data

        #region travelItem

        var tableTravelItem = ConfigHandler.Tables.TbTravelItem;
        var travelItemData = tableTravelItem.Get(rewardData.TravelItemId);
        if (travelItemData != null)
        {
            // todo remove the hard code amount
            var rewardItem = GenerateItemRewardData(travelItemData.TravelItemId, rewardData.TravelItemRequestId,
                teamTravelTools,
                rewardData.TravelItemPercentage, 10, ERewardItemType.TravelItem);
            if (rewardItem != null)
            {
                rewardResList.Add(rewardItem);
            }
        }

        #endregion

        #region furnitureItem

        // var tableFurnitureItem = ConfigHandler.Tables.TbFurniture;
        // var furnitureItemData = tableFurnitureItem.Get(rewardData.FurnitureId);
        // if (furnitureItemData != null)
        // {
        //     // todo remove the hard code amount
        //     var rewardItem = GenerateItemRewardData(furnitureItemData.FurnitureId, rewardData.FurnitureRequestId,
        //         teamTravelTools,
        //         rewardData.FurniturePercentage, 1, ERewardItemType.FurnitureItem);
        //
        //     if (rewardItem != null)
        //     {
        //         rewardResList.Add(rewardItem);
        //     }
        // }

        #endregion

        #region petItem

        // var petItemData = ConfigHandler.Tables.TbPetItem.Get(rewardData.PetId);
        // if (petItemData != null)
        // {
        //     // todo remove the hard code amount
        //     var rewardItem = GenerateItemRewardData(petItemData.PetItemId, rewardData.PetRequestId,
        //         teamTravelTools,
        //         rewardData.PetPercentage, 1, ERewardItemType.PetItem);
        //     rewardResList.Add(rewardItem);
        // }

        #endregion

        //TODO: assign post card data - Take photo

        var rewardGameId = $"{profileId}_{rewardTravelEventId}_{beginTime}_{endTime}";
        return RewardUserEntityData.Build(rewardGameId, beginTime, endTime, RewardedStatus.Unrewarded, rewardResList);
    }


    private static RewardResData GenerateItemRewardData(string tableId, string requiredTableId,
        Dictionary<string, TravelItemObject> toolbox, float chances,
        int amount,
        ERewardItemType rType)
    {
        // if the item is not in the toolbox, then return null
        if (!requiredTableId.IsNullOrEmpty())
        {
            if (!toolbox.ContainsKey(requiredTableId))
            {
                return null;
            }
        }

        var currentTime = DateTime.UtcNow;
        // if random seed not pass the chances
        var rand = new Random(currentTime.Millisecond);

        // Define your percentage range (e.g., 20% to 40%)
        var minPercentage = 0.001;
        var maxPercentage = 0.999;

        // Generate a random number between 0 and 1
        var randomValue = rand.NextDouble();
        var randomNumber = minPercentage + (randomValue * (maxPercentage - minPercentage));

        if (randomNumber > chances)
        {
            return null;
        }

        var rewardResData = new RewardResData()
        {
            ResTableId = tableId,
            ERewardItemType = rType,
            Amount = amount
        };

        return rewardResData;
    }
}