using System;
using System.Collections.Generic;
using System.Linq;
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
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Pet;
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
        var executedResult = await GetTeamDataAsync(request.ProfileId, log);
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

        // get all user pets

        var allPetsResult = await PetModule.GetAllPetsFromUser(request.ProfileId, log);
        if (allPetsResult.Error != null)
        {
            return ErrorHandler.NoPetInUser<AzfGetTravelTeamResult>();
        }

        if (allPetsResult.Result?.Pets == null)
        {
            return ErrorHandler.NoPetInUser<AzfGetTravelTeamResult>();
        }

        var pets = allPetsResult.Result.Pets;

        // if not valid request
        var resCode = CheckTeamDataRequest(request, pets);
        if (resCode != NetworkErrorCode.None)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(resCode);
        }

        // prepare team data 
        var newTeamPlayers = request.TeamPlayers.ToDictionary(p => p.PetGameId, p => p);
        var petPlayerDataInfo = allPetsResult.Result;

        // update user pet in team status
        for (int i = 0; i < petPlayerDataInfo.Pets.Count; i++)
        {
            var isInTeam = newTeamPlayers.ContainsKey(petPlayerDataInfo.Pets[i].PetGameId);
            petPlayerDataInfo.Pets[i].IsInTeam = isInTeam;
        }

        // write player data
        await PetModule.SetGamePetsAsync(request.ProfileId, petPlayerDataInfo);

        #region team data object

        // team data
        var teamData = await GetTeamDataAsync(request.ProfileId, log);

        if (teamData.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(teamData.Error.NetworkErrorCode,
                teamData.Error.Message);
        }

        // write data
        teamData.Result.TeamPlayers = request.TeamPlayers;
        teamData.Result.TravelItems = request.TravelItems;

        var result = await SetTeamPlayerDataAsync(request.ProfileId, teamData.Result);

        if (result.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(result.Error.NetworkErrorCode,
                result.Error.Message);
        }

        #endregion


        return new AzfGetTravelTeamResult()
        {
            ProfileId = request.ProfileId,
            TravelTeam = teamData.Result
        };
    }

    #endregion

    #region getter

    /// <summary>
    ///  get profile team data info
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<ProfileTeamDataInfo>> GetProfileTeamDataInfoAsync(string playFabId,
        ILogger log)
    {
        var profileEntityData =
            await PlayerDataHandler.GetUserInternalDataByKey<ProfileTeamDataInfo>(playFabId,
                PlayerDataConstants.TravelTeamInternalDataKey);

        log?.LogInformation($"Get profile team data for {playFabId}");

        if (profileEntityData.Error != null)
        {
            return ErrorHandler.ThrowError<ProfileTeamDataInfo>(profileEntityData.Error);
        }

        // update team status by utc time
        var teamResult = profileEntityData.Result?.Team ?? new TravelTeamEntityObject();

        log?.LogInformation($"Team status {teamResult.ETeamTravelStatus}");

        if (teamResult.ETeamTravelStatus == ETeamTravelStatus.Traveling)
        {
            if (ServerTimeUtc > teamResult.CompleteTravelTime)
            {
                teamResult.ETeamTravelStatus = ETeamTravelStatus.Arrived;
                profileEntityData.Result ??= ProfileTeamDataInfo.Build(teamResult);
                log?.LogInformation($"Write Team data {teamResult.ETeamTravelStatus}");
                await SetProfileTeamDataInfoAsync(playFabId, profileEntityData.Result);
            }
        }

        return new AzfExecuteResult<ProfileTeamDataInfo>()
        {
            Result = profileEntityData.Result
        };
    }

    /// <summary>
    ///  get team entity data
    /// </summary>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<TravelTeamEntityObject>> GetTeamDataAsync(string playFabId, ILogger log)
    {
        log?.LogInformation($"Get team data for {playFabId}");
        var profileEntityData = await GetProfileTeamDataInfoAsync(playFabId, log);
        if (profileEntityData.Error != null)
        {
            return ErrorHandler.ThrowError<TravelTeamEntityObject>(profileEntityData.Error);
        }

        var teamResult = profileEntityData.Result?.Team ?? new TravelTeamEntityObject();

        return new AzfExecuteResult<TravelTeamEntityObject>()
        {
            Result = teamResult
        };
    }


    /// <summary>
    ///  set team entity data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="teamData"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetTeamPlayerDataAsync(
        string playFabId, TravelTeamEntityObject teamData)
    {
        return await SetProfileTeamDataInfoAsync(playFabId, ProfileTeamDataInfo.Build(teamData));
    }

    /// <summary>
    ///  set profile team data info
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="profileTeamDataInfo"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetProfileTeamDataInfoAsync(
        string playFabId, ProfileTeamDataInfo profileTeamDataInfo)
    {
        return await PlayerDataHandler.UpdateUserInternalDataAsync(playFabId,
            PlayerDataUtil.CreatePlayerDataObject(PlayerDataConstants.TravelTeamInternalDataKey,
                profileTeamDataInfo));
    }

    #endregion


    private static NetworkErrorCode CheckTeamDataRequest(AzfUpdateTeamDataRequest request,
        List<PetServerEntity> pets)
    {
        var allPetsGameIdDict = pets.ToDictionary(pet => pet.PetGameId, pet => pet);
        var allPetsTableIdDict = pets.ToDictionary(pet => pet.PetTableId, pet => pet);

        // of the team player list is null
        if (request?.TeamPlayers == null) return NetworkErrorCode.InValidRequestData;

        var teamMembers = request.TeamPlayers;
        // if the team member is greater than the max size
        if (teamMembers.Count > GameConstants.TRAVEL_TEAM_MAX_SIZE) return NetworkErrorCode.TeamMemberOutOfMax;

        if (teamMembers.Count < GameConstants.TRAVEL_TEAM_TASK_MIN_SIZE)
            return NetworkErrorCode.TravelTeamCountNotEnough;

        if (request.TravelItems is { Count: > GameConstants.SUITCASE_MAX_SIZE })
        {
            return NetworkErrorCode.SuitcaseOutOfMax;
        }

        var teamPlayers = request.TeamPlayers;

        for (int i = 0; i < teamPlayers.Count; i++)
        {
            var teamPlayer = teamPlayers[i];
            if (teamPlayer == null) return NetworkErrorCode.InValidRequestData;
            if (!allPetsGameIdDict.ContainsKey(teamPlayer.PetGameId)) return NetworkErrorCode.PetNotFound;
        }

        return NetworkErrorCode.None;
    }
}