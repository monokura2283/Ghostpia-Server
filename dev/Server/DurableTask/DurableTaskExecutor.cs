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


    [FunctionName(ServerFunctions.StartDurableTaskMethod)]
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