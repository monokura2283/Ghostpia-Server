using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Entity;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class EconomicHandler : BaseAzureModule
{
    #region admin level

    [FunctionName(AFunctions.GmOperateInventoryMethod)]
    public static async Task<dynamic> AdminOperateInventoryTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());

        var azfRequest = context.GetRequest<AzfInventoryItemRequest>();
        var entityProfile = context.CallerEntityProfile;
        var amount = Math.Clamp(azfRequest.Amount, 0, azfRequest.Amount);

        // convert to server enum
        var operateType = (OperationType)azfRequest.OperationType;
        var operation = GenerateInventoryOperation(operateType,
            new InventoryItemReference()
            {
                AlternateId = new AlternateId()
                {
                    Type = "FriendlyId",
                    Value = azfRequest.ItemFriendId
                }
            }, amount);

        var operationResponse = await OperateInventoryItemByFriendlyId(new EntityKey()
        {
            Id = entityProfile.Entity.Id,
            Type = entityProfile.Entity.Type
        }, operation, log);

        // get operation result
        if (operationResponse.Error != null)
        {
            return ErrorHandler.ThrowError<ExecuteInventoryOperationsResponse>(operationResponse.Error
                .NetworkErrorCode);
        }

        var result = new AzfExecuteResult<ExecuteInventoryOperationsResponse>()
        {
            Result = operationResponse.Result
        };

        return result;
    }

    #endregion

    #region Triggers

    [FunctionName(AFunctions.GetInventoryMethod)]
    public static async Task<dynamic> GetInventoryTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());

        var azfRequest = context.GetRequest<AzfGetAllUserInventoryRequest>();
        var entityProfile = context.CallerEntityProfile;

        var result = await GetAllUserInventoryItemAsync(entityProfile.Entity.Type, entityProfile.Entity.Id, log);

        if (result.Error != null)
        {
            return ErrorHandler.ThrowError(result.Error);
        }

        return new AzfGetAllUserInventoryResult()
        {
            Inventory = result.Result
        };
    }

    [FunctionName(AFunctions.SellItemMethod)]
    public static async Task<dynamic> SellInventoryItemTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());

        var azfRequest = context.GetRequest<AzfSellItemRequest>();
        var entityProfile = context.CallerEntityProfile;
        var coinFriendlyName = EconomicUtil.GetCurrencyFriendlyName(EGameFabResType.GhostCoin);
        var tableId = EconomicUtil.GetTableId(azfRequest.ItemFriendlyId);
        if (tableId.IsNullOrEmpty()) return ErrorHandler.InvalidRequest<AzfSellItemResult>();
        var resType = EconomicUtil.GetResType(azfRequest.ItemFriendlyId);
        log?.LogInformation($"Sell Item: {azfRequest.ItemFriendlyId} - {resType}");
        var unitPrice = 0;
        switch (resType)
        {
            case EGameFabResType.PetItem:
                unitPrice = ConfigHandler.GetPetItem(tableId)?.Price ?? 0;
                break;
            case EGameFabResType.FurnitureItem:
                unitPrice = ConfigHandler.GetFurniture(tableId)?.Price ?? 0;
                break;
            case EGameFabResType.TravelItem:
                unitPrice = ConfigHandler.GetTravelItem(tableId)?.Price ?? 0;
                break;
            case EGameFabResType.None:
            case EGameFabResType.PostCard:
            case EGameFabResType.GhostCoin:
            case EGameFabResType.GameSpiritualPower:
            case EGameFabResType.PetPoolItem:
            case EGameFabResType.GhostPet:
                return ErrorHandler.InvalidRequest<AzfSellItemResult>();
        }

        log?.LogInformation($"Sell Item: {azfRequest.ItemFriendlyId} - {unitPrice}");
        var consumeTask = AddOrConsumeItemAsync(entityProfile.Entity.Id,
            entityProfile.Entity.Type,
            azfRequest.ItemFriendlyId, OperationType.Subtract, azfRequest.Amount, log);

        var getMoneyTask = AddOrConsumeItemAsync(entityProfile.Entity.Id,
            entityProfile.Entity.Type,
            coinFriendlyName, OperationType.Add, unitPrice * azfRequest.Amount, log);

        var results = await Task.WhenAll(consumeTask, getMoneyTask);

        if (results.Any(res => res.Error != null))
        {
            log?.LogError($"Sell Item error:  {results.First(res => res.Error != null).Error}");
            return ErrorHandler.ThrowError<AzfSellItemResult>(results.First(res => res.Error != null).Error);
        }

        var result = await GetAllUserInventoryItemAsync(entityProfile.Entity.Type, entityProfile.Entity.Id, log);
        if (result.Error != null)
        {
            return ErrorHandler.ThrowError(result.Error);
        }

        return new AzfSellItemResult()
        {
            IsSuccess = true,
            Inventory = result.Result
        };
    }

    #endregion


    #region basic modify operation

    /// <summary>
    ///  support add or subtract item
    /// </summary>
    /// <param name="entityKeyId"></param>
    /// <param name="entityType"></param>
    /// <param name="friendlyId"></param>
    /// <param name="operationType"></param>
    /// <param name="amount">if smaller than 0, will ignore</param>
    /// <param name="logger"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<ExecuteInventoryOperationsResponse>> AddOrConsumeItemAsync(
        string entityKeyId, string entityType, string friendlyId, OperationType operationType, int amount,
        ILogger logger)
    {
        if (amount <= 0) return new AzfExecuteResult<ExecuteInventoryOperationsResponse>();

        // consume item
        var operation = GenerateInventoryOperation(operationType,
            new InventoryItemReference()
            {
                AlternateId = EconomicUtil.GetAlternateId(friendlyId)
            },
            amount);

        // execute the operation
        var operationResult = await OperateInventoryItemByFriendlyId(new EntityKey()
        {
            Id = entityKeyId,
            Type = entityType
        }, operation, logger);

        if (operationResult.Error != null)
        {
            return ErrorHandler.ThrowError<ExecuteInventoryOperationsResponse>(operationResult.Error);
        }

        return new AzfExecuteResult<ExecuteInventoryOperationsResponse>();
    }

    #endregion


    #region economic inventory

    /// <summary>
    ///  currency stack id - GhostCoin and SpiritualPower
    /// </summary>
    /// <param name="entityKey"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<List<CurrencyPackObject>>> GetCurrencyPacks(EntityKey entityKey,
        ILogger log)
    {
        var userCurrencies = new List<CurrencyPackObject>();

        var request = new GetInventoryItemsRequest()
        {
            Entity = new EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
            Filter = "type eq 'currency'"
        };

        var api = await PFabEconomyInstanceApi();
        var currencies = await api.GetInventoryItemsAsync(request);
        if (currencies.Error != null)
        {
            return ErrorHandler.ThrowError<List<CurrencyPackObject>>(currencies.Error);
        }

        foreach (var item in currencies.Result.Items)
        {
            var itemProperty =
                JsonConvert.DeserializeObject<BaseInvItemProperty>(item.DisplayProperties.ToString() ?? string.Empty);

            if (itemProperty == null)
            {
                continue;
            }

            var ctype = EconomicUtil.GetCurrencyTypeByFriendlyName(itemProperty.FriendlyName);
            log?.LogInformation($"Currency type: {ctype} - {itemProperty.FriendlyName}");
            // set currency pack
            userCurrencies.Add(new CurrencyPackObject()
            {
                Amount = item.Amount ?? 0,
                CurrencyType = ctype,
            });
        }

        return new AzfExecuteResult<List<CurrencyPackObject>>()
        {
            Result = userCurrencies
        };
    }


    /// <summary>
    ///  get user inventory items
    /// </summary>
    /// <param name="entityType"></param>
    /// <param name="entityKeyId"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<List<InventoryItemObject>>> GetAllUserInventoryItemAsync(
        string entityType,
        string entityKeyId, ILogger log = null)
    {
        var inventoryResult = await FabInventoryItemsAsync(new PlayFab.EconomyModels.EntityKey()
        {
            Type = entityType,
            Id = entityKeyId
        }, log);

        if (inventoryResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfExecuteResult<List<InventoryItemObject>>>(inventoryResult.Error);
        }

        var inventoryItems =
            inventoryResult.Result?.Items?.Select(InventoryItemObject.Build).ToList();

        return new AzfExecuteResult<List<InventoryItemObject>>()
        {
            Result = inventoryItems
        };
    }


    /// <summary>
    ///  get all players inventory
    /// </summary>
    /// <param name="entityKey"></param>
    /// <returns></returns>
    private static async Task<AzfExecuteResult<GetInventoryItemsResponse>> FabInventoryItemsAsync(
        EntityKey entityKey, ILogger log = null)
    {
        var request = new GetInventoryItemsRequest()
        {
            Count = 50,
            Entity = new EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
        };

        var api = await PFabEconomyInstanceApi();
        var inventoryItemsResponse = await api.GetInventoryItemsAsync(request);
        if (inventoryItemsResponse.Error != null)
        {
            log?.LogInformation($"FabInventoryItemsAsync Error: {inventoryItemsResponse.Error.ErrorMessage}");
            return ErrorHandler.ThrowError<AzfInventoryOperationsResult>(inventoryItemsResponse.Error);
        }

        // get item details

        for (var index = 0; index < inventoryItemsResponse.Result.Items.Count; index++)
        {
            var item = inventoryItemsResponse.Result.Items[index];
            var result = await api.GetItemAsync(new GetItemRequest()
            {
                Id = item.Id
            });

            item.DisplayProperties = result.Result.Item.DisplayProperties;
            await api.UpdateInventoryItemsAsync(new UpdateInventoryItemsRequest()
            {
                Entity = entityKey,

                Item = new InventoryItem()
                {
                    Id = item.Id,
                    DisplayProperties = item.DisplayProperties,
                    Type = item.Type,
                    StackId = item.StackId,
                    Amount = item.Amount,
                    ExpirationDate = item.ExpirationDate
                }
            });

            inventoryItemsResponse.Result.Items[index] = item;
        }


        return new AzfExecuteResult<GetInventoryItemsResponse>()
        {
            Result = inventoryItemsResponse.Result
        };
    }


    /// <summary>
    ///  operate inventory item
    /// </summary>
    /// <param name="entityKey"></param>
    /// <param name="operation">use GenerateInventoryOperation(OperationType operationType, InventoryItemReference itemReference, int amount = 0)</param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<ExecuteInventoryOperationsResponse>> OperateInventoryItemByFriendlyId(
        EntityKey entityKey, InventoryOperation operation, ILogger log = null)
    {
        var request = new ExecuteInventoryOperationsRequest()
        {
            Entity = new PlayFab.EconomyModels.EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
            Operations = new List<InventoryOperation> { operation }
        };

        log?.LogInformation($"Start Get Eco Api");
        var api = await PFabEconomyInstanceApi();
        log?.LogInformation(
            $"  Eco Api : {api.apiSettings.TitleId} - {api.apiSettings.DeveloperSecretKey}");
        var inventoryOperationResponse = await api.ExecuteInventoryOperationsAsync(request);
        if (inventoryOperationResponse.Error != null)
        {
            log?.LogInformation($"OperateInventoryItemByFriendlyId Error: {inventoryOperationResponse.Error.ErrorMessage}");
            return ErrorHandler.ThrowError<AzfInventoryOperationsResult>(inventoryOperationResponse.Error);
        }

        return new AzfExecuteResult<ExecuteInventoryOperationsResponse>()
        {
            Result = inventoryOperationResponse.Result
        };
    }

    #endregion

    #region inventory operations

    public enum OperationType
    {
        Add = 0,
        Subtract = 1,
        Purchase = 2,
        Transfer = 3,

        Update = 4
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