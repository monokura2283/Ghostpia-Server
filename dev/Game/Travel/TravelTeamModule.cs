using System;
using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TravelTeamModule : BaseAzureModule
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
        var request = context.GetRequest<AzfProfileIdRequest>();
        var entityProfile = context.CallerEntityProfile;
        var executedResult = await GetTeamDataAsync(entityProfile.Entity);
        if (executedResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(executedResult.Error.NetworkErrorCode,
                executedResult.Error.Message);
        }

        var result = new AzfGetTravelTeamResult()
        {
            ProfileId = request.ProfileId,
            TravelTeam = executedResult.Result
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
        var request = context.GetRequest<AzfUpdateTeamDataRequest>();
        var entityProfile = context.CallerEntityProfile;

        // if not valid request
        if (!CheckTeamDataRequest(request))
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(NetworkErrorCode.InValidRequestData);
        }

        #region team data object

        // team data
        var teamData = await GetTeamDataAsync(entityProfile.Entity);

        if (teamData.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(teamData.Error.NetworkErrorCode,
                teamData.Error.Message);
        }

        #endregion

        // write data
        teamData.Result.TeamPlayers = request.TeamPlayers;

        var result = await SetTeamDataAsync(entityProfile.Entity, teamData.Result);

        if (result.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(result.Error.NetworkErrorCode,
                result.Error.Message);
        }

        return new AzfGetTravelTeamResult()
        {
            ProfileId = request.ProfileId,
            TravelTeam = teamData.Result
        };
    }

    #endregion

    #region entity data

    /// <summary>
    ///  get team entity data
    /// </summary>
    /// <param name="entityKey"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<TravelTeamEntityObject>> GetTeamDataAsync(
        PlayFab.ProfilesModels.EntityKey entityKey)
    {
        var profileEntityData =
            await Profile.GetProfileEntityData<ProfileServerEntityData>(entityKey,
                EntityDataType.ProfileTeamDataKey);
        if (profileEntityData.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(profileEntityData.Error.NetworkErrorCode,
                profileEntityData.Error.Message);
        }

        // update team status by utc time
        var teamResult = profileEntityData.Result?.Team ?? new TravelTeamEntityObject();
        if (teamResult.ETeamTravelStatus == ETeamTravelStatus.Traveling)
        {
            if (ServerTimeUtc > teamResult.CompleteTravelTime)
            {
                teamResult.ETeamTravelStatus = ETeamTravelStatus.Arrived;
                await SetTeamDataAsync(entityKey, teamResult);
            }
        }


        return new AzfExecuteResult<TravelTeamEntityObject>()
        {
            Result = teamResult
        };
    }


    /// <summary>
    ///  set team entity data
    /// </summary>
    /// <param name="entityKey"></param>
    /// <param name="teamData"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<PlayFabResult<SetObjectsResponse>>> SetTeamDataAsync(
        PlayFab.ProfilesModels.EntityKey entityKey, TravelTeamEntityObject teamData)
    {
        return await Profile.SetEntityObjectData(entityKey,
            EntityDataType.ProfileTeamDataKey, ProfileServerEntityData.Build(teamData));
    }

    #endregion

    /// <summary>
    ///  todo  - add more conditions
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    private static bool CheckTeamDataRequest(AzfUpdateTeamDataRequest request)
    {
        // of the team player list is null
        if (request?.TeamPlayers == null) return false;
        // if the team member is greater than the max size
        if (request.TeamPlayers.Count > GameConstants.TRAVEL_TEAM_MAX_SIZE) return false;

        // todo check travel items 

        return true;
    }
}