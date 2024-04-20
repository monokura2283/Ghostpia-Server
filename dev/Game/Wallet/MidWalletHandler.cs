using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Utils;
using Microsoft.Extensions.Logging;
using PlayFab.ServerModels;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Wallet;

public class MidWalletHandler : BaseAzureModule
{
    
    /// <summary>
    ///  send fill food wallet request
    ///  write data into player data 
    /// </summary>
    /// <param name="profileId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<FoodHubDataInfo> SendFillFoodWalletRequest(
        string profileId, FoodHubDataInfo foodHubDataInfo, ILogger log)
    {
        var toWriteFillFoodData =
            PlayerDataUtil.CreatePlayerDataObject(PlayerDataConstants.FoodHubInternalDataInfo, foodHubDataInfo);
        var executeRes = await PlayerDataHandler.UpdateUserInternalDataAsync(profileId, toWriteFillFoodData);
        if (executeRes.Error != null)
        {
            log.LogWarning($" Error updating [FillFood] player data: {profileId} - {executeRes.Error.Message}");
            return null;
        }

        return foodHubDataInfo;
    }

    /// <summary>
    /// Get FoodHubDataInfo from player data
    /// </summary>
    /// <param name="profileId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<FoodHubDataInfo> GetFoodHubDataInfo(string profileId, ILogger log)
    {
        var foodHubDataInfo =
            await PlayerDataHandler.GetUserInternalDataByKey<FoodHubDataInfo>(
                profileId, PlayerDataConstants.FoodHubInternalDataInfo);

        if (foodHubDataInfo.Error != null)
        {
            log.LogWarning(
                $" Error getting [FoodHubDataInfo] player data: {profileId} - {foodHubDataInfo.Error.Message}");
            return null;
        }

        return foodHubDataInfo.Result;
    }


    /// <summary>
    ///  retrieve wallet data from mid wallet
    /// </summary>
    /// <param name="profileId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<BundledRewardDataObject>> GetClaimFoodHubReward(
        string profileId, ILogger log)
    {
        var cachedFoodHubDataInfo = await GetFoodHubDataInfo(profileId, log);
        if (cachedFoodHubDataInfo == null)
        {
            log.LogWarning($" Error getting [FoodHubDataInfo] player data: {profileId}");
            return ErrorHandler.NotEnoughFoodHubReward<BundledRewardDataObject>();
        }

        // if the food hub is not expired
        if (cachedFoodHubDataInfo.ExpireTime > ServerTimeUtc)
        {
            return ErrorHandler.CanNotClaimFoodRewardYet<BundledRewardDataObject>();
        }

        // if the reward is already claimed
        if (cachedFoodHubDataInfo.HasClaimedReward)
        {
            return ErrorHandler.FoodHubRewardAlreadyClaimed<BundledRewardDataObject>();
        }

        // generate reward todo
        var walletPetReward = new List<PetRewardData>()
        {
            new()
            {
                RankPetAmount = 21,
                UnitReward = 1
            },
            new()
            {
                RankPetAmount = 15,
                UnitReward = 1
            },

            new()
            {
                RankPetAmount = 0,
                UnitReward = 2
            },

            new()
            {
                RankPetAmount = 1,
                UnitReward = 5
            },
        };

        // formula : SP = Min(NC,10)*1 + Min(NR,10)*1 + Min(NSR,10)*2 + Min(NUR,10)*5
        var spReward = 0;

        foreach (var petReward in walletPetReward)
        {
            spReward += Math.Min(petReward.RankPetAmount, 10) * petReward.UnitReward;
        }

        var cleanResult = await ResetFoodHubDataInfo(profileId, log);

        if (cleanResult.Error != null)
        {
            return ErrorHandler.ThrowError<BundledRewardDataObject>(cleanResult.Error);
        }

        // food spoilage - no sp reward should send
        if (spReward <= 0)
        {
            return ErrorHandler.FoodSpoilage<BundledRewardDataObject>();
        }

        // otherwise, send the reward
        var rewardData = new BundledRewardDataObject()
        {
            CurrencyPacks = new List<CurrencyPackObject>()
            {
                new()
                {
                    CurrencyType = EGameFabResType.GameSpiritualPower,
                    Amount = spReward
                }
            }
        };

        return new AzfExecuteResult<BundledRewardDataObject>()
        {
            Result = rewardData
        };
    }


    private static async Task<AzfExecuteResult<UpdateUserDataResult>> ResetFoodHubDataInfo(
        string profileId, ILogger log)
    {
        var toWriteFillFoodData =
            PlayerDataUtil.CreatePlayerDataObject(PlayerDataConstants.FoodHubInternalDataInfo, null);
        var executeRes = await PlayerDataHandler.UpdateUserInternalDataAsync(profileId, toWriteFillFoodData);
        return executeRes;
    }

    
    public class PetRewardData
    {
        /// <summary>
        ///  the reward per rank pet amount
        /// </summary>
        public int UnitReward { get; set; }
        /// <summary>
        ///  the rank pet amount
        /// </summary>
        public int RankPetAmount { get; set; }
    }
}