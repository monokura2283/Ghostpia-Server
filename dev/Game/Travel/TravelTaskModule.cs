using System;
using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ProfilesModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.Reward;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TravelTaskModule : BaseAzureModule
{
    #region Trigger

    [FunctionName(AFunctions.StartTravelMethod)]
    public static async Task<dynamic> StartTravelTeamTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfStartTravelRequest>();
        var entityProfile = context.CallerEntityProfile;
        var travelId = ChoosePathId(request.DevTestTravelEventId);
        var newTeamResult = await StartTravelAsync(request.ProfileId, travelId, entityProfile.Entity);

        if (newTeamResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfTravelResult>(newTeamResult.Error.NetworkErrorCode,
                newTeamResult.Error.Message);
        }

        return new AzfTravelResult()
        {
            Team = newTeamResult.Result
        };
    }

    #endregion

    /// <summary>
    ///  Start the travel for the team, also write the reward to the user
    /// </summary>
    /// <param name="playerFabId"></param>
    /// <param name="travelEventId"></param>
    /// <param name="entityKey"></param>
    /// <returns></returns>
    private static async Task<AzfExecuteResult<TravelTeamEntityObject>> StartTravelAsync(string playerFabId,
        string travelEventId,
        EntityKey entityKey)
    {
        var executedResult = await Profile.GetProfileEntityAsync(entityKey);
        if (executedResult.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(executedResult.Error.NetworkErrorCode,
                executedResult.Error.Message);
        }

        //  1. get team data, check if the team data is valid
        var profileEntity = executedResult.Result;
        var result = IfTravelTeamCanTravel(profileEntity);
        // if the data is not valid
        if (result != NetworkErrorCode.None)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(result);
        }
        
        // 3. Start the travel and update the team data
        var teamData = profileEntity.Team;
        teamData.ETeamTravelStatus = ETeamTravelStatus.Traveling;
        teamData.LastBeginTravelTime = DateTime.UtcNow; //TODO change to server time 
        profileEntity.Team = teamData;
       
       //4.  TODO generate reward and cache 
        var rewardData = RewardHandler.GenerateTravelRewardData(playerFabId, travelEventId, profileEntity.Team,
            teamData.LastBeginTravelTime, teamData.LastBeginTravelTime);
        
        // write profile entity data
        var updateResult =
            await Profile.SetEntityObjectData(entityKey, EntityDataType.ProfileTeamDataKey, profileEntity);
        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(updateResult.Error.NetworkErrorCode,
                updateResult.Error.Message);
        }
        // 5. TODO write reward to the user
        var rData = await PlayerDataHandler.SetRewardDataAsync(playerFabId, rewardData);

        return new AzfExecuteResult<TravelTeamEntityObject>()
        {
            Result = teamData
        };
    }

    private static string ChoosePathId(string travelEventId)
    {
        // todo choose map id
        return travelEventId.IsNullOrEmpty() ? "200001" : travelEventId;
    }

    #region internal checks

    /// <summary>
    ///  1. check team data is null or not
    ///  2. check if status is not traveling
    ///  3. check the team is valid to travel
    /// </summary>
    /// <param name="profileEntity"></param>
    /// <returns>if none, means can start travel</returns>
    private static NetworkErrorCode IfTravelTeamCanTravel(ProfileServerEntityData profileEntity)
    {
        if (profileEntity.Team == null || profileEntity.Team.TeamPlayers == null)
        {
            return NetworkErrorCode.TeamDataNotFound;
        }

        if (profileEntity.Team.ETeamTravelStatus == ETeamTravelStatus.Traveling)
        {
            return  NetworkErrorCode.TeamAlreadyInTravel;
        }

        if (profileEntity.Team.TeamPlayers.Count < GameConstants.TRAVEL_TEAM_TASK_MIN_SIZE)
        {
            return NetworkErrorCode.TravelTeamCountNotEnough;
        }

        return NetworkErrorCode.None;
    }

    #endregion
}