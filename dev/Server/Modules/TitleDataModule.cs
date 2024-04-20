using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Server.MessageModels;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using Uholumin.Ghostmon;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace dev.Modules;

public class TitleDataModule : BaseAzureModule
{
    [FunctionName(ServerFunctions.GetTitleDataByKeyMethod)]
    public static async Task<dynamic> GetTitleDataByKeyTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<FunctionKeyRequest>();
        var dataKey = request.Key;

        var getResult = await GetTitleDataByKeyAsync(dataKey);
        if (getResult.Error != null)
        {
            return ErrorHandler.ThrowError(getResult.Error);
        }

        return getResult.Result;
    }

    [FunctionName(ServerFunctions.GetAllTitleDataMethod)]
    public static async Task<dynamic> GetAllTitleDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());

        var getResult = await GetAllTitleDataAsync();
        if (getResult.Error != null)
        {
            return ErrorHandler.ThrowError(getResult.Error);
        }

        return getResult.Result;
    }

    public static async Task<AzfExecuteResult<FunctionTitleDataByKeyResult>> GetTitleDataByKeyAsync(string key)
    {
        var keysToLoad = new List<string> { key };
        var request = new GetTitleDataRequest
        {
            Keys = keysToLoad
        };
        var titleResult = await PFabServerApi.GetTitleDataAsync(request);
        if (titleResult.Error != null)
        {
            return ErrorHandler.ThrowError<FunctionTitleDataByKeyResult>(titleResult.Error);
        }

        var data = titleResult.Result.Data;
        if (!data.ContainsKey(key))
        {
            return ErrorHandler.TitleDataNotFound<FunctionTitleDataByKeyResult>();
        }

        var titleKey = key;
        var titleRawData = data[key];

        return new AzfExecuteResult<FunctionTitleDataByKeyResult>()
        {
            Result = new FunctionTitleDataByKeyResult
            {
                Key = titleKey,
                RawData = titleRawData
            }
        };
    }

    public static async Task<AzfExecuteResult<FunctionGetAllTitleDataResult>> GetAllTitleDataAsync()
    {
        var request = new GetTitleDataRequest();
        var titleResult = await PFabServerApi.GetTitleDataAsync(request);
        if (titleResult.Error != null)
        {
            return ErrorHandler.ThrowError<FunctionGetAllTitleDataResult>(titleResult.Error);
        }

        var data = titleResult.Result.Data;

        return new AzfExecuteResult<FunctionGetAllTitleDataResult>
        {
            Result = new FunctionGetAllTitleDataResult
            {
                Data = data
            }
        };
    }


    public static async Task<AzfExecuteResult<T>> GetInternalTitleDataAsObjectAsync<T>(string titleKey) where T : class
    {
        var result = await GetRawInternalTitleDataAsync(titleKey);
        if (result.Error != null)
        {
            return ErrorHandler.ThrowError<T>(result.Error);
        }

        var rawData = result.Result;
        if (string.IsNullOrEmpty(rawData))
        {
            return new AzfExecuteResult<T>
            {
                Result = null
            };
        }

        return new AzfExecuteResult<T>
        {
            Result = JsonConvert.DeserializeObject<T>(rawData)
        };
    }


    public static async Task<AzfExecuteResult<SetTitleDataResult>> SaveInternalTitleDataAsync(string dataKey,
        string dataValue)
    {
        var playerData = new Dictionary<string, string>();
        playerData[dataKey] = dataValue;

        var updateDataRequest = new SetTitleDataRequest
        {
            Key = dataKey,
            Value = dataValue
        };

        var updateResult = await PFabServerApi.SetTitleInternalDataAsync(updateDataRequest);
        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<SetTitleDataResult>(updateResult.Error);
        }

        return new AzfExecuteResult<SetTitleDataResult>
        {
            Result = updateResult.Result
        };
    }
}