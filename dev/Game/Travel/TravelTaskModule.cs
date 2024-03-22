using System;
using System.Threading.Tasks;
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

public class TravelTaskModule : BaseFunctionModule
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
        var request = context.Get<AzfStartTravelRequest>();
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
    private static async Task<AzFExecuteResult<TravelTeamEntityObject>> StartTravelAsync(string playerFabId,
        string travelEventId,
        EntityKey entityKey)
    {
        var executedResult = await Profile.GetProfileEntityAsync(entityKey);
        if (executedResult.Error != null)
        {
            //TODO FIX RETURN TYPE
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(executedResult.Error.NetworkErrorCode,
                executedResult.Error.Message);
        }

        //  1. get team data, check if the team data is valid
        var profileEntity = executedResult.Result;
        if (profileEntity.Team?.TeamPlayers == null || profileEntity.Team.TeamPlayers.Count == 0)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(NetworkErrorCode.TeamDataNotFound);
        }

        // 2. check if the team is already in travel
        var teamData = profileEntity.Team;
        if (teamData.ETeamTravelStatus == ETeamTravelStatus.Traveling)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(NetworkErrorCode.TeamAlreadyInTravel);
        }

        // 3. Start the travel and update the team data
        teamData.ETeamTravelStatus = ETeamTravelStatus.Traveling;
        teamData.LastBeginTravelTime = DateTime.UtcNow; //TODO change to server time 
        profileEntity.Team = teamData;
        // write profile entity data
        var updateResult =
            await Profile.SetEntityObjectData(entityKey, EntityDataType.ProfileEntityDataKey, profileEntity);
        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(updateResult.Error.NetworkErrorCode,
                updateResult.Error.Message);
        }

        // //4.  TODO generate reward and cache 
        var rewardData = RewardHandler.GenerateUserRewardData(travelEventId, profileEntity.Team,
            teamData.LastBeginTravelTime, teamData.LastBeginTravelTime);

        // 5. TODO write reward to the user
        // var rData = await PlayerDataHandler.AssignRewardDataAsync(playerFabId, rewardData);

        return new AzFExecuteResult<TravelTeamEntityObject>()
        {
            Result = teamData
        };
    }

    private static string ChoosePathId(string travelEventId)
    {
        // todo choose map id
        return travelEventId.IsNullOrEmpty() ? "200001" : travelEventId;
    }
}