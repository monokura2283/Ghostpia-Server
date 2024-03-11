using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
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
                            { AlternateId = new AlternateId { Type = "FriendlyId", Value = "SPP" } },
                        Amount = 300,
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
}