using System;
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
    #region admin level

    [FunctionName(AFunctions.OperateInventoryMethod)]
    public static async Task<dynamic> OperateInventoryTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());

        var azfRequest = context.Get<AzfGrantItemsRequest>();
        var amount = Math.Clamp(azfRequest.Amount, 0, azfRequest.Amount);
        var entityProfile = context.CallerEntityProfile;
        var entityKey = entityProfile.Entity;


        var operationResponse = await OperateInventoryItem(new EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
            GenerateInventoryOperation(OperationType.Add,
                new InventoryItemReference()
                {
                    AlternateId = new AlternateId() { Type = "FriendlyId", Value = azfRequest.ItemId }
                }, amount));


        if (operationResponse.Error != null)
        {
            return ErrorHandler.ThrowError<ExecuteInventoryOperationsResponse>(operationResponse.Error
                .NetworkErrorCode);
        }

        var result = new AzFExecuteResult<ExecuteInventoryOperationsResponse>()
        {
            Result = operationResponse.Result
        };

        return result;
    }

    #endregion


    #region economic inventory

    public static async Task<AzFExecuteResult<GetInventoryItemsResponse>> GetInventoryItem(EntityKey entityKey)
    {
        var request = new GetInventoryItemsRequest()
        {
            Entity = new PlayFab.EconomyModels.EntityKey() { Id = entityKey.Id, Type = entityKey.Type }
        };

        var api = await PFabEconomyInstanceApi();
        var inventoryItemsResponse = await api.GetInventoryItemsAsync(request);
        if (inventoryItemsResponse.Error != null)
        {
            return ErrorHandler.ThrowError<AzfInventoryOperationsResult>(inventoryItemsResponse.Error);
        }

        return new AzFExecuteResult<GetInventoryItemsResponse>()
        {
            Result = inventoryItemsResponse.Result
        };
    }


    /// <summary>
    ///  operate inventory item
    /// </summary>
    /// <param name="entityKey"></param>
    /// <param name="operation"></param>
    /// <returns></returns>
    public static async Task<AzFExecuteResult<ExecuteInventoryOperationsResponse>> OperateInventoryItem(
        EntityKey entityKey, InventoryOperation operation)
    {
        var request = new ExecuteInventoryOperationsRequest()
        {
            Entity = new PlayFab.EconomyModels.EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
            Operations = new List<InventoryOperation> { operation }
        };

        var api = await PFabEconomyInstanceApi();
        var inventoryOperationResponse = await api.ExecuteInventoryOperationsAsync(request);
        if (inventoryOperationResponse.Error != null)
        {
            return ErrorHandler.ThrowError<AzfInventoryOperationsResult>(inventoryOperationResponse.Error);
        }

        return new AzFExecuteResult<ExecuteInventoryOperationsResponse>()
        {
            Result = inventoryOperationResponse.Result
        };
    }

    #endregion

    #region inventory operations

    public enum OperationType
    {
        Add,
        Subtract,
        Purchase,
        Transfer,
        Update,
        // Add more operation types as needed
    }

    public static InventoryOperation GenerateInventoryOperation(OperationType operationType,
        InventoryItemReference itemReference, int amount = 0)
    {
        var inventoryOperation = new InventoryOperation();

        switch (operationType)
        {
            case OperationType.Add:
                inventoryOperation.Add = new AddInventoryItemsOperation()
                {
                    Item = itemReference,
                    Amount = amount
                };
                break;
            case OperationType.Subtract:
                inventoryOperation.Subtract = new SubtractInventoryItemsOperation()
                {
                    Item = itemReference,
                    Amount = amount
                };
                break;
            case OperationType.Purchase:
                inventoryOperation.Purchase = new PurchaseInventoryItemsOperation()
                {
                    Item = itemReference,
                    Amount = amount
                };
                break;
            case OperationType.Transfer:
            case OperationType.Update:
                return null;
        }

        return inventoryOperation;
    }

    #endregion
}