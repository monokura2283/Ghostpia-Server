using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using cfg.Travel.Event;
using dev.Server.StorageTable;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.Travel;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PostcardHandler : BaseAzureModule
{
    private static Random _random;

    static PostcardHandler()
    {
        _random = new Random();
    }


    [FunctionName(AFunctions.TryClaimPostcardMethod)]
    public static async Task<dynamic> PostCardTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfClaimTravelPostcardsRequest>();

        log.LogInformation("Claiming postcards...");
        var postcards = await PostcardHandler.ClaimPostcardsAsync(request.ProfileId, log);
        if (postcards.Error != null)
        {
            return ErrorHandler.ThrowError<AzfClaimPostcardsResult>(postcards.Error.NetworkErrorCode,
                postcards.Error.Message);
        }

        return new AzfClaimPostcardsResult()
        {
            Postcards = postcards.Result
        };
    }

    #region Triggers

    [FunctionName(AFunctions.GetUserPostcardsMethod)]
    public static async Task<dynamic> GetUserPostCardTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfProfileIdRequest>();

        var usrPostcards = await GetUserPostcardsAsync(request.ProfileId, log);
        return new AzfGetUserPostcardsResult()
        {
            ProfileId = request.ProfileId,
            UserPostcards = usrPostcards
        };
    }

    #endregion


    public static async Task<Dictionary<string, PostcardEntityObject>> GetUserPostcardsAsync(
        string playFabId, ILogger logger)
    {
        // logger?.LogInformation("get postcards...");
        var profileObject = await TableProfileHelper.GetProfileDetailAsync(playFabId, logger);

        if (profileObject.Error != null)
        {
            profileObject.Result = new GhsProfileObject();
            profileObject.Result.PostcardInfo = new PostcardInfo();
        }

        return profileObject.Result.PostcardInfo.UserPostcards;
    }


    /// <summary>
    ///  cache travel postcard data to player data 
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="inTravelReward"></param>
    /// <param name="teamEntityObject"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<UpdateUserDataResult>> CacheTravelPostcardData(string playFabId,
        InTravelRewardBundle inTravelReward, TravelTeamEntityObject teamEntityObject)
    {
        // if no travel reward or team data, skip
        if (teamEntityObject == null) return new AzfExecuteResult<UpdateUserDataResult>();
        if (inTravelReward?.PostcardRewardTimePairs == null || inTravelReward.PostcardRewardTimePairs.Count == 0)
            return new AzfExecuteResult<UpdateUserDataResult>();


        var newPostcardList = inTravelReward.PostcardRewardTimePairs
            .Select(element => CreatePostcard(
                teamEntityObject, element.CreateTime, element.PostcardTableId))
            .Where(postCard => postCard != null).ToList();

        // write new postcard data to player data
        if (newPostcardList.Count > 0)
        {
            // update cached postcard data in player data
            var executeResult = await CacheTravelPostcardDataAsync(playFabId, newPostcardList);
            return executeResult;
        }

        return new AzfExecuteResult<UpdateUserDataResult>();
    }

    public static PostcardEntityObject CreatePostcard(TravelTeamEntityObject travelTeam,
        DateTime dateTime, string postcardTableId)
    {
        if (travelTeam == null || postcardTableId.IsNullOrEmpty())
        {
            return null;
        }

        // 1. save postcard info
        var newPostcard = new PostcardEntityObject(dateTime, postcardTableId)
        {
            TravelItemShots = travelTeam.TravelItems.ConvertAll(item => new TravelItemShotObject(item.TableId))
        };
        newPostcard.Initialize(travelTeam.TeamPlayers);

        return newPostcard;
    }


    /// <summary>
    ///  claim cached postcards from player data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<List<PostcardEntityObject>>> ClaimPostcardsAsync(string playFabId,
        ILogger log)
    {
        var returnList = new List<PostcardEntityObject>();
        var getAllCachedPostcards =
            await PlayerDataHandler.GetUserInternalDataByKey<List<PostcardEntityObject>>(
                playFabId, PlayerDataConstants.ToClaimPostcardDataKey);

        if (getAllCachedPostcards.Error != null)
        {
            return ErrorHandler.ThrowError<List<PostcardEntityObject>>(getAllCachedPostcards.Error.NetworkErrorCode,
                getAllCachedPostcards.Error.Message);
        }

        var postcardList = getAllCachedPostcards.Result;

        if (postcardList != null)
        {
            // for each postcard in the list, find all postcards that are ready to claim

            for (int i = 0; i < postcardList.Count; i++)
            {
                if (postcardList[i].IsReadyToClaim(ServerTimeUtc))
                {
                    postcardList[i].IsClaimed = true;
                    // add to return list
                    returnList.Add(postcardList[i]);
                }
            }

            // remove all the postcards that are claimed
            postcardList.RemoveAll(p => p.IsClaimed);
            // update cached postcard data in player data
            await CacheTravelPostcardDataAsync(playFabId, postcardList);

            #region write data table

            log?.LogInformation($" to claim postcard count: {returnList.Count} ");
            if (returnList.Count > 0)
            {
                // update storage table
                var res = await TableProfileHelper.UpdateProfileDataAsync(playFabId, returnList, log);
                log?.LogInformation($" table operation status : {res.Result.Status} ");
            }

            #endregion
        }

        return new AzfExecuteResult<List<PostcardEntityObject>>()
        {
            Result = returnList
        };
    }


    /// <summary>
    ///  update cached postcard data Infos
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="dataObject"></param>
    /// <param name="permission"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<UpdateUserDataResult>> CacheTravelPostcardDataAsync(string playFabId,
        List<PostcardEntityObject> dataObject,
        UserDataPermission permission = UserDataPermission.Public)
    {
        var taskResult = await PFabServerApi.UpdateUserInternalDataAsync(new UpdateUserInternalDataRequest()
        {
            PlayFabId = playFabId,
            Data = new Dictionary<string, string>()
            {
                { PlayerDataConstants.ToClaimPostcardDataKey, JsonConvert.SerializeObject(dataObject) }
            },
        });

        return taskResult.Error != null
            ? ErrorHandler.ThrowError<UpdateUserDataResult>(taskResult.Error)
            : new AzfExecuteResult<UpdateUserDataResult>()
            {
                Result = taskResult.Result
            };
    }

    public static string SelectPostcardByWeight(string travelPostcardId,
        Dictionary<string, PostcardEntityObject> userPostcards, ILogger log)
    {
        log?.LogInformation($"Selecting travelPostcardId by weight for {travelPostcardId}");

        var travelPostcardTable = ConfigHandler.Tables.TbTravelPostcard;
        var postcardData = travelPostcardTable.GetOrDefault(travelPostcardId);
        if (postcardData == null) return null;
        log?.LogInformation($"Selecting postcardData -> {postcardData.PostcardId.Count()}");
        // filer out the postcards that are already in the user's postcard list when the postcard is 4-star

        var postcardPoolIndex = new List<int>();

        for (int i = 0; i < postcardData.PostcardId.Count; i++)
        {
            //todo remove ssr condition 
            // // if (postcardData.PostcardId[i].StartsWith(DataTableConstants.SSR_POSTCARD_PREFIX)
            // //     && userPostcards.ContainsKey(postcardData.PostcardId[i]))
            // {
            //     continue;
            // }

            postcardPoolIndex.Add(i);
        }


        // create a accumulative list of the percentage
        var accumulativeList = new List<float>();
        var total = 0f;

        for (int i = 0; i < postcardPoolIndex.Count; i++)
        {
            var index = postcardPoolIndex[i];
            total += postcardData.Percentage[index];
            accumulativeList.Add(total);
        }

        // print accumulative list join by ,
        log?.LogInformation($"Selecting accumulativeList -> {string.Join(",", accumulativeList)}");

        // get a random number between 0 and 100
        var random = _random.NextDouble() * 100;

        log?.LogInformation(($"Selecting random number -> {random}"));
        // check which range the random number falls into
        for (int i = 0; i < accumulativeList.Count; i++)
        {
            if (random <= accumulativeList[i])
            {
                var postcardIdIndex = postcardPoolIndex[i];
                return postcardData.PostcardId[postcardIdIndex];
            }
        }


        return null;
    }
}