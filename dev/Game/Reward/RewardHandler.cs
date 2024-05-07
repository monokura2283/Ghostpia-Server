using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Entity.Reward;
using Microsoft.Extensions.Logging;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon.Experience;
using Uholumin.Ghostmon.Travel;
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
                    Amount = 10000
                }
            },
            RewardItems = new List<RewardResDataObject>()
            {
                new()
                {
                    ResTableId = "100004",
                    ERewardItemType = ERewardItemType.FurnitureItem,
                    Amount = 5
                },
                new()
                {
                    ResTableId = "100002",
                    ERewardItemType = ERewardItemType.FurnitureItem,
                    Amount = 3
                },
                new()
                {
                    ResTableId = "100002",
                    ERewardItemType = ERewardItemType.TravelItem,
                    Amount = 10
                },
                new()
                {
                    ResTableId = "200002",
                    ERewardItemType = ERewardItemType.TravelItem,
                    Amount = 10
                },
                new()
                {
                    ResTableId = "400001",
                    ERewardItemType = ERewardItemType.TravelItem,
                    Amount = 10
                },
                new()
                {
                    ResTableId = "800001",
                    ERewardItemType = ERewardItemType.TravelItem,
                    Amount = 1
                },
                new()
                {
                    ResTableId = "100003",
                    ERewardItemType = ERewardItemType.PetItem,
                    Amount = 10
                },
            }
        }, profileId, entityKey, log);
        return result;
    }

    #endregion

    #endregion

    #region grant to profile

    public static async Task<AzfExecuteResult<AzfGrantRewardResult>> GrantRewardToProfileAsync(
        TravelRewardUserEntityDataObject rewardObject,
        string profileId, PlayFab.ProfilesModels.EntityKey entityKey, ILogger log)
    {
        // grant reward to player   update packs
        var toClaimRewardBundle = new BundledRewardDataObject()
        {
            RewardItems = rewardObject.RewardItems,
            CurrencyPacks = rewardObject.CurrencyPacks,
            BondRewardData = rewardObject.BondRewardData
        };

        log?.LogInformation(
            $" grant reward to player {rewardObject.RewardId} | items: {toClaimRewardBundle.RewardItems.Count} | currency: {toClaimRewardBundle.CurrencyPacks.Count}");
        return await GrantRewardToProfileAsync(toClaimRewardBundle, profileId, entityKey, log);
    }


    /// <summary>
    ///  Grant reward to the profile, update the inventory, currency, exp, etc
    ///  [important] The amount must be positive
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

            log?.LogInformation($"start grant items");

            // grant items
            var rewardItems = rewardObject?.RewardItems;
            if (rewardItems is { Count: > 0 })
            {
                foreach (var rItem in rewardItems)
                {
                    log?.LogInformation($"grant to reward: {rItem.ERewardItemType}_{rItem.ResTableId}");

                    if (rItem.Amount > 0)
                    {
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
                      
                        if (grantResult.Error != null)
                        {
                            return ErrorHandler.ThrowError<AzfGrantRewardResult>(grantResult.Error);
                        }
                    }
                }
            }

            log?.LogInformation($"finish grant items");

            #endregion

            #region currencies

            var currencies = rewardObject?.CurrencyPacks ?? new List<CurrencyPackObject>();

            if (currencies is { Count: > 0 })
            {
                foreach (var currency in currencies)
                {
                    log?.LogInformation($"grant currency: {currency.CurrencyType}");

                    if (currency.Amount > 0)
                    {
                        await CurrencyHandler.AddCurrencyAsync(profileId,
                            entityKey, currency.CurrencyType
                            , currency.Amount, log);
                    }
                }
            }

            log?.LogInformation($"finish grant currency");

            #endregion

            #region pet bond value

            var bondRewards = rewardObject?.BondRewardData ?? new List<BondRewardDataObject>();

            if (bondRewards is { Count: > 0 })
            {
                foreach (var bondReward in bondRewards)
                {
                    log?.LogInformation($"grant bond value: {bondReward.PetGameId}");

                    if (bondReward.BondValue > 0)
                    {
                        var levelInfo = await ExpModule.AddExpToEntityAsync<AzfAddPetBondExpResult>(profileId,
                            EGhsEntityType.Pet,
                            bondReward.PetGameId, (int)bondReward.BondValue);

                        if (levelInfo.Error != null)
                        {
                            return ErrorHandler.ThrowError<AzfUsePetItemResult>(levelInfo.Error);
                        }
                    }
                }
            }

            #endregion


            // // grant exp
            // var hasExp = rewardObject.AddExperience;
            // var expVal = rewardObject.ExperienceValue;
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
    /// <param name="bundle"></param>
    /// <param name="travelTeamEntity"></param>
    /// <param name="beginTime"></param>
    /// <param name="endTime"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static TravelRewardUserEntityDataObject GenerateTravelRewardData(string profileId,
        CompleteTravelRewardBundle bundle,
        TravelTeamEntityObject travelTeamEntity,
        DateTime beginTime, DateTime endTime,
        ILogger log = null)
    {
        // if the bundle is null, then return empty data
        if (bundle == null)
        {
            return new TravelRewardUserEntityDataObject();
        }

        var teamPetGameIds = travelTeamEntity.TeamPlayers.Select(p => p.PetGameId).ToList();
        log?.LogInformation($"Update Bound Reward Data {teamPetGameIds.Count} | BondValue: {bundle.AddBoundValue}");
        bundle.UpdateBoundRewardData(teamPetGameIds);
        var rewardGameId = $"{profileId}_{beginTime}_{endTime}";
        log?.LogInformation("Build Reward Object" + rewardGameId);
        return TravelRewardUserEntityDataObject.Build(rewardGameId, beginTime, endTime, bundle, ClaimStatus.Unrewarded);
    }

    #endregion
}