using System.Collections.Generic;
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

public class PlayerDataHandler : BaseFunctionModule
{
    public const string TravelRewardDataKey = "TravelRewardData";
    public const string HouseDataKey = "HouseData";


    [FunctionName(AFunctions.UpdatePlayerDataMethod)]
    public static async Task<dynamic> UpdateUserDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.Get<AzfuncRequest>();

        var data = new Dictionary<string, string>()
        {
            { "Father", "Fred" },
            { "Mother", "Alice" },
            { "Sister", "Lucy" },
            { "Brother", "Doug" }
        };

        var updateResult = await UpdateUserDataAsync(request.ProfileId, data, UserDataPermission.Public);

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(updateResult.Error.NetworkErrorCode,
                updateResult.Error.Message);
        }

        return updateResult;
    }


    #region updates

    /// <summary>
    ///  Update User Reward Data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="data"></param>
    /// <param name="permission"></param>
    /// <returns></returns>
    public static async Task<AzFExecuteResult<UpdateUserDataResult>> AssignRewardDataAsync(string playFabId,
        RewardUserEntityData data,
        UserDataPermission permission = UserDataPermission.Public)
    {
        var taskResult = await PFabServerApi.UpdateUserReadOnlyDataAsync(new UpdateUserDataRequest()
        {
            PlayFabId = playFabId,
            Data = new Dictionary<string, string>()
            {
                { TravelRewardDataKey, JsonConvert.SerializeObject(data) }
            },
            Permission = permission
        });

        return taskResult.Error != null
            ? ErrorHandler.ThrowError<UpdateUserDataResult>(taskResult.Error)
            : new AzFExecuteResult<UpdateUserDataResult>()
            {
                Result = taskResult.Result
            };
    }

    public static async Task<AzFExecuteResult<UpdateUserDataResult>> AssignHouseDataAsync(string playFabId,
        HouseServerEntity data,
        UserDataPermission permission = UserDataPermission.Public)
    {
        var taskResult = await PFabServerApi.UpdateUserReadOnlyDataAsync(new UpdateUserDataRequest()
        {
            PlayFabId = playFabId,
            Data = new Dictionary<string, string>()
            {
                { HouseDataKey, JsonConvert.SerializeObject(data) }
            },
            Permission = permission
        });

        return taskResult.Error != null
            ? ErrorHandler.ThrowError<UpdateUserDataResult>(taskResult.Error)
            : new AzFExecuteResult<UpdateUserDataResult>()
            {
                Result = taskResult.Result
            };
    }

    #endregion

    #region helpers

    private static async Task<AzFExecuteResult<UpdateUserDataResult>> UpdateUserDataAsync(string playFabId,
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

        return new AzFExecuteResult<UpdateUserDataResult>()
        {
            Result = updateResult.Result
        };
    }

    #endregion

   
}