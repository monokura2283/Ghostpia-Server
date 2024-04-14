using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Entity.Reward;
using Microsoft.Extensions.Logging;
using PlayFab.EconomyModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Reward;

public class RewardHandler : BaseAzureModule
{
    #region ctor

    private static Random _random;

    static RewardHandler()
    {
        _random = new Random();
    }

    #endregion

    #region logics

    #region register reward

    public static async Task<AzfExecuteResult<BundledRewardDataObject>> GrantRegistrationRewardAsync(string profileId)
    {
        // var levelResult = await ProfileExpModule.GetLevelTableAsync();
        // if (levelResult.Error == null)
        // {
        //     var levelData = levelResult.Result;
        //     if (levelData != null)
        //     {
        //         // grant reward
        //         var rewardObject = levelData.RegistrationPrize;
        //         var grantResult = await GrantRewardToProfileAsync(rewardObject, profileId);
        //         // execute events
        //         var profileEvent = levelData.RegistrationEvents;
        //         // EventModule.ExecuteProfileEventContainer(profileId, profileEvent);
        //         return new AzfExecuteResult<BundledRewardDataObject>
        //         {
        //             Result = rewardObject
        //         };
        //     }
        // }

        return new AzfExecuteResult<BundledRewardDataObject>() { };
    }

    #endregion

    #region login reward

    public static async Task<AzfExecuteResult<AzfGrantRewardResult>> GrantLoginRewardAsync(string profileId,
        PlayFab.ProfilesModels.EntityKey entityKey, ILogger log)
    {
        var result = await GrantRewardToProfileAsync(new BundledRewardDataObject()
        {
            CurrencyPacks = new List<CurrencyPackObject>()
            {
                new()
                {
                    CurrencyType = EGameFabResType.GhostCoin,
                    Amount = 1000
                }
            },
            RewardItems = new List<RewardResDataObject>()
            {
                new()
                {
                    ResTableId = "100001",
                    ERewardItemType = ERewardItemType.FurnitureItem,
                    Amount = 1
                },
                new RewardResDataObject()
                {
                    ResTableId = "100004",
                    ERewardItemType = ERewardItemType.FurnitureItem,
                    Amount = 1
                },
                new RewardResDataObject()
                {
                    ResTableId = "100002",
                    ERewardItemType = ERewardItemType.TravelItem,
                    Amount = 1
                },
            }
        }, profileId, entityKey, log);
        return result;
    }

    #endregion

    #endregion

    #region grant to profile

    /// <summary>
    ///  Grant reward to the profile, update the inventory, currency, exp, etc
    /// </summary>
    /// <param name="rewardObject"></param>
    /// <param name="profileId"></param>
    /// <param name="entityKey"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<AzfGrantRewardResult>> GrantRewardToProfileAsync(
        BundledRewardDataObject rewardObject,
        string profileId, PlayFab.ProfilesModels.EntityKey entityKey, ILogger log)
    {
        if (rewardObject != null)
        {
            #region items
            
            // grant items
            var rewardItems = rewardObject.RewardItems;
            foreach (var rItem in rewardItems)
            {
                log.LogInformation($"grant to reward: {rItem.ERewardItemType}_{rItem.ResTableId}");

                var operation = EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Add,
                                                                           new InventoryItemReference()
                                                                           {
                                                                               AlternateId = new AlternateId()
                                                                               {
                                                                                   Type = EconomicSystemConstants
                                                                                       .FriendlyId,
                                                                                   Value =
                                                                                       $"{rItem.ERewardItemType}_{rItem.ResTableId}"
                                                                               }
                                                                           }, rItem.Amount);

                var grantResult = await EconomicHandler.OperateInventoryItemByFriendlyId(new EntityKey()
                {
                    Id = entityKey.Id, Type = entityKey.Type
                }, operation, log);
            }

            #endregion
           
            #region currencies

            var currencies = rewardObject.CurrencyPacks;
            if (currencies is {Count: > 0})
            {
                foreach (var currency in currencies)
                {
                    var val = currency.Amount;
                    await CurrencyHandler.AddCurrencyAsync(profileId,
                                                           entityKey, currency.CurrencyType
                                                         , val);
                }
            }

            #endregion


            // grant exp
            // var hasExp = rewardObject.AddExpirience;
            // var expVal = rewardObject.ExpirienceValue;
            // if (hasExp && expVal > 0)
            // {
            //     var addExpResult = await ProfileExpModule.AddExpirienceToPlayerAsync(profileId, expVal);
            //     if (addExpResult.Error == null)
            //     {
            //         var levelInfo = addExpResult.Result ?? new FunctionAddExpirienceResult();
            //         if (levelInfo.NewLevelReached)
            //         {
            //             var levelReward = levelInfo.NewLevelReward ?? new GrantRewardResult();
            //             var grantedObject = levelReward.OriginReward ?? new RewardObject();
            //             var grantedLevelInstances =
            //                 levelReward.GrantedInstances ?? new List<PlayFab.ClientModels.ItemInstance>();
            //             var grantedLevelCurrencies = levelReward.GrantedCurrencies ?? new Dictionary<string, uint>();
            //             currencies = currencies.Concat(grantedLevelCurrencies).ToDictionary(x => x.Key, x => x.Value);
            //             grantedInstances = grantedInstances.Concat(grantedLevelInstances).ToList();
            //             rewardObject.MergeReward(grantedObject);
            //         }
            //     }
            // }

            return new AzfExecuteResult<AzfGrantRewardResult>
            {
                Result = new AzfGrantRewardResult
                {
                    OriginReward = rewardObject,
                }
            };
        }

        return new AzfExecuteResult<AzfGrantRewardResult>();
    }

    #endregion

    #region generate reward data

    /// <summary>
    ///  Generate the travel reward data for the user
    ///  from the reward event id, read the reward condition
    ///  check the travel item, furniture, pet, post card and generate the reward data
    /// </summary>
    /// <param name="profileId"></param>
    /// <param name="travelRewardId"></param>
    /// <param name="travelTeamEntity"></param>
    /// <param name="beginTime"></param>
    /// <param name="endTime"></param>
    /// <returns></returns>
    public static TravelRewardUserEntityDataObject GenerateTravelRewardData(string profileId,
                                                                            string travelRewardId,
                                                                            TravelTeamEntityObject travelTeamEntity,
                                                                            DateTime beginTime, DateTime endTime,
                                                                            ILogger log)
    {
        #region prepare team reward data

        var tableReward = ConfigHandler.Tables.TbTravelReward;
        var rewardDataRow = tableReward.Get(travelRewardId);
        if (rewardDataRow == null || travelTeamEntity == null)
        {
            return null;
        }

        log.LogInformation($"GenerateTravelRewardData: {profileId} - {travelRewardId} - {beginTime} - {endTime}");

        var teamTravelTools = new Dictionary<string, TravelItemObject>();
        foreach (var travelItem in travelTeamEntity.TravelItems)
        {
            if (travelItem == null) continue;
            teamTravelTools[travelItem.TableId] = travelItem;
        }

        log.LogInformation("teamTravelTools count: " + teamTravelTools.Count);

        #endregion

        // generate reward item data 
        // var totalPercent = rewardDataRow.ResItemPercentage.Sum();
        // var targetPick = _random.Next(0, (int)totalPercent * 100);

        var rewardResList = new List<RewardResDataObject>();

        for (int i = 0; i < rewardDataRow.ResGroupCount; i++)
        {
            log.LogInformation("data item index" + i);
            var rewardPercent = rewardDataRow.ResItemPercentage[i];
            var itemTableId = rewardDataRow.ResItemId[i];
            var resType = rewardDataRow.ResType[i];
            var amount = rewardDataRow.ResCount[i];
            // optional data
            var requiredItemId = string.Empty;
            if (rewardDataRow.TravelItemRequiedId.Count > i)
            {
                requiredItemId = rewardDataRow.TravelItemRequiedId[i];
            }

            var rewardItem = CreateRewardRes(itemTableId,
                                             requiredItemId, teamTravelTools, rewardPercent, amount, resType);
            if (rewardItem != null)
            {
                rewardResList.Add(rewardItem);
            }
        }

        var rewardGameId = $"{profileId}_{travelRewardId}_{beginTime}_{endTime}";
        log.LogInformation("Build Reward Object" + rewardGameId);
        return TravelRewardUserEntityDataObject.Build(rewardGameId, beginTime, endTime, rewardResList,
                                                      ClaimStatus.Unrewarded);
    }

    #endregion

    #region create reward item data

    /// <summary>
    ///  reward item type + reward item table id + reward item amount
    /// </summary>
    /// <param name="tableId"></param>
    /// <param name="requiredTableId"></param>
    /// <param name="toolbox"></param>
    /// <param name="chances"></param>
    /// <param name="amount"></param>
    /// <param name="rType"></param>
    /// <returns></returns>
    private static RewardResDataObject CreateRewardRes(string tableId, string requiredTableId,
                                                       Dictionary<string, TravelItemObject> toolbox, float chances,
                                                       int amount, int rType)
    {
        // if the item is not in the toolbox, then return null
        if (!requiredTableId.IsNullOrEmpty())
        {
            if (!toolbox.ContainsKey(requiredTableId))
            {
                return null;
            }
        }

        // if the reward type is not valid, then return null
        if (rType is > (int) ERewardItemType.RewardPet or < 0)
        {
            return null;
        }

        // Define your percentage range (e.g., 20% to 40%)
        var minPercentage = 0.000;
        var maxPercentage = 1;

        // Generate a random number between 0 and 1
        var randomValue = _random.NextDouble();
        var randomNumber = minPercentage + (randomValue * (maxPercentage - minPercentage));

        // todo use real condition
        // if (randomNumber > chances) 
        // {
        //     return null;
        // }

        var rewardResData = new RewardResDataObject()
        {
            ResTableId = tableId,
            ERewardItemType = (ERewardItemType) rType,
            Amount = amount
        };

        return rewardResData;
    }

    #endregion
}