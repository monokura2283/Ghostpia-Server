using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Ghostmon.Wallet;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Reward
{
    public class FoodHubModule : RewardHandler
    {
        #region triggers

        [FunctionName(AFunctions.ClaimFoodHubRewardMethod)]
        public static async Task<dynamic> ClaimFoodHubRewardTrigger(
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
            var walletFoodReward = await MidWalletHandler.GetClaimFoodHubReward(profileId, log);

            if (walletFoodReward.Error != null)
            {
                return ErrorHandler.ThrowError<AzfClaimFoodHubRewardResult>(walletFoodReward.Error);
            }


            var result = await GrantRewardToProfileAsync(walletFoodReward.Result, request.ProfileId,
                entityProfile.Entity, log);
            if (result.Error != null)
            {
                return ErrorHandler.ThrowError<BundledRewardDataObject>(result.Error);
            }

            return new AzfClaimFoodHubRewardResult()
            {
                GrantRewardResult = result.Result
            };
        }

        [FunctionName(AFunctions.FillFoodHub)]
        public static async Task<dynamic> FillFoodHubTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfFillFoodRequest>();
            var entityProfile = context.CallerEntityProfile;
            var profileId = request.ProfileId;

            #region old code

            // var foodItem = request.FillFoodItem;
            //
            // // check the food item is valid in Economy
            // if (foodItem == null)
            // {
            //     return ErrorHandler.InvalidRequest<FoodHubDataInfo>();
            // }
            //
            // if (request.FillCount <= 0)
            // {
            //     return ErrorHandler.InvalidRequest<FoodHubDataInfo>();
            // }
            //
            // if (ItemLookupDatabase.TryGetValue(foodItem.GetFriendlyId(), out var itemData) == false)
            // {
            //     return ErrorHandler.InvalidRequest<FoodHubDataInfo>();
            // }
            //
            // // if not valid, return error
            // if (foodItem.ResType != EGameFabResType.PetFoodItem)
            // {
            //     return ErrorHandler.InvalidRequest<FoodHubDataInfo>();
            // }
            //

            #endregion

            var inHomePetCount = request.InHomePetCount;

            if (inHomePetCount <= 0)
            {
                return ErrorHandler.NoEnoughInHomePet<FoodHubDataInfo>();
            }


            /*
             * 获取当前在家宠物的总数量，记为N，N最大为40。
               - 当N为0的时候，提示没有宠物在家，还是不要浪费了。
               - 当N为1-39的时候，显示花费XX金币购买N份宠物粮食。
               - 当N为40的时候，显示：花费XX金币购买宠物粮食填满喂食机。
               当N不为0的时候，需要Fill Up的价格为：N*5
             */

            var toConsumeGhostCoin = Math.Min(GameConstants.MAX_IN_HOME_PET, inHomePetCount) *
                                     GameConstants.PER_PET_CONSUME_GOLD;

            // get food data info from food hub
            var dataInfo = await MidWalletHandler.GetFoodHubDataInfo(profileId, log);
            // if already have data,  check the time
            if (dataInfo != null)
            {
                // if the time is not expired, return the data
                if (dataInfo.ExpireTime > ServerTimeUtc)
                {
                    return ErrorHandler.CanNotClaimFoodRewardYet<FoodHubDataInfo>();
                }

                // if the time is expired, but not claimed, return the data
                if (dataInfo.ExpireTime <= ServerTimeUtc && !dataInfo.HasClaimedReward)
                {
                    return ErrorHandler.FoodHubHasReward<FoodHubDataInfo>();
                }
            }

            // consume the ghost coins
            var operation = EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Subtract,
                new InventoryItemReference()
                {
                    AlternateId =
                        EconomicSystemConstants.GetCurrencyAlternateId(
                            EGameFabResType.GhostCoin)
                }, toConsumeGhostCoin);

            // consume the food
            var operationResult =
                await EconomicHandler.OperateInventoryItemByFriendlyId(new EntityKey()
                {
                    Id = entityProfile.Entity.Id,
                    Type = entityProfile.Entity.Type
                }, operation, log);

            if (operationResult.Error != null)
            {
                return ErrorHandler.ThrowError<FoodHubDataInfo>(operationResult.Error);
            }

            // send fill food wallet request
            // var foodInfo = new FoodHubDataInfo(ServerTimeUtc.AddHours(GameConstants.MAX_FOOD_HUB_HOUR));
            var foodInfo = new FoodHubDataInfo(ServerTimeUtc.AddMinutes(GameConstants.MAX_FOOD_HUB_HOUR));
            foodInfo = await MidWalletHandler.SendFillFoodWalletRequest(profileId, foodInfo, log);

            // return the result
            return new AzfSendFoodFillResult()
            {
                ProfileId = profileId,
                FoodHubDataInfo = foodInfo
            };
        }


        [FunctionName(AFunctions.GetFoodHubStatusMethod)]
        public static async Task<dynamic> GetFoodHubStatus(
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

            var data = await MidWalletHandler.GetFoodHubDataInfo(profileId, log);
            if (data != null)
            {
                return new AzfGetFoodHubResult()
                {
                    ProfileId = profileId,
                    FoodHubDataInfo = data
                };
            }

            return new AzfGetFoodHubResult()
            {
                ProfileId = profileId,
                FoodHubDataInfo = null
            };
        }

        #endregion
    }
}