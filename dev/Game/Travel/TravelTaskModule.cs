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
        // var travelId = ChoosePathId(request.DevTestTravelEventId);

        var newTeamResult = await StartTravelAsync(request.ProfileId, entityProfile.Entity, log);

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

        log.LogInformation($"Get Profile {entityProfile.Entity.Id}");
        // get team data
        var executedResult = await Profile.GetProfileEntityAsync(entityProfile.Entity);
        if (executedResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGrantRewardResult>(executedResult.Error.NetworkErrorCode,
                executedResult.Error.Message);
        }

        //  1. get team data, update the team data (status)
        var profileEntity = executedResult.Result;
        // 2. try claim rewards
        var dataKey = PlayerDataHandler.TravelRewardDataKey;
        var travelRewardData = await PlayerDataHandler.GetUserInternalDataByKeys(request.ProfileId,
            new List<string>()
            {
                dataKey
            });
        log.LogInformation($"Get title reward data: {travelRewardData.Count}");
        if (travelRewardData.TryGetValue(dataKey, out var rewardData))
        {
            var rData = JsonConvert.DeserializeObject<TravelRewardUserEntityDataObject>(rewardData.Value);
            var name = rData.RewardId;
            // get the last _ as the travel event id
            var travelEndTimeStamp = name.Split('_').Last();
            // convert to datetime
            var travelEndTime = DateTime.Parse(travelEndTimeStamp);
            var isWaitToReward = ServerTimeUtc > travelEndTime && rData.ClaimStatus == ClaimStatus.Unrewarded;
            log.LogInformation($" reward data is WaitToClaim: {isWaitToReward}");

            if (isWaitToReward)
            {
                // set team status to none
                if (profileEntity.Team.ETeamTravelStatus != ETeamTravelStatus.None)
                {
                    profileEntity.Team.ETeamTravelStatus = ETeamTravelStatus.None;
                    await TravelTeamModule.SetTeamDataAsync(entityProfile.Entity, profileEntity.Team);
                }

                // claim the reward 
                rData.ClaimStatus = ClaimStatus.Rewarded;
                var claimResult = await PlayerDataHandler.CacheTravelRewardDataAsync(request.ProfileId, rData);
                if (claimResult.Error != null)
                {
                    return ErrorHandler.ThrowError<AzfGrantRewardResult>(claimResult.Error.NetworkErrorCode,
                        claimResult.Error.Message);
                }

                // grant reward to player   update packs
                var toClaimRewardBundle = new BundledRewardDataObject()
                {
                    RewardItems = rData.RewardItems,
                    CurrencyPacks = rData.CurrencyPacks
                };
                log.LogInformation(
                    $" grant reward to player{rData.RewardId} | {toClaimRewardBundle.RewardItems.Count}");

                var claimReward = await RewardHandler.GrantRewardToProfileAsync(toClaimRewardBundle, request.ProfileId,
                    entityProfile.Entity, log);

                if (claimResult.Error != null)
                {
                    return ErrorHandler.ThrowError<AzfGrantRewardResult>(claimResult.Error);
                }

                log.LogInformation(claimReward.Result.OriginReward.RewardItems.Count.ToString());

                // return the reward
                return new AzfGrantRewardResult()
                {
                    OriginReward = toClaimRewardBundle
                };
            }
            else if (rData.ClaimStatus == ClaimStatus.Rewarded)
            {
                return ErrorHandler.ThrowError<AzfGrantRewardResult>(NetworkErrorCode.TravelClaimAlreadyClaimed);
            }
        }
        else
        {
            // if no cached reward data and team is arrived, set team status to none
            if (profileEntity.Team.ETeamTravelStatus == ETeamTravelStatus.Arrived)
            {
                profileEntity.Team.ETeamTravelStatus = ETeamTravelStatus.None;
                await TravelTeamModule.SetTeamDataAsync(entityProfile.Entity, profileEntity.Team);
            }
        }

        return new AzfGrantRewardResult();
    }

    #endregion

    /// <summary>
    ///  Start the travel for the team, also write the reward to the user
    /// </summary>
    /// <param name="playerFabId"></param>
    /// <param name="entityKey"></param>
    /// <returns></returns>
    private static async Task<AzfExecuteResult<TravelTeamEntityObject>> StartTravelAsync(string playerFabId,
        EntityKey entityKey, ILogger log)
    {
        var executedResult = await Profile.GetProfileEntityAsync(entityKey);
        if (executedResult.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(executedResult.Error.NetworkErrorCode,
                executedResult.Error.Message);
        }

        //  1. get team data
        var profileEntity = executedResult.Result;
        // 2. check if the team can travel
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
        teamData.CompleteTravelTime = ServerTimeUtc.AddMinutes(3); // todo replace with real travel time
        profileEntity.Team = teamData;
        // get travel route data
        var routeData = GetTravelRouteData(profileEntity.Team);
        log.LogInformation($"Start generate reward for {playerFabId}");

        //4. generate reward and cache 
        var rewardData = RewardHandler.GenerateTravelRewardData(playerFabId, routeData.DestinationId,
            profileEntity.Team,
            teamData.LastBeginTravelTime, teamData.CompleteTravelTime, log);
        log.LogInformation($"reward data item count {rewardData.RewardItems.Count}");

        // write profile entity data - update status
        var updateResult =
            await Profile.SetEntityObjectData(entityKey, EntityDataType.ProfileTeamDataKey, profileEntity);
        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(updateResult.Error.NetworkErrorCode,
                updateResult.Error.Message);
        }

        // 5.  write cache reward to player data
        await PlayerDataHandler.CacheTravelRewardDataAsync(playerFabId, rewardData);

        // prepare postcards data
        var takePhotoTimeSlots = new Dictionary<string, DateTime>();

        #region simulation take photo time slots

        int tableId = 100001;
        for (int i = 0; i < 5; i++)
        {
            takePhotoTimeSlots[tableId.ToString()] = ServerTimeUtc.AddSeconds(30 * (i + 1));
            tableId++;
        }

        #endregion

        // 6. generate postcards
        var postcards =
            await PostcardHandler.GenerateTravelPostcardData(playerFabId, takePhotoTimeSlots, profileEntity.Team);

        if (postcards.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(postcards.Error.NetworkErrorCode,
                postcards.Error.Message);
        }

        return new AzfExecuteResult<TravelTeamEntityObject>()
        {
            Result = teamData
        };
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

        if (profileEntity.Team.ETeamTravelStatus == ETeamTravelStatus.Arrived)
        {
            return NetworkErrorCode.TeamAlreadyArrived;
        }

        if (profileEntity.Team.ETeamTravelStatus == ETeamTravelStatus.Traveling)
        {
            return NetworkErrorCode.TeamAlreadyInTravel;
        }

        if (profileEntity.Team.TeamPlayers.Count < GameConstants.TRAVEL_TEAM_TASK_MIN_SIZE)
        {
            return NetworkErrorCode.TravelTeamCountNotEnough;
        }

        if (profileEntity.Team.TeamPlayers.Count > GameConstants.TRAVEL_TEAM_MAX_SIZE)
        {
            return NetworkErrorCode.TeamMemberOutOfMax;
        }

        return NetworkErrorCode.None;
    }


    /// <summary>
    ///  Get the travel route data
    ///  todo get travel route data
    /// </summary>
    /// <param name="teamData"></param>
    /// <returns></returns>
    private static TravelRouteData GetTravelRouteData(TravelTeamEntityObject teamData)
    {
        return new TravelRouteData()
        {
            DestinationId = ConfigHandler.Tables.TbTravelReward.DataList[1].RewardId
        };
    }

    #endregion
}

public class TravelRouteData
{
    public string DestinationId { get; set; }
}