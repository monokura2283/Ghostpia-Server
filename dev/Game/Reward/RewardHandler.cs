using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity.Reward;
using PlayFab.ServerModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Reward;

public class RewardHandler : BaseAzureModule
{
    #region generate  reward data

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
    public static TravelRewardUserEntityDataObject GenerateTravelRewardData(string profileId,
        string rewardTravelEventId,
        TravelTeamEntityObject travelTeamEntity, DateTime beginTime, DateTime endTime)
    {
        var tableReward = ConfigHandler.Tables.TbTravelReward;
        var rewardData = tableReward.Get(rewardTravelEventId);
        if (rewardData == null)
        {
            return null;
        }

        var rewardResList = new List<RewardResDataObject>();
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

        // var tableTravelItem = ConfigHandler.Tables.TbTravelItem;
        // var travelItemData = tableTravelItem.Get(rewardData.TravelItemId);
        // if (travelItemData != null)
        // {
        //     // todo remove the hard code amount
        //     var rewardItem = GenerateItemRewardData(travelItemData.TravelItemId, rewardData.TravelItemRequestId,
        //         teamTravelTools,
        //         rewardData.TravelItemPercentage, 10, ERewardItemType.TravelItem);
        //     if (rewardItem != null)
        //     {
        //         rewardResList.Add(rewardItem);
        //     }
        // }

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
        return TravelRewardUserEntityDataObject.Build(rewardGameId, beginTime, endTime, rewardResList,
            ClaimStatus.Unrewarded);
    }


    private static RewardResDataObject GenerateItemRewardData(string tableId, string requiredTableId,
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

        var rewardResData = new RewardResDataObject()
        {
            ResTableId = tableId,
            ERewardItemType = rType,
            Amount = amount
        };

        return rewardResData;
    }

    #endregion


    #region grent  reward

    #region regist  reward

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


    #region login  reward

    public static async Task<AzfExecuteResult<AzfGrantRewardResult>> GrantLoginRewardAsync(string profileId,
        PlayFab.ProfilesModels.EntityKey entityKey)
    {
        var result = await GrantRewardToProfileAsync(new BundledRewardDataObject()
        {
            CurrencyPacks = new List<CurrencyPackObject>()
            {
                new()
                {
                    CurrencyType = InventoryConstants.GoldCoinStackId,
                    Amount = 100
                }
            },
            RewardItems = new List<RewardResDataObject>()
            {
                new()
                {
                    ResTableId = "100001",
                    ERewardItemType = ERewardItemType.FurnitureItem,
                    Amount = 1
                }, new RewardResDataObject()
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
        }, profileId, entityKey);
        return result;
    }

    #endregion


    public static async Task<AzfExecuteResult<AzfGrantRewardResult>> GrantRewardToProfileAsync(
        BundledRewardDataObject rewardObject,
        string profileId, PlayFab.ProfilesModels.EntityKey entityKey)
    {
        if (rewardObject != null)
        {
            var grantedInstances = new List<PlayFab.ClientModels.ItemInstance>();

            // // grant items
            // var items = rewardObject.;
            // if (items != null && items.Count > 0)
            // {
            //     var grantResult = await InternalGrantItemsToPlayerAsync(ItemsCatalogID, items, profileID);
            //     if (grantResult.Error != null)
            //     {
            //         return ErrorHandler.ThrowError<GrantRewardResult>(grantResult.Error);
            //     }
            //
            //     var instances = grantResult.Result.ItemGrantResults ?? new List<GrantedItemInstance>();
            //     var clientInstances = instances.ToClientInstances();
            //     grantedInstances = grantedInstances.Concat(clientInstances).ToList();
            // }
            //
            // // grant lutboxes
            // var lutboxes = rewardObject.Lootboxes;
            // if (lutboxes != null && lutboxes.Count > 0)
            // {
            //     var grantResult = await InternalGrantItemsToPlayerAsync(ItemsCatalogID, lutboxes, profileID);
            //     if (grantResult.Error != null)
            //     {
            //         return ErrorHandler.ThrowError<GrantRewardResult>(grantResult.Error);
            //     }
            //
            //     var instances = grantResult.Result.ItemGrantResults ?? new List<GrantedItemInstance>();
            //     var clientInstances = instances.ToClientInstances();
            //     grantedInstances = grantedInstances.Concat(clientInstances).ToList();
            // }

            // var accountInfo = await PFabServerApi.GetUserAccountInfoAsync(new GetUserAccountInfoRequest
            // {
            //     PlayFabId = profileId
            // });
            //
            // var entityKey = new EntityKey
            // {
            //     Id = accountInfo.Result?.UserInfo.TitleInfo?.TitlePlayerAccount?.Id,
            //     Type = accountInfo.Result?.UserInfo.TitleInfo?.TitlePlayerAccount?.Id
            // };

            #region currencies

            var currencies = rewardObject.CurrencyPacks;
            if (currencies is { Count: > 0 })
            {
                foreach (var currency in currencies)
                {
                    var code = currency.CurrencyType;
                    var val = currency.Amount;
                    await CurrencyHandler.AddCurrencyAsync(profileId,
                        entityKey,
                        ECurrencyType.GoldCoin, val);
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
}