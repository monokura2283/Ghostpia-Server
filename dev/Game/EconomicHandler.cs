using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.ServerModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon.Economic;
using Uholumin.Ghostmon.Handlers;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class EconomicHandler : BaseFunctionModule
{
    [FunctionName(AFunctions.GrantItem)]
    public static async Task<dynamic> GrantItem(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());

        var azfRequest = context.Get<AzFGrantItemsRequest>();

        var amount = Math.Clamp(azfRequest.Amount, 0, 1000);

        var entityProfile = context.CallerEntityProfile;
        var entityKey = entityProfile.Entity;
        var request = new ExecuteInventoryOperationsRequest
        {
            Entity = new EntityKey { Id = entityKey.Id, Type = entityKey.Type },
            Operations = new List<InventoryOperation>
            {
                new InventoryOperation
                {
                    Add = new AddInventoryItemsOperation()
                    {
                        Item = new InventoryItemReference
                            { AlternateId = new AlternateId { Type = "FriendlyId", Value = azfRequest.ItemId } },
                        Amount = amount,
                    }
                },
            }
        };

        var api = await PFabEconomyInstanceApi();
        var opResult = await api.ExecuteInventoryOperationsAsync(request);

        if (opResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzFErrorResult>(opResult.Error);
        }

        var result = new AzFInventoryOperationsResult()
        {
            ETag = opResult.Result.ETag,
            IdempotencyId = opResult.Result.IdempotencyId,
            TransactionIds = opResult.Result.TransactionIds
        };

        return result;
    }


    public static async Task<AzFExecuteResult<Dictionary<string, CurrencyPack>>> GetCurrencyAsync(
        PlayFab.ProfilesModels.EntityKey entityKey)
    {
        // initialize the result
        var result = new Dictionary<string, CurrencyPack>();
        result[InventoryConstants.CURRENCY_TYPE_GOLD] = new CurrencyPack()
        {
            CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_GOLD),
            Amount = 0
        };
        result[InventoryConstants.CURRENCY_TYPE_SPOWER] = new CurrencyPack()
        {
            CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_SPOWER),
            Amount = 0
        };

        var request = new GetInventoryItemsRequest()
        {
            Entity = new EntityKey { Id = entityKey.Id, Type = entityKey.Type }
        };

        var api = await PFabEconomyInstanceApi();
        var inventoryItemsResponse = await api.GetInventoryItemsAsync(request);
        if (inventoryItemsResponse.Error != null)
        {
            return ErrorHandler.ThrowError<Dictionary<string, CurrencyPack>>(inventoryItemsResponse.Error);
        }

        foreach (var item in inventoryItemsResponse.Result.Items)
        {
            switch (item.Id)
            {
                case InventoryConstants.CURRENCY_TYPE_GOLD:
                    result[InventoryConstants.CURRENCY_TYPE_GOLD] = new CurrencyPack()
                    {
                        CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_GOLD),
                        Amount = item.Amount ?? 0
                    };
                    break;
                case InventoryConstants.CURRENCY_TYPE_SPOWER:
                    result[InventoryConstants.CURRENCY_TYPE_SPOWER] = new CurrencyPack()
                    {
                        CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_SPOWER),
                        Amount = item.Amount ?? 0
                    };
                    break;
            }
        }

        return new AzFExecuteResult<Dictionary<string, CurrencyPack>>()
        {
            Result = result
        };
    }
}