using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Azure.Data.Tables;
using Uholumin.Ghostmon;
using Uholumin.Models;

namespace dev.Server;

/// <summary>
///  Cosmos Table operation class. If no CosmosConnectionString is provided, it will use StorageConnectionString.
/// </summary>
public class CosmosTable
{
    #region table loader

    private static string TableConnectionString
    {
        get
        {
            var cosmosConnectionString = BaseAzureModule.CosmosConnectionString;
            return string.IsNullOrEmpty(cosmosConnectionString)
                ? BaseAzureModule.StorageConnectionString
                : cosmosConnectionString;
        }
    }

    private static readonly TableServiceClient ServiceClient;

    static CosmosTable()
    {
        ServiceClient = new TableServiceClient(TableConnectionString);
    }

    #endregion

    #region table operation

    public static async Task<AzfExecuteResult<List<TableEntity>>> GetTableAsync(string tableId)
    {
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            await client.CreateIfNotExistsAsync();
            var queryResultsMaxPerPage = client.QueryAsync<TableEntity>();

            var entityList = await queryResultsMaxPerPage.ToListAsync();

            return new AzfExecuteResult<List<TableEntity>>
            {
                Result = entityList
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<List<TableEntity>>(err);
        }
    }

    public static async Task<AzfExecuteResult<Azure.Response>> DeleteTableAsync(string tableID)
    {
        try
        {
            var respone = await ServiceClient.DeleteTableAsync(tableID);
            return new AzfExecuteResult<Azure.Response>
            {
                Result = respone
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<Azure.Response>(err);
        }
    }

    #endregion

    #region entity operation

    public static async Task<AzfExecuteResult<TableEntity>> GetEntityAsync(string tableId, string partitionKey,
        string rowKey, string[] keys, int ttl = -1)
    {
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            await client.CreateIfNotExistsAsync();
            var entityResult = await client.GetEntityAsync<TableEntity>(partitionKey, rowKey, keys);
            var entity = entityResult.Value;
            return new AzfExecuteResult<TableEntity>()
            {
                Result = entity
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<TableEntity>(err);
        }
    }
    
    public static async Task<AzfExecuteResult<List<TableEntity>>> QueryEntitiesAsync(string tableId, string [] keys, string queryFilter)
    {
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            var resultList = new List<TableEntity>();
            await client.CreateIfNotExistsAsync();
            var entityResult = client.QueryAsync<TableEntity>(filter: queryFilter, select: keys);
            await foreach (TableEntity qEntity in entityResult)
            {
                resultList.Add(qEntity);
            }
            return new AzfExecuteResult<List<TableEntity>>
            {
                Result = resultList
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<List<TableEntity>>(err);
        }
    }
    

    public static async Task<AzfExecuteResult<Azure.Response>> UpsertEntityAsync(string tableId, TableEntity entity)
    {
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            await client.CreateIfNotExistsAsync();
            var respone = await client.UpsertEntityAsync(entity, TableUpdateMode.Merge);
            return new AzfExecuteResult<Azure.Response>
            {
                Result = respone
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<Azure.Response>(err);
        }
    }

    public static async Task<AzfExecuteResult<Azure.Response>> UpdateEntityAsync(string tableId, TableEntity entity)
    {
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            await client.CreateIfNotExistsAsync();
            var respone = await client.UpdateEntityAsync(entity, Azure.ETag.All);
            return new AzfExecuteResult<Azure.Response>
            {
                Result = respone
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<Azure.Response>(err);
        }
    }

    public static async Task<AzfExecuteResult<Azure.Response>> AddEntityAsync(string tableId, TableEntity entity,
        int? ttl = null)
    {
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            await client.CreateIfNotExistsAsync();
            var respone = await client.AddEntityAsync(entity);
            return new AzfExecuteResult<Azure.Response>
            {
                Result = respone
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<Azure.Response>(err);
        }
    }


    public static async Task<AzfExecuteResult<Azure.Response>> DeleteEntityAsync(string tableId, string partitionKey,
        string rowKey)
    {
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            await client.CreateIfNotExistsAsync();
            var respone = await client.DeleteEntityAsync(partitionKey, rowKey);
            return new AzfExecuteResult<Azure.Response>
            {
                Result = respone
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<Azure.Response>(err);
        }
    }

    public static async Task<AzfExecuteResult<List<TableEntity>>> GetAllEntitiesFromTableAsync(string tableId)
    {
        var countPerIteration = 100;
        var client = new TableClient(TableConnectionString, tableId);
        try
        {
            await client.CreateIfNotExistsAsync();

            var queryResultsMaxPerPage = client.QueryAsync<TableEntity>(maxPerPage: countPerIteration);

            var entityList = new List<TableEntity>();

            string token = null;
            do
            {
                await foreach (var page in queryResultsMaxPerPage.AsPages(token))
                {
                    foreach (var entity in page.Values)
                    {
                        entityList.Add(entity);
                    }

                    token = page.ContinuationToken;
                }
            } while (!string.IsNullOrEmpty(token));

            return new AzfExecuteResult<List<TableEntity>>()
            {
                Result = entityList
            };
        }
        catch (Exception err)
        {
            return ErrorHandler.ThrowTableError<List<TableEntity>>(err);
        }
    }

    #endregion
}