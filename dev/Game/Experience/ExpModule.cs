using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Game.Notification;
using Microsoft.Extensions.Logging;
using Uholumin.Ghostmon.Pet;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Experience;

public class ExpModule : BaseAzureModule
{
    private static Dictionary<int, BondLevelUnlockInfo> _petBondLevelUnlockInfos = new();


    /// <summary>
    ///  get 
    /// </summary>
    /// <param name="eExpType"></param>
    /// <param name="rank"></param>
    /// <returns></returns>
    private static BondLevelUnlockInfo GetLevelUnlockInfo(EGhsEntityType eGhsEntity, int rank)
    {
        if (rank < 0) return null; // invalid rank

        if (eGhsEntity == EGhsEntityType.Player)
        {
            return null;
        }
        else if (eGhsEntity == EGhsEntityType.Pet)
        {
            var bondLevelTable = ConfigHandler.Tables.TbPetBondLevel;

            if (!_petBondLevelUnlockInfos.ContainsKey(rank))
            {
                var newInfo = BondLevelUnlockInfo.Create(bondLevelTable, rank);

                _petBondLevelUnlockInfos[rank] = newInfo;
            }

            return _petBondLevelUnlockInfos[rank];
        }

        return null;
    }


    /// <summary>
    ///   add exp to entity
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="type"></param>
    /// <param name="gameEntityId"></param>
    /// <param name="expToAdd"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<TAzfAddExpResult>> AddExpToEntityAsync<TAzfAddExpResult>(string playFabId,
        EGhsEntityType type, string gameEntityId,
        int expToAdd)
        where TAzfAddExpResult : AzfAddExpResult
    {
        switch (type)
        {
            case EGhsEntityType.Player:
                return new AzfExecuteResult<TAzfAddExpResult>(); // todo add player section in next version 
                break;
            case EGhsEntityType.Pet:
                var petEntityResult = await PetModule.GetAllPetsFromUser(playFabId);
                if (petEntityResult.Error != null)
                {
                    return ErrorHandler.ThrowError<TAzfAddExpResult>(petEntityResult.Error);
                }

                var gamePetDict = petEntityResult.Result.GetDictionary();
                if (gamePetDict.TryGetValue(gameEntityId, out var pet))
                {
                    var prevLevel = pet.CurrentLevel;
                    var prevBondValue = pet.Bound;
                    var resultValue = prevBondValue + expToAdd;
                    var unlockInfo = GetLevelUnlockInfo(EGhsEntityType.Pet, pet.PetData?.Rarity ?? - 1);

                    if (unlockInfo == null)
                    {
                        return ErrorHandler.ThrowError<TAzfAddExpResult>(NetworkErrorCode.DataTableNotFound);
                    }

                    var result = LevelInfo.Create(unlockInfo, resultValue, gameEntityId);
                    var updatedLevel = result.CurrentLevel;
                    var reachNewLevel = updatedLevel > prevLevel;

                    // update user pets data
                    pet.Bound = resultValue;
                    pet.CurrentLevel = updatedLevel;
                    gamePetDict[pet.PetGameId] = pet;
                    petEntityResult.Result.Pets = gamePetDict.Values.ToList();

                    var setResult = await PetModule.SetGamePetsAsync(playFabId, petEntityResult.Result);

                    if (setResult.Error != null)
                    {
                        return ErrorHandler.ThrowError<TAzfAddExpResult>(setResult.Error);
                    }

                    // if unlock a new level, assign new level reward ( currently no data)
                    if (reachNewLevel)
                    {
                        // var rewardedObjectResult =
                        //     await AssignNewLevelResult(type, gameEntityId, null, prevLevel, updatedLevel);
                        //
                        // if (rewardedObjectResult.Error != null)
                        // {
                        //     return ErrorHandler.ThrowError<TRes>(rewardedObjectResult.Error);
                        // }

                        var rewardResult = new BundledRewardDataObject();
                    }

                    // get return value 
                    var addExpResult = result.ConvertToAzfAddExpResult<AzfAddPetBondExpResult>(reachNewLevel);
                    if (addExpResult != null) addExpResult.UpdatedPetInfo = pet.ToClientObject();

                    return new AzfExecuteResult<TAzfAddExpResult>()
                    {
                        Result = addExpResult as TAzfAddExpResult
                    };
                }

                return ErrorHandler.PetNotFound<TAzfAddExpResult>();
        }

        return new AzfExecuteResult<TAzfAddExpResult>();
    }

    // private static async Task<ExecuteResult<GrantRewardResult>> AssignNewLevelResult(
    //     EGhsEntityType type, string entityId, LevelTable levelTable, int prevLevel, int newLevel)
    // {
    //     var newLevelReward = new BundledRewardDataObject();
    //     
    //     // var newLevelRewardResult = new GrantRewardResult();
    //     // var table = levelTable.Table;
    //     // var levels = table.Skip(prevLevel).Take(newLevel - prevLevel);
    //     // var rewards = levels.Where(x => x.Reward != null).Select(x => x.Reward).ToList();
    //     // var rewardsCount = rewards.Count;
    //     //
    //     // {
    //     //     var profileLevelTable = levelTable as ProfileLevelTable;
    //     //
    //     //     if (profileLevelTable != null)
    //     //     {
    //     //         var newLevelEvents = new ProfileEventContainer();
    //     //         var events = profileLevelTable.LevelEvents.Where(x => x != null).Select(x => x).ToList();
    //     //         var eventsCount = events.Count;
    //     //         for (int i = 0; i < rewardsCount; i++)
    //     //         {
    //     //             var reward = rewards[i];
    //     //             newLevelReward = newLevelReward.MergeReward(reward);
    //     //         }
    //     //
    //     //         for (int i = 0; i < eventsCount; i++)
    //     //         {
    //     //             var eventContainer = events[i];
    //     //             newLevelEvents = newLevelEvents.Merge(eventContainer);
    //     //         }
    //     //
    //     //         var deliveryObject = profileLevelTable.RewardDelivery ?? new RewardDelivery();
    //     //         var devliveryType = deliveryObject.DeliveryType;
    //     //         if (devliveryType == RewardDeliveryType.GRANT_IMMEDIATELY)
    //     //         {
    //     //             // grant reward
    //     //             var grantResult = await RewardModule.GrantRewardToProfileAsync(newLevelReward, entityId);
    //     //             if (grantResult.Error != null)
    //     //             {
    //     //                 return ErrorHandler.ThrowError<GrantRewardResult>(grantResult.Error);
    //     //             }
    //     //
    //     //             newLevelRewardResult = grantResult.Result;
    //     //         }
    //     //         else
    //     //         {
    //     //             // send reward to inbox
    //     //             var notification = CBSNotification.FromRewardDelivery(deliveryObject, newLevelReward);
    //     //             var sendNotificationResult = await NotificationModule.SendNotificationAsync(notification, entityId);
    //     //             if (sendNotificationResult.Error != null)
    //     //             {
    //     //                 return ErrorHandler.ThrowError<GrantRewardResult>(sendNotificationResult.Error);
    //     //             }
    //     //         }
    //     //
    //     //         // execute profile events
    //     //         EventModule.ExecuteProfileEventContainer(entityId, newLevelEvents);
    //     //     }
    //     // }
    //     //
    //     if (type == EGhsEntityType.Player) 
    //
    //     return new AzfExecuteResult<BundledRewardDataObject>
    //     {
    //         Result = newLevelReward
    //     };
    // }

    // public static async Task<ExecuteResult<FunctionAddExpirienceResult>> AddExpirienceToEntityAsync(
    //     CBSEntityType type, string entityID, int expToAdd)
    // {
    //     var entityLevelDetail = await GetExpirienceDetailOfEntityAsync(type, entityID);
    //     if (entityLevelDetail.Error != null)
    //     {
    //         return ErrorHandler.ThrowError<FunctionAddExpirienceResult>(entityLevelDetail.Error);
    //     }
    //
    //     var prevLevelResult = entityLevelDetail.Result;
    //     var prevLevel = prevLevelResult.CurrentLevel;
    //     var oldExpValue = prevLevelResult.CurrentExp;
    //
    //     var levelTableResult = await GetEntityLevelTableAsync(type);
    //     if (levelTableResult.Error != null)
    //     {
    //         return ErrorHandler.ThrowError<FunctionAddExpirienceResult>(levelTableResult.Error);
    //     }
    //
    //     var levelTable = levelTableResult.Result;
    //     var levelMultiply = levelTable.GetExpMultiply();
    //
    //     var resultValue = oldExpValue + (int) Math.Floor(expToAdd * levelMultiply);
    //
    //     if (type == CBSEntityType.PLAYER)
    //     {
    //         var updateResult =
    //             await StatisticModule.UpdateProfileStatisticValueAsync(
    //                 entityID, StatisticKeys.PlayerExpirienceStatistic, resultValue);
    //         if (updateResult.Error != null)
    //         {
    //             return ErrorHandler.ThrowError<FunctionAddExpirienceResult>(updateResult.Error);
    //         }
    //     }
    //     else if (type == CBSEntityType.CLAN)
    //     {
    //         var updateResult =
    //             await ClanStatisticModule.UpdateClanStatisticValueAsync(entityID, StatisticKeys.ClanExpirienceStatistic,
    //                                                                     resultValue);
    //         if (updateResult.Error != null)
    //         {
    //             return ErrorHandler.ThrowError<FunctionAddExpirienceResult>(updateResult.Error);
    //         }
    //     }
    //
    //     var result = ParseLevelInfoDetail(levelTable, resultValue, entityID);
    //     var updatedLevel = result.CurrentLevel;
    //     var reachNewLevel = updatedLevel > prevLevel;
    //     if (reachNewLevel)
    //     {
    //         var rewardedObjectResult = await AssignNewLevelResult(type, entityID, levelTable, prevLevel, updatedLevel);
    //         if (rewardedObjectResult.Error != null)
    //         {
    //             return ErrorHandler.ThrowError<FunctionAddExpirienceResult>(rewardedObjectResult.Error);
    //         }
    //
    //         var rewardResult = rewardedObjectResult.Result;
    //         return new ExecuteResult<FunctionAddExpirienceResult>
    //         {
    //             Result = result.ToAddExpResult(reachNewLevel, rewardResult)
    //         };
    //     }
    //
    //     return new ExecuteResult<FunctionAddExpirienceResult>
    //     {
    //         Result = result.ToAddExpResult(reachNewLevel, null)
    //     };
    // }
}