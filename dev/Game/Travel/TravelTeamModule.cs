using System;
using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TravelTeamModule : BaseFunctionModule
{
    #region trigger

    [FunctionName(AFunctions.GetTravelTeamDataMethod)]
    public static async Task<dynamic> GetTeamDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.Get<AzfuncRequest>();
        var entityProfile = context.CallerEntityProfile;

        var executeResult = await GetTeamClientDataAsync(entityProfile.Entity);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        var result = new AzfGetTravelTeamResult()
        {
            ProfileId = request.ProfileId,
            TravelTeam = executeResult.Result
        };

        return result;
    }

    [FunctionName(AFunctions.UpdateTravelTeamDataMethod)]
    public static async Task<dynamic> UpdateTravelDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.Get<AzfUpdateTeamDataRequest>();
        var entityProfile = context.CallerEntityProfile;
        // if not valid request
        if (!CheckTeamDataRequest(request))
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(NetworkErrorCode.RequestDataInValid);
        }

        // get user profile data
        var profileEntityData =
            await Profile.GetProfileEntityData<ProfileServerEntityData>(entityProfile.Entity,
                EntityDataType.ProfileEntityDataKey);

        if (profileEntityData.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(profileEntityData.Error.NetworkErrorCode,
                profileEntityData.Error.Message);
        }

        // create team new data
        profileEntityData.Result ??= new ProfileServerEntityData();
        profileEntityData.Result.Team ??= new TravelTeamEntityObject();
        profileEntityData.Result.Team.TeamPlayers = request.TeamPlayers;
        // write data
        var result = await Profile.SetEntityObjectData(entityProfile.Entity,
            EntityDataType.ProfileEntityDataKey, profileEntityData.Result);

        if (result.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(result.Error.NetworkErrorCode,
                result.Error.Message);
        }

        return result;
    }

    /// <summary>
    ///  todo  - add more conditions
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    private static bool CheckTeamDataRequest(AzfUpdateTeamDataRequest request)
    {
        if (request == null) return false;
        if (request.TeamPlayers.Count > 4) return false;
        return true;
    }

    #endregion

    public static async Task<AzFExecuteResult<TravelTeamEntityObject>> GetTeamClientDataAsync(
        PlayFab.ProfilesModels.EntityKey entityKey)
    {
        var profileEntityData =
            await Profile.GetProfileEntityData<ProfileServerEntityData>(entityKey,
                EntityDataType.ProfileEntityDataKey);
        if (profileEntityData.Error != null)
        {
            return ErrorHandler.ThrowError<HouseEntity>(profileEntityData.Error.NetworkErrorCode,
                profileEntityData.Error.Message);
        }

        var teamData = profileEntityData.Result?.Team ?? new TravelTeamEntityObject();

        return new AzFExecuteResult<TravelTeamEntityObject>()
        {
            Result = teamData
        };
    }
    
    
    // get team entity data
}