using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Entity;
using dev.Entity.Reward;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ProfilesModels;
using Uholumin.Ghostmon.Map;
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

        log.LogInformation($"Start Travel : {entityProfile.Entity.Id}");

        var newTeamResult = await StartTravelAsync(request.ProfileId, true, log);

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


    [FunctionName("NewTravel")]
    public static async Task<dynamic> NewTravelTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfProfileIdRequest>();

        // write pets to team
        await TravelTeamModule.SetTeamPlayerDataAsync(request.ProfileId, new TravelTeamEntityObject()
        {
            TeamPlayers = new List<TravelPlayerEntityObject>()
            {
                new()
                {
                    PetGameId = ProfileNameHelper.GenerateNewGuid(),
                    PetDataTableId = "100001",
                    TeamSlotIndex = 0
                },
                new()
                {
                    PetGameId = ProfileNameHelper.GenerateNewGuid(),
                    PetDataTableId = "100002",
                    TeamSlotIndex = 1
                },
                new()
                {
                    PetGameId = ProfileNameHelper.GenerateNewGuid(),
                    PetDataTableId = "100003",
                    TeamSlotIndex = 2
                },
            }
        });

        log.LogDebug($"[{request.ProfileId}] Ready To Execute Travel Task - Use Real Route");
        var newTeamResult = await StartTravelAsync(request.ProfileId, true, log);
       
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


    /// <summary>
    ///  Start the travel for the team, also write the reward to the user
    /// </summary>
    /// <param name="playerFabId"></param>
    /// <param name="isUseRealRoute"></param>
    /// <returns></returns>
    private static async Task<AzfExecuteResult<TravelTeamEntityObject>> StartTravelAsync(string playerFabId,
        bool isUseRealRoute,
        ILogger log)
    {
        var executedResult = await TravelTeamModule.GetProfileTeamDataInfoAsync(playerFabId);

        if (executedResult.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(executedResult.Error);
        }

        log?.LogInformation($"Start Travel for {playerFabId}");
        //  1. get team data
        var profileTeam = executedResult.Result;
        // 2. check if the team can travel
        var result = IfTravelTeamCanTravel(profileTeam);
        log?.LogInformation($"Check Travel Team Can Travel: {result}");
        // if the data is not valid
        if (result != NetworkErrorCode.None)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(result);
        }

        // 3. Start the travel and update the team data
        var teamData = profileTeam.Team;
        TravelRouteData travelRouteData = null;
        log?.LogInformation($"Start generate travel route for {playerFabId}");
        // get travel route data
        if (isUseRealRoute)
        {
            var mapData = MapLoader.GetTravelMap();
            travelRouteData = TravelUtil.GenerateTravelRoute(mapData, teamData, ServerTimeUtc, log);
            // print route data
            log?.LogInformation($"Route Data: {travelRouteData?.Info()}");

            if (travelRouteData != null)
            {
                teamData.ETeamTravelStatus = ETeamTravelStatus.Traveling;
                teamData.LastBeginTravelTime = ServerTimeUtc;
                teamData.CompleteTravelTime = ServerTimeUtc + (travelRouteData.DurationTime / 600);
            }
        }
        else
        {
            teamData.ETeamTravelStatus = ETeamTravelStatus.Traveling;
            teamData.LastBeginTravelTime = ServerTimeUtc;
            teamData.CompleteTravelTime = ServerTimeUtc.AddMinutes(3); // todo replace with real travel time
            profileTeam.Team = teamData;
        }

        log?.LogInformation($"Start generate reward for {playerFabId}");

        //4. generate reward and cache 
        var rewardData = RewardHandler.GenerateTravelRewardData(playerFabId,
            travelRouteData?.CompleteTravelRewardBundle,
            profileTeam.Team,
            teamData.LastBeginTravelTime, teamData.CompleteTravelTime, log);

        log?.LogInformation($"reward data item count {rewardData?.RewardItems.Count}");

        // write profile entity data - update status
        var updateResult = await TravelTeamModule.SetProfileTeamDataInfoAsync(playerFabId, profileTeam);

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(updateResult.Error);
        }

        // 5.  write cache reward to player data
        await PlayerDataHandler.CacheTravelRewardDataAsync(playerFabId, rewardData);

        // 6. generate postcards
        var postcards =
            await PostcardHandler.CacheTravelPostcardData(playerFabId, travelRouteData?.InTravelRewardBundle,
                profileTeam.Team);

        if (postcards.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(postcards.Error);
        }

        return new AzfExecuteResult<TravelTeamEntityObject>()
        {
            Result = teamData
        };
    }

    #endregion


    #region claim travel reward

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
        var executedResult = await PlayerDataHandler.GetUserInternalDataByKey<ProfileTeamDataInfo>(
            request.ProfileId,
            PlayerDataConstants.TravelTeamInternalDataKey);


        if (executedResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGrantRewardResult>(executedResult.Error.NetworkErrorCode,
                executedResult.Error.Message);
        }

        //  1. get team data, update the team data (status)
        var profileEntity = executedResult.Result;
        // 2. try claim rewards
        var travelRewardResult = await PlayerDataHandler.GetUserInternalDataByKey<TravelRewardUserEntityDataObject>(
            request.ProfileId,
            PlayerDataConstants.TravelRewardInternalDataKey);

        if (travelRewardResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGrantRewardResult>(travelRewardResult.Error.NetworkErrorCode,
                travelRewardResult.Error.Message);
        }

        var rewardData = travelRewardResult.Result;
        log.LogInformation($"Get title reward data: {rewardData != null}");
        if (rewardData != null)
        {
            var name = rewardData.RewardId;
            // get the last _ as the travel event id
            var travelEndTimeStamp = name.Split('_').Last();
            // convert to datetime
            var travelEndTime = DateTime.Parse(travelEndTimeStamp);
            var isWaitToReward = ServerTimeUtc > travelEndTime && rewardData.ClaimStatus == ClaimStatus.Unrewarded;
            log.LogInformation($" reward data is WaitToClaim: {isWaitToReward}");

            if (isWaitToReward)
            {
                // set team status to none
                if (profileEntity.Team.ETeamTravelStatus != ETeamTravelStatus.None)
                {
                    profileEntity.Team.ETeamTravelStatus = ETeamTravelStatus.None;
                    await TravelTeamModule.SetTeamPlayerDataAsync(request.ProfileId, profileEntity.Team);
                }

                // claim the reward 
                rewardData.ClaimStatus = ClaimStatus.Rewarded;
                var claimResult = await PlayerDataHandler.CacheTravelRewardDataAsync(request.ProfileId, rewardData);
                if (claimResult.Error != null)
                {
                    return ErrorHandler.ThrowError<AzfGrantRewardResult>(claimResult.Error.NetworkErrorCode,
                        claimResult.Error.Message);
                }

                // grant reward to player   update packs
                var toClaimRewardBundle = new BundledRewardDataObject()
                {
                    RewardItems = rewardData.RewardItems,
                    CurrencyPacks = rewardData.CurrencyPacks
                };
                log.LogInformation(
                    $" grant reward to player {rewardData.RewardId} | {toClaimRewardBundle.RewardItems.Count}");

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
            else if (rewardData.ClaimStatus == ClaimStatus.Rewarded)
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
                await TravelTeamModule.SetTeamPlayerDataAsync(request.ProfileId, profileEntity.Team);
            }
        }

        return new AzfGrantRewardResult();
    }

    #endregion


    #region internal checks

    /// <summary>
    ///  1. check team data is null or not
    ///  2. check if status is not traveling
    ///  3. check the team is valid to travel
    /// </summary>
    /// <param name="profileEntity"></param>
    /// <returns>if none, means can start travel</returns>
    private static NetworkErrorCode IfTravelTeamCanTravel(ProfileTeamDataInfo profileEntity)
    {
        if (profileEntity.Team == null || profileEntity.Team.TeamPlayers == null)
        {
            return NetworkErrorCode.TeamDataNotFound;
        }

        if (profileEntity.Team.TeamPlayers.Count < GameConstants.TRAVEL_TEAM_TASK_MIN_SIZE)
        {
            return NetworkErrorCode.TravelTeamCountNotEnough;
        }

        if (profileEntity.Team.TeamPlayers.Count > GameConstants.TRAVEL_TEAM_MAX_SIZE)
        {
            return NetworkErrorCode.TeamMemberOutOfMax;
        }

        if (profileEntity.Team.TravelItems.Count > GameConstants.SUITCASE_MAX_SIZE)
        {
            return NetworkErrorCode.SuitcaseOutOfMax;
        }

        if (profileEntity.Team.ETeamTravelStatus == ETeamTravelStatus.Arrived)
        {
            return NetworkErrorCode.TeamAlreadyArrived;
        }

        if (profileEntity.Team.ETeamTravelStatus == ETeamTravelStatus.Traveling)
        {
            return NetworkErrorCode.TeamAlreadyInTravel;
        }


        return NetworkErrorCode.None;
    }

    #endregion
}