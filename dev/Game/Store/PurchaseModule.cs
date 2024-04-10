using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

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

            var processResult = await PostPurchaseProcessAsync(request);
            if (processResult.Error != null)
            {
                return ErrorHandler.ThrowError(processResult.Error);
            }

            return processResult.Result;
        }


        public static async Task<AzfExecuteResult<AzfPurchaseResult>> PostPurchaseProcessAsync(
            AzfIAPPostProcessRequest request)
        {
            var profileId = request.ProfileId;
            var resType = request.ItemType;
            var itemId = request.StoreItemId;
            var isPack = request.IsPack;
            var storeId = request.StoreId;

            var grantedCurrencies = new Dictionary<string, uint>();
            StoreLimitInfo limitation = null;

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
                    GrantedCurrencies = grantedCurrencies,
                    LimitationInfo = limitation
                }
            };
        }
    }
}