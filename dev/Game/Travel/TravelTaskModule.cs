using System;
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


    [FunctionName(AFunctions.ClaimTravelMethod)]
    public static async Task<dynamic> ClaimTravelTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfClaimTravelRequest>();
        var entityProfile = context.CallerEntityProfile;
        var executedResult = await Profile.GetProfileEntityAsync(entityProfile.Entity);
        if (executedResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGrantRewardResult>(executedResult.Error.NetworkErrorCode,
                executedResult.Error.Message);
        }

        //  1. get team data, update the team data (status)
        var profileEntity = executedResult.Result;
        var result = TryCompleteTravel(profileEntity);
        // 2. try claim rewards
        var dataKey = PlayerDataHandler.TravelRewardDataKey;
        var travelRewardData = await PlayerDataHandler.GetUserInternalDataByKeys(request.ProfileId,
            new List<string>()
            {
                dataKey
            });

        if (travelRewardData.TryGetValue(dataKey, out var rewardData))
        {
            var rData = JsonConvert.DeserializeObject<TravelRewardUserEntityDataObject>(rewardData.Value);
            var name = rData.RewardId;
            // get the last _ as the travel event id
            var travelEndTimeStamp = name.Split('_').Last();
            // convert to datetime
            var travelEndTime = DateTime.Parse(travelEndTimeStamp);

            if (ServerTimeUtc > travelEndTime && rData.ClaimStatus == ClaimStatus.Unrewarded)
            {
                // claim the reward // todo update packs
                rData.ClaimStatus = ClaimStatus.Rewarded;
                var claimResult = await PlayerDataHandler.SetRewardDataAsync(request.ProfileId, rData);
                if (claimResult.Error != null)
                {
                    return ErrorHandler.ThrowError<TravelTeamEntityObject>(claimResult.Error.NetworkErrorCode,
                        claimResult.Error.Message);
                }

                return new AzfGrantRewardResult()
                {
                    OriginReward = new BundledRewardDataObject()
                    {
                        RewardItems = rData.RewardItems,
                        CurrencyPacks = rData.CurrencyPacks
                    }
                };
            }
            else if (rData.ClaimStatus == ClaimStatus.Rewarded)
            {
                return ErrorHandler.ThrowError<AzfGrantRewardResult>(NetworkErrorCode.TravelClaimAlreadyClaimed);
            }
        }

        return new AzfGrantRewardResult();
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
        teamData.LastBeginTravelTime = ServerTimeUtc;
        teamData.CompleteTravelTime = ServerTimeUtc.AddMinutes(5); // todo replace with real travel time
        profileEntity.Team = teamData;

        //4.  TODO generate reward and cache 
        var rewardData = RewardHandler.GenerateTravelRewardData(playerFabId, travelEventId, profileEntity.Team,
            teamData.LastBeginTravelTime, teamData.CompleteTravelTime);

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
            return NetworkErrorCode.TeamAlreadyInTravel;
        }

        if (profileEntity.Team.TeamPlayers.Count < GameConstants.TRAVEL_TEAM_TASK_MIN_SIZE)
        {
            return NetworkErrorCode.TravelTeamCountNotEnough;
        }

        return NetworkErrorCode.None;
    }


    private static NetworkErrorCode TryCompleteTravel(ProfileServerEntityData profileEntity)
    {
        if (profileEntity.Team == null || profileEntity.Team.TeamPlayers == null)
        {
            return NetworkErrorCode.TeamDataNotFound;
        }

        if (profileEntity.Team.ETeamTravelStatus != ETeamTravelStatus.Traveling)
        {
            // check if the server utc time is greater than the complete time
            var hasComplete = ServerTimeUtc > profileEntity.Team.CompleteTravelTime;
            if (hasComplete)
            {
                profileEntity.Team.ETeamTravelStatus = ETeamTravelStatus.Arrived;
            }
        }

        return NetworkErrorCode.None;
    }

    #endregion
}