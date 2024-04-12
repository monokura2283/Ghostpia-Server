using System;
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
        private const int MaxMoneyTreeReward = 300;
        private const int CoinPerHour = 30;

        private const string MoneyTreeLastRequestTime = "MoneyTreeLastRequestTime";

        #region triggers

        [FunctionName(AFunctions.GetTravelTeamDataMethod)]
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
            var moneyTreeData = await GetMoneyTreeRewards(profileId);
            if (moneyTreeData != null)
            {
                var result = await GrantRewardToProfileAsync(moneyTreeData, request.ProfileId,
                    entityProfile.Entity, log);
                if (result.Error != null)
                {
                    return ErrorHandler.ThrowError<BundledRewardDataObject>(result.Error.NetworkErrorCode,
                        result.Error.Message);
                }

                await PlayerDataHandler.UpdateUserInternalDataAsync(profileId, new Dictionary<string, string>()
                    {
                        { MoneyTreeLastRequestTime, JsonConvert.SerializeObject(ServerTimeUtc) }
                    }
                );
                return result.Result;
            }

            return null;
        }

        #endregion


        public static async Task<BundledRewardDataObject> GetMoneyTreeRewards(string profileId)
        {
            var data = await PlayerDataHandler.GetUserInternalDataByKeys(profileId,
                new List<string> { MoneyTreeLastRequestTime });

            int TimeRangeHours = 0;
            // first time
            if (!data.ContainsKey(MoneyTreeLastRequestTime))
            {
                TimeRangeHours = 5;
            }
            else
            {
                TimeRangeHours =
                    (ServerTimeUtc - JsonConvert.DeserializeObject<DateTime>(data[MoneyTreeLastRequestTime].Value))
                    .Hours;
            }

            var rewardCoins = CoinPerHour * TimeRangeHours;
            // clamp to max reward
            rewardCoins = rewardCoins > MaxMoneyTreeReward ? MaxMoneyTreeReward : rewardCoins;

            if (rewardCoins < CoinPerHour) return null; // if not enough time passed 

            return new BundledRewardDataObject()
            {
                CurrencyPacks = new List<CurrencyPackObject>()
                {
                    new()
                    {
                        CurrencyType = ECurrencyType.GhostCoin.ToString(),
                        Amount = (int)rewardCoins
                    }
                },
            };
        }
    }
}