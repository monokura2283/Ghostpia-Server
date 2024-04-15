using System.Collections.Generic;
using System.Threading.Tasks;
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
        private const int MaxMoneyTreeReward = 200;
        private const int CoinPerHour = 20;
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

            log.LogInformation("Start claiming money tree reward");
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
                    profileId, new Dictionary<string, object>() { { MoneyTreeInternalDataInfo, currentDateInfo } });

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

            var data = await PlayerDataHandler.GetUserInternalDataByKeys(profileId,
                new List<string> { MoneyTreeInternalDataInfo });
            if (data.TryGetValue(MoneyTreeInternalDataInfo, out var moneyTreeData))
            {
                return new AzfMoneyTreeStatusResult()
                {
                    Info = JsonConvert.DeserializeObject<MoneyTreeDataInfo>(moneyTreeData.Value)
                };
            }

            return new AzfMoneyTreeStatusResult()
            {
                Info = null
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
            log.LogInformation(" Get money tree rewards info");
            var data = await PlayerDataHandler.GetUserInternalDataByKeys(profileId,
                new List<string> { MoneyTreeInternalDataInfo });

            log.LogInformation($"-=-=------Done Get Data {data.Count}");

            var timeRangeHours = 0;
            // first time
            if (!data.ContainsKey(MoneyTreeInternalDataInfo) ||
                data[MoneyTreeInternalDataInfo].Value == null)
            {
                log.LogInformation($"-=-=----- nodata");
                timeRangeHours = 2; // assign 2 hours' worth of coins
            }
            else
            {
                var cached =
                    JsonConvert.DeserializeObject<MoneyTreeDataInfo>(data[MoneyTreeInternalDataInfo].Value);
                timeRangeHours = (ServerTimeUtc - cached.MoneyTreeStartTime).Hours;
                log.LogInformation($"cached hours :{timeRangeHours}");
            }

            var rewardCoins = CoinPerHour * timeRangeHours;
            // clamp to max reward
            rewardCoins = rewardCoins > MaxMoneyTreeReward ? MaxMoneyTreeReward : rewardCoins;

            if (rewardCoins < CoinPerHour) return null; // if not enough time passed 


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