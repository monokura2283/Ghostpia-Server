using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
using PlayFab.ProfilesModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.Reward;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;
using EntityKey = PlayFab.EconomyModels.EntityKey;

namespace Uholumin.Ghostmon.Store
{
    public class PurchaseModule : BaseAzureModule
    {
        [FunctionName(AFunctions.PostIAPProcessMethod)]
        public static async Task<dynamic> PostIapProcessTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req, ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfIAPPostProcessRequest>();
            var entityProfile = context.CallerEntityProfile;
            var entityToken = context.TitleAuthenticationContext.EntityToken;
            var entityKey = entityProfile.Entity;
            var titleId = context.TitleAuthenticationContext.Id;

            log.LogInformation($" Start PostIapProcessTrigger - {entityKey.Id}");
            var processResult = await PostPurchaseProcessAsync(request, entityProfile, log);
            if (processResult.Error != null)
            {
                // 临时使用奖励，把购买物品放进玩家背包。
                var resType = (ERewardItemType)Enum.Parse(typeof(ERewardItemType), request.ItemResType.ToString(), true);
                var itemResId = request.ItemResTableId;
                var res = await RewardHandler.GrantLoginRewardAsync(resType, itemResId, request.ProfileId, entityKey, log);
                var result = new AzfPostLoginResult()
                {
                    ProfileId = request.ProfileId,
                    DisplayName = string.Empty,
                    RewardData = res.Error == null ? res.Result : null,
                };
                return result;
                // 临时使用奖励，把购买物品放进玩家背包。
                
                log.LogInformation($" PostIapProcessTrigger Error - {JsonConvert.SerializeObject(processResult)}");
                return ErrorHandler.ThrowError(processResult.Error);
            }

            log.LogInformation($" Finish PostIapProcessTrigger - {processResult.Result}");
            return processResult.Result;
        }

        public static async Task<AzfExecuteResult<AzfPurchaseResult>> PostPurchaseProcessAsync(
            AzfIAPPostProcessRequest request, EntityProfileBody entityProfile, ILogger log)
        {
            var profileId = request.ProfileId;
            var resType = request.ItemResType;
            var itemResId = request.ItemResTableId;
            var itemFabId = request.StoreItemFabId;
            var storeId = request.StoreFabId;
            var priceInfo = request.PriceInfo;
            var grantedCurrencies = new Dictionary<string, uint>();
            StoreLimitInfo limitation = null;
            var ecoApi = await PFabEconomyInstanceApi();

            if (storeId.IsNullOrEmpty()) return ErrorHandler.StoreNotFound<AzfPurchaseResult>();
            if (itemFabId.IsNullOrEmpty())
            {
                itemFabId = EconomicUtil.GetEconomicItemId(EconomicUtil.GetFriendlyName(resType.ToString(), itemResId));
            }

            if (itemFabId.IsNullOrEmpty())
            {
                log.LogWarning( $"Item not found - {resType} - {itemResId} - {itemFabId}");
                return ErrorHandler.ItemNotFound<AzfPurchaseResult>();
            }
            
            var alternateId = new AlternateId()
            {
                Type = EconomicSystemConstants.FriendlyId,
                Value = EconomicUtil.GetFriendlyName(resType.ToString(), itemResId)
            };

            log.LogInformation($"eco Api - {profileId} - {itemFabId} - {storeId} with {alternateId.Value} {priceInfo.PriceItemId} - {priceInfo.Amount}");
            var purchaseRes = await ecoApi.PurchaseInventoryItemsAsync(new PurchaseInventoryItemsRequest
            {
                Amount = 1,
                Entity = new EntityKey()
                {
                    Id = entityProfile.Entity.Id,
                    Type = entityProfile.Entity.Type
                },
                Item = new InventoryItemReference()
                {
                    Id = itemFabId,
                },
                PriceAmounts = new()
                {
                    new PurchasePriceAmount()
                    {
                        Amount = priceInfo.Amount,
                        ItemId = priceInfo.PriceItemId
                    }
                },
                StoreId = storeId
            });

            if (purchaseRes.Error != null)
            {
                log.LogWarning($"PurchaseInventoryItemsAsync Error - {JsonConvert.SerializeObject(purchaseRes)}");
                return ErrorHandler.ThrowError<AzfPurchaseResult>(purchaseRes.Error);
            }

            log.LogInformation($"PurchaseInventoryItemsAsync Transactions- {purchaseRes.Result.TransactionIds.Count}");

            // if (isPack && catalogID != CatalogKeys.ItemsCatalogID)
            // {
            //     var getInventoryResult = await InventoryModule.GetProfileInventoryFromAllCatalogsAsync(profileId);
            //     if (getInventoryResult.Error != null)
            //     {
            //         return ErrorHandler.ThrowError<FunctionIAPPostPurchaseResult>(getInventoryResult.Error);
            //     }
            //
            //     var inventoryItems = getInventoryResult.Result;
            //     var packItem = inventoryItems.FirstOrDefault(x => x.ItemId == itemId);
            //
            //     if (packItem != null)
            //     {
            //         var itemInstanceID = packItem.ItemInstanceId;
            //         var removeResult = await RemoveProfileInventoryItem(profileId, itemInstanceID);
            //         if (removeResult.Error != null)
            //         {
            //             return ErrorHandler.ThrowError<FunctionIAPPostPurchaseResult>(removeResult.Error);
            //         }
            //
            //         var itemsResult = await FabServerAPI.GetCatalogItemsAsync(new GetCatalogItemsRequest
            //         {
            //             CatalogVersion = catalogID
            //         });
            //         if (itemsResult.Error != null)
            //         {
            //             return ErrorHandler.ThrowError<FunctionIAPPostPurchaseResult>(itemsResult.Error);
            //         }
            //
            //         var fabItems = itemsResult.Result.Catalog;
            //         var fabItem = fabItems.FirstOrDefault(x => x.ItemId == itemId);
            //         var itemBundle = fabItem.Bundle ?? new CatalogItemBundleInfo();
            //         grantedCurrencies = itemBundle.BundledVirtualCurrencies;
            //     }
            // }
            //
            // if (catalogID == CatalogKeys.ItemsCatalogID)
            // {
            //     if (string.IsNullOrEmpty(storeId) && isPack)
            //     {
            //         var postResult = await ItemsModule.PostPurchaseProccessAsync(profileId, itemId);
            //         if (postResult.Error != null)
            //         {
            //             return ErrorHandler.ThrowError<FunctionIAPPostPurchaseResult>(postResult.Error);
            //         }
            //
            //         var result = postResult.Result;
            //         grantedCurrencies = result.PurchasedCurrencies;
            //     }
            //
            //     if (!string.IsNullOrEmpty(storeId))
            //     {
            //         var postRequest = new FunctionValidateStorePurchaseRequest
            //         {
            //             IsPack = isPack,
            //             ProfileID = profileId,
            //             ItemID = itemId,
            //             StoreID = storeId,
            //             TimeZoneOffset = timeZone
            //         };
            //         var postResult = await StoreModule.PostStorePurchaseProcessAsync(postRequest);
            //         if (postResult.Error != null)
            //         {
            //             return ErrorHandler.ThrowError<FunctionIAPPostPurchaseResult>(postResult.Error);
            //         }
            //
            //         var result = postResult.Result;
            //         grantedCurrencies = result.PurchasedCurrencies;
            //         limitation = result.Limitation;
            //     }
            // }
            return new AzfExecuteResult<AzfPurchaseResult>()
            {
                Result = new AzfPurchaseResult
                {
                    ProfileId = profileId,
                    TransactionIds = purchaseRes.Result.TransactionIds
                }
            };
        }
    }
}