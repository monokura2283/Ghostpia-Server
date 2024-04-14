using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Entity;
using dev.Entity.Reward;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PlayerDataHandler : BaseAzureModule
{
    public const string TravelRewardDataKey = "TravelRewardData";
    public const string HouseDataKey = "HouseData";
    public const string ProfileNotificationUpdate = "CBSNotificationUpdate";

    [FunctionName(AFunctions.UpdatePlayerDataMethod)]
    public static async Task<dynamic> UpdateUserDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfBaseRequest>();

        var data = new Dictionary<string, string>()
        {
            {"Father", "Fred"},
            {"Mother", "Alice"},
            {"Sister", "Lucy"},
            {"Brother", "Doug"}
        };

        var updateResult = await UpdateUserReadonlyDataAsync(request.ProfileId, data, UserDataPermission.Public);

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(updateResult.Error.NetworkErrorCode,
                                                                 updateResult.Error.Message);
        }

        return updateResult;
    }


    #region single getter

    /// <summary>
    ///  get user internal data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="key"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<TResult>> GetUserInternalDataByKey<TResult>(
        string playFabId, string key) where TResult : class
    {
        var request = new GetUserDataRequest()
        {
            PlayFabId = playFabId,
            Keys = new List<string>() {key}
        };

        var result = await PFabServerApi.GetUserInternalDataAsync(request);

        if (result.Error != null)
        {
            return new  AzfExecuteResult<TResult>()
            {
                Error = GameNetworkError.FromPlayFab(result.Error)
            };
        }

        if (result.Result.Data == null || !result.Result.Data.ContainsKey(key))
        {
             return ErrorHandler.TitleDataNotFound<TResult>();
        }
        
        return new AzfExecuteResult<TResult>()
        {
            Result = JsonConvert.DeserializeObject<TResult>( result.Result.Data[key].Value)
        };
    }

    #endregion


    #region getters

    /// <summary>
    ///  get from user data 
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="keys"></param>
    /// <returns></returns>
    public static async Task<Dictionary<string, PlayFab.ServerModels.UserDataRecord>> GetUserDataByKeys(
        string playFabId, List<string> keys)
    {
        var request = new GetUserDataRequest()
        {
            PlayFabId = playFabId,
            Keys = keys
        };

        var result = await PFabServerApi.GetUserDataAsync(request);

        if (result.Error != null)
        {
            //throw new Exception($"An error occured while add new user data: {result.Error.GenerateErrorReport()}");
            return new Dictionary<string, PlayFab.ServerModels.UserDataRecord>() { };
        }

        return result.Result.Data;
    }


    /// <summary>
    /// get from user readonly data
    /// </summary>
    public static async Task<Dictionary<string, UserDataRecord>> GetUserReadonlyDataByKeys(
        string playFabId, List<string> keys)
    {
        var request = new GetUserDataRequest()
        {
            PlayFabId = playFabId,
            Keys = keys
        };

        var result = await PFabServerApi.GetUserReadOnlyDataAsync(request);

        if (result.Error != null)
        {
            //throw new Exception($"An error occured while add new user data: {result.Error.GenerateErrorReport()}");
            return new Dictionary<string, PlayFab.ServerModels.UserDataRecord>() { };
        }

        return result.Result.Data;
    }

    /// <summary>
    ///  get user internal data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="keys"></param>
    /// <returns></returns>
    public static async Task<Dictionary<string, UserDataRecord>> GetUserInternalDataByKeys(
        string playFabId, List<string> keys)
    {
        var request = new GetUserDataRequest()
        {
            PlayFabId = playFabId,
            Keys = keys
        };

        var result = await PFabServerApi.GetUserInternalDataAsync(request);

        if (result.Error != null)
        {
            //throw new Exception($"An error occured while add new user data: {result.Error.GenerateErrorReport()}");
            return new Dictionary<string, PlayFab.ServerModels.UserDataRecord>() { };
        }

        return result.Result.Data;
    }

    #endregion

    #region cache

    /// <summary>
    ///  Update User Reward Data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="dataObject"></param>
    /// <param name="permission"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<UpdateUserDataResult>> CacheTravelRewardDataAsync(string playFabId,
        TravelRewardUserEntityDataObject dataObject,
        UserDataPermission permission = UserDataPermission.Public)
    {
        var taskResult = await PFabServerApi.UpdateUserInternalDataAsync(new UpdateUserInternalDataRequest()
        {
            PlayFabId = playFabId,
            Data = new Dictionary<string, string>()
            {
                {TravelRewardDataKey, JsonConvert.SerializeObject(dataObject)}
            },
        });

        return taskResult.Error != null
            ? ErrorHandler.ThrowError<UpdateUserDataResult>(taskResult.Error)
            : new AzfExecuteResult<UpdateUserDataResult>()
            {
                Result = taskResult.Result
            };
    }


    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetHouseDataAsync(string playFabId,
        HouseServerEntity data,
        UserDataPermission permission = UserDataPermission.Public)
    {
        var taskResult = await PFabServerApi.UpdateUserReadOnlyDataAsync(new UpdateUserDataRequest()
        {
            PlayFabId = playFabId,
            Data = new Dictionary<string, string>()
            {
                {HouseDataKey, JsonConvert.SerializeObject(data)}
            },
            Permission = permission
        });

        return taskResult.Error != null
            ? ErrorHandler.ThrowError<UpdateUserDataResult>(taskResult.Error)
            : new AzfExecuteResult<UpdateUserDataResult>()
            {
                Result = taskResult.Result
            };
    }

    #endregion

    #region setters

    private static async Task<AzfExecuteResult<UpdateUserDataResult>> UpdateUserDataAsync(string playFabId,
        Dictionary<string, string> data,
        UserDataPermission permission)
    {
        var updateResult = await PFabServerApi.UpdateUserDataAsync(new UpdateUserDataRequest()
        {
            PlayFabId = playFabId,
            Data = data,
            Permission = permission
        });

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(updateResult.Error);
        }

        return new AzfExecuteResult<UpdateUserDataResult>()
        {
            Result = updateResult.Result
        };
    }


    private static async Task<AzfExecuteResult<UpdateUserDataResult>> UpdateUserReadonlyDataAsync(string playFabId,
        Dictionary<string, string> data,
        UserDataPermission permission)
    {
        var updateResult = await PFabServerApi.UpdateUserReadOnlyDataAsync(new UpdateUserDataRequest()
        {
            PlayFabId = playFabId,
            Data = data,
            Permission = permission
        });

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(updateResult.Error);
        }

        return new AzfExecuteResult<UpdateUserDataResult>()
        {
            Result = updateResult.Result
        };
    }

    public static async Task<AzfExecuteResult<UpdateUserDataResult>> UpdateUserInternalDataAsync(string playFabId,
        Dictionary<string, object> dataObjects)
    {
        var dataDict = dataObjects.ToDictionary(obj => obj.Key, obj => JsonConvert.SerializeObject(obj.Value));
        return await UpdateUserInternalDataAsync(playFabId, dataDict);
    }

    public static async Task<AzfExecuteResult<UpdateUserDataResult>> UpdateUserInternalDataAsync(string playFabId,
        Dictionary<string, string> data)
    {
        var updateResult = await PFabServerApi.UpdateUserInternalDataAsync(new UpdateUserInternalDataRequest()
        {
            PlayFabId = playFabId,
            Data = data,
        });

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(updateResult.Error);
        }

        return new AzfExecuteResult<UpdateUserDataResult>()
        {
            Result = updateResult.Result
        };
    }

    #endregion
}