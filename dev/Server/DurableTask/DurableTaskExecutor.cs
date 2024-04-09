using System;
using System.Threading;
using System.Threading.Tasks;
using Azure.Data.Tables;
using dev.Modules;
using dev.Server.MessageModels;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.AuthenticationModels;
using PlayFab.CloudScriptModels;
using Uholumin.Ghostmon;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace dev.Server.DurableTask;

public class DurableTaskExecutor : BaseAzureModule
{
    private const string DurableTaskTableId = "GhostpiaDurableTasks";
    private const string RowKey = "RowKey";
    private const string PartitionKey = "PartitionKey";
    private const string TaskInstanceKey = "TaskInstance";
    private const string ExecuteDateKey = "ExecuteDate";
    private const string PartKeyValue = "EV";

    #region triggers

    // [FunctionName(ServerFunctions.StartDurableTaskMethod)]
    public static async Task<dynamic> StartDurableTaskTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post")]
        HttpRequest req, [DurableClient] IDurableOrchestrationClient starter, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<FunctionDurableTaskRequest>();

        var startResult = await StartDurableTaskAsync(request, starter);
        if (startResult.Error != null)
        {
            return ErrorHandler.ThrowError(startResult.Error);
        }

        return startResult.Result;
    }

    // [FunctionName(ServerFunctions.DurableTaskEndMethod)]
    public static async Task<string> DurableTaskEnd([ActivityTrigger] string requestBody, ILogger log)
    {
        var request = JsonConvert.DeserializeObject<FunctionDurableTaskRequest>(requestBody);
        log.LogInformation("DurableTaskEnd");
        var functionRequest = request.FunctionRequest;
        var functionName = request.FunctionName;
        var eventId = request.EventId;

        // remove task from table
        var removeResult = await CosmosTable.DeleteEntityAsync(DurableTaskTableId, eventId, string.Empty);

        // execute function
        PlayFabSettings.staticSettings.TitleId = TitleId;
        PlayFabSettings.staticSettings.DeveloperSecretKey = SecretKey;
        var entityTokenResult = await PlayFabAuthenticationAPI.GetEntityTokenAsync(new GetEntityTokenRequest());
        var entityToken = entityTokenResult.Result.EntityToken;
        var entity = entityTokenResult.Result.Entity;

        var executeRequest = new ExecuteFunctionRequest
        {
            FunctionName = functionName,
            FunctionParameter = functionRequest,
            Entity = new PlayFab.CloudScriptModels.EntityKey
            {
                Id = entity.Id,
                Type = entity.Type
            }
        };
        await PlayFabCloudScriptAPI.ExecuteFunctionAsync(executeRequest);

        return string.Empty;
    }

    // [FunctionName(ServerFunctions.DurableContextProcessMethod)]
    public static async Task DurableContextProcess([OrchestrationTrigger] IDurableOrchestrationContext context)
    {
        var requestContent = context.GetInput<string>();
        var request = JsonConvert.DeserializeObject<FunctionDurableTaskRequest>(requestContent);
        var delay = request.Delay;
        var rawData = request.FunctionRequest;
        var waitAWhile = context.CurrentUtcDateTime.Add(TimeSpan.FromSeconds(delay));
        await context.CreateTimer(waitAWhile, CancellationToken.None);
        await context.CallActivityAsync(ServerFunctions.DurableTaskEndMethod, requestContent);
    }

    #endregion


    public static async Task<AzfExecuteResult<FunctionStartDurableTaskResult>> StartDurableTaskAsync(
        FunctionDurableTaskRequest request, IDurableOrchestrationClient starter)
    {
        if (!request.IsValid())
        {
            return ErrorHandler.InvalidRequest<FunctionStartDurableTaskResult>();
        }

        var delay = request.Delay;
        var eventId = request.EventId;


        // check is task is running
        var getEntityResult =
            await CosmosTable.GetEntityAsync(DurableTaskTableId, PartKeyValue, eventId, GetTaskEntityKeys());
        var taskEntity = getEntityResult.Result;
        if (taskEntity != null)
        {
            return ErrorHandler.TaskAlreadyRunning<FunctionStartDurableTaskResult>();
        }

        // run task
        var taskId = await starter.StartNewAsync(ServerFunctions.DurableContextProcessMethod, null, request);
        var executeDate = ServerTimeUtc.AddSeconds(delay);

        // write task to table
        var entity = new TableEntity
        {
            PartitionKey = PartKeyValue,
            RowKey = eventId,
            [TaskInstanceKey] = taskId,
            [ExecuteDateKey] = executeDate
        };

        var upsertResult = await CosmosTable.UpsertEntityAsync(DurableTaskTableId, entity);
        if (upsertResult.Error != null)
        {
            return ErrorHandler.ThrowError<FunctionStartDurableTaskResult>(upsertResult.Error);
        }

        return new AzfExecuteResult<FunctionStartDurableTaskResult>()
        {
            Result = new FunctionStartDurableTaskResult
            {
                DurableTaskInstanceId = taskId,
                ExecuteDate = executeDate,
                EventId = eventId
            }
        };
    }

    private static string[] GetTaskEntityKeys()
    {
        return new[]
        {
            RowKey,
            PartitionKey,
            TaskInstanceKey,
            ExecuteDateKey
        };
    }
}