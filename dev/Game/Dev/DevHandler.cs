using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Dev;

public class DevHandler
{
    #region dev triggers

    [FunctionName(AFunctions.GetCachedDataMethod)]
    public static async Task<dynamic> GetCachesDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfPlayerCachesDataRequest>();
        var entityProfile = context.CallerEntityProfile;
        var playerDataKey = string.Empty;
        switch (request.Key)
        {
            case ECachedDataKey.TravelDataInfo:
                playerDataKey = PlayerDataConstants.DevLogTravelTeamDataKey;
                break;
            case ECachedDataKey.RouteDataInfo:
                playerDataKey = PlayerDataConstants.DevLogTravelRouteDataKey;
                break;
        }

        var cachedData = string.Empty;
        
        if (!playerDataKey.IsNullOrEmpty())
        {
            var res = await PlayerDataHandler.GetUserInternalDataByKeys(request.ProfileId, new List<string>()
            {
                playerDataKey
            });

            if (res.TryGetValue(playerDataKey, out var value))
            {
                cachedData = value.Value;
            }
        }

        return new AzfGetCachesResult()
        {
            JsonContent = cachedData
        };
    }


    [FunctionName(AFunctions.GmGrantPetMethod)]
    public static async Task<dynamic> SetPetDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfGmSetPetDataRequest>();
        var entityProfile = context.CallerEntityProfile;
        if (request.PetEntityObjects == null)
        {
            return ErrorHandler.ThrowError<GameNetworkError>(NetworkErrorCode.InValidRequestData);
        }

        var serverEntities = request.PetEntityObjects.ConvertAll(a => a.ToServerEntity());
        var petEntityData = new PetPlayerDataInfo()
        {
            Pets = serverEntities
        };

        await FakeSetPetDataAsync(entityProfile.Entity, petEntityData);
        return new AzfEmptyResult();
    }


    [FunctionName(AFunctions.GmResetTravelTeamMethod)]
    public static async Task<dynamic> ResetTeamDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfGmSetPetDataRequest>();
        var entityProfile = context.CallerEntityProfile;

        // var executedResult = await Profile.GetProfileEntityAsync(entityProfile.Entity);
        // if (executedResult.Error != null)
        // {
        //     return ErrorHandler.ThrowError<AzfEmptyResult>(executedResult.Error.NetworkErrorCode,
        //         executedResult.Error.Message);
        // }
        //
        // executedResult.Result.Team.ETeamTravelStatus = ETeamTravelStatus.None;
        //
        // var updateResult =
        //     await Profile.SetEntityObjectData(entityProfile.Entity, EntityDataType.ProfileTeamDataKey,
        //         executedResult.Result);
        // if (updateResult.Error != null)
        // {
        //     return ErrorHandler.ThrowError<TravelTeamEntityObject>(updateResult.Error.NetworkErrorCode,
        //         updateResult.Error.Message);
        // }

        return new AzfEmptyResult();
    }

    #endregion

    public static async Task<AzfExecuteResult<PlayFabResult<SetObjectsResponse>>> FakeSetPetDataAsync(
        PlayFab.ProfilesModels.EntityKey entityKey, PetPlayerDataInfo dataInfoObject)
    {
        // var executeRes = await Profile.SetEntityObjectData(entityKey, EntityDataType.PetEntityDataKey,
        //     dataObject);
        // return executeRes;
        return new AzfExecuteResult<PlayFabResult<SetObjectsResponse>>();
    }

    #region simple debugger log

    public static async Task<dynamic> UpdateDebuggerLog(string playFabId, EContent content, string logContent)
    {
        var executeRes = await PlayerDataHandler.UpdateUserInternalDataAsync(playFabId,
            new Dictionary<string, string>()
            {
                { $"LOG-{content}", $"{logContent}" }
            });
        return executeRes;
    }

    public enum EContent
    {
        NextPostcardClaimTime,
    }

    #endregion
}