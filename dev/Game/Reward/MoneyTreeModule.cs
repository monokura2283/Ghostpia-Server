using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Reward
{
    public class MoneyTreeModule : RewardHandler
    {
        private static string MoneyTreeInternalDataInfo => PlayerDataConstants.MoneyTreeInternalDataInfo;

        #region triggers

        [FunctionName(AFunctions.ClaimMoneyTreeMethod)]
        public static async Task<dynamic> ClaimMoneyTree(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfProfileIdRequest>();
            var entityProfile = context.CallerEntityProfile;
            var profileId = request.ProfileId;

            // get money tree rewards
            var moneyTreeRewards = await GetMoneyTreeRewards(profileId, log);

            log.LogInformation($"Received money tree reward - {moneyTreeRewards != null}");
            if (moneyTreeRewards != null)
            {
                var result = await GrantRewardToProfileAsync(moneyTreeRewards, request.ProfileId,
                    entityProfile.Entity, log);

                if (result.Error != null)
                {
                    return ErrorHandler.ThrowError<BundledRewardDataObject>(result.Error);
                }

                log.LogInformation("generate money tree ");
                //write new data into player data 
                var currentDateInfo = new MoneyTreeDataInfo(ServerTimeUtc);
                log.LogInformation("write new data into player data ");
                var executeResult = await PlayerDataHandler.UpdateUserInternalDataAsync(
                    profileId, PlayerDataUtil.CreatePlayerDataObject(MoneyTreeInternalDataInfo, currentDateInfo));

                if (executeResult.Error != null)
                {
                    log.LogWarning($" Error while updating player data: {profileId} - {executeResult.Error.Message}");
                }

                return new AzfClaimMoneyTreeResult()
                {
                    GrantReward = result.Result
                };
            }

            return new AzfClaimMoneyTreeResult()
            {
                GrantReward = null
            };
        }

        [FunctionName(AFunctions.GetMoneyTreeStatusMethod)]
        public static async Task<dynamic> GetMoneyTreeStatus(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfProfileIdRequest>();
            var entityProfile = context.CallerEntityProfile;
            var profileId = request.ProfileId;

            var emptyResult = new AzfMoneyTreeStatusResult()
            {
                Info = null
            };

            // get money tree status
            var status = await PlayerDataHandler.GetUserInternalDataByKey<MoneyTreeDataInfo>(profileId,
                MoneyTreeInternalDataInfo);

            if (status.Error != null)
            {
                // if the data is empty, just return null
                if (status.Error.NetworkErrorCode == NetworkErrorCode.TitleDataNotFound)
                {
                    return emptyResult;
                }

                return ErrorHandler.ThrowError<AzfMoneyTreeStatusResult>(status.Error);
            }

            // update current info
            status.Result.ToClaimAmount = (int)((ServerTimeUtc - status.Result.MoneyTreeStartTime).TotalHours *
                                                GameConstants.CoinPerHour);
            status.Result.ToClaimAmount = Math.Clamp(status.Result.ToClaimAmount, 0, GameConstants.MaxMoneyTreeReward);
            status.Result.IsFull = status.Result.ToClaimAmount >= GameConstants.MaxMoneyTreeReward;
            // write new data 
            await PlayerDataHandler.UpdateUserInternalDataAsync(profileId,
                PlayerDataUtil.CreatePlayerDataObject(MoneyTreeInternalDataInfo, status.Result));
            
            return new AzfMoneyTreeStatusResult()
            {
                Info = status.Result
            };
        }

        #endregion


        /// <summary>
        ///  get money tree rewards, return null if not enough time passed
        ///  the hourly reward is [CoinPerHour] coins, max reward is [MaxMoneyTreeReward] coins
        ///  the reward is calculated based on the time passed since the last request
        ///  the reward is granted in ghost coins
        ///  the reward is granted only if the time passed is more than 1 hour
        /// </summary>
        /// <param name="profileId"></param>
        /// <param name="log"></param>
        /// <returns></returns>
        public static async Task<BundledRewardDataObject> GetMoneyTreeRewards(string profileId, ILogger log)
        {
            var data = await PlayerDataHandler.GetUserInternalDataByKeys(profileId,
                new List<string> { MoneyTreeInternalDataInfo });

            log.LogInformation($"-=-=------Done Get Data {data.Count}");

            var timeRangeHours = 0;
            // first time
            if (!data.ContainsKey(MoneyTreeInternalDataInfo) ||
                data[MoneyTreeInternalDataInfo].Value == null)
            {
                timeRangeHours = 2; // assign 2 hours' worth of coins //TODO
            }
            else
            {
                var cached =
                    JsonConvert.DeserializeObject<MoneyTreeDataInfo>(data[MoneyTreeInternalDataInfo].Value);
                timeRangeHours = (ServerTimeUtc - cached.MoneyTreeStartTime).Hours;
                log.LogInformation($"cached hours :{timeRangeHours}");
            }

            var rewardCoins = GameConstants.CoinPerHour * timeRangeHours;
            // clamp to max reward
            rewardCoins = rewardCoins > GameConstants.MaxMoneyTreeReward
                ? GameConstants.MaxMoneyTreeReward
                : rewardCoins;

            if (rewardCoins < GameConstants.CoinPerHour) return null; // if not enough time passed 


            return new BundledRewardDataObject()
            {
                CurrencyPacks = new List<CurrencyPackObject>()
                {
                    new()
                    {
                        CurrencyType = EGameFabResType.GhostCoin,
                        Amount = (int)rewardCoins
                    }
                },
            };
        }
    }
}