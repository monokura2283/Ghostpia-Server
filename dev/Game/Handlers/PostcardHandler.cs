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

    public const string ToClaimPostcardDataKey = "ToClaimPostcardData";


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

        log.LogInformation("get postcards...");
        var profileObject = await TableProfileHelper.GetProfileDetailAsync(request.ProfileId, log);

        if (profileObject.Error != null)
        {
            profileObject.Result = new GhsProfileObject();
            profileObject.Result.PostcardInfo = new PostcardInfo();
        }

        return new AzfGetUserPostcardsResult()
        {
            ProfileId = request.ProfileId,
            UserPostcards = profileObject.Result.PostcardInfo.UserPostcards
        };
    }

    #endregion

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

        // get cached postcard data from player data
        var getAllCachedPostcards =
            PlayerDataHandler.GetUserInternalDataByKeys(playFabId, new List<string> { ToClaimPostcardDataKey });

        var newPostcardList = inTravelReward.PostcardRewardTimePairs
            .Select(element => CreatePostcard(teamEntityObject, element.CreateTime, element.PostcardTableId))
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

    private static PostcardEntityObject AssignPostcardsByTableCondition(TbTravelPostcard rewardPcTable, string tableId,
        DateTime dateTime, TravelTeamEntityObject travelTeam,
        HashSet<string> inTeamTravelItems)
    {
        var pcDataRw = rewardPcTable.Get(tableId);
        if (pcDataRw == null) return null;

        // prepare data
        var count = pcDataRw.PostcardId.Count;
        var postcardIds = pcDataRw.PostcardId;
        var totalPercent = pcDataRw.Percentage.Sum();
        // random pick a card
        var targetPick = _random.Next(0, (int)totalPercent * 100);

        // check targetPick is in which range 
        var ranges = new List<float>();
        float current = 0;
        for (int i = 0; i < postcardIds.Count; i++)
        {
            var percentage = pcDataRw.Percentage[i];
            current += percentage * 100;
            ranges.Add(current);
        }

        var index = ranges.FindIndex(a => a >= targetPick);
        index = Math.Clamp(index, 0, count - 1);

        var postcardTableId = pcDataRw.PostcardId[index];

        // check required travel item
        var requiredInfo = pcDataRw.RequiedTravelItemId[index];

        return CreatePostcard(travelTeam, dateTime, postcardTableId);

        if (requiredInfo.IsNullOrEmpty() /*|| inTeamTravelItems.Contains(requiredInfo)*/) // todo use real condition 
        {
            return CreatePostcard(travelTeam, dateTime, postcardTableId);
        }

        return null;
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
            await PlayerDataHandler.GetUserInternalDataByKeys(playFabId, new List<string> { ToClaimPostcardDataKey });

        // try get cached postcard data from dictionary
        var containsClaimData = getAllCachedPostcards.TryGetValue(ToClaimPostcardDataKey, out var cachedPostcardData);
        if (containsClaimData)
        {
            var postcardList = JsonConvert.DeserializeObject<List<PostcardEntityObject>>(cachedPostcardData.Value);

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

                #region DevLogs

                // var nextUnclaimedData = postcardList.FirstOrDefault();
                // if (nextUnclaimedData != null)
                // {
                //     await DevHandler.UpdateDebuggerLog(playFabId, DevHandler.EContent.NextPostcardClaimTime,
                //         $"Unclaimed Postcard:{nextUnclaimedData.TakeShotTime}");
                // }

                #endregion

                #region write data table

                log.LogInformation($" to claim postcard count: {returnList.Count} ");
                if (returnList.Count > 0)
                {
                    var res = await TableProfileHelper.UpdateProfileDataAsync(playFabId, returnList, log);
                    log.LogInformation($" table operation status : {res.Result.Status} ");
                }

                #endregion
            }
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
                { ToClaimPostcardDataKey, JsonConvert.SerializeObject(dataObject) }
            },
        });

        return taskResult.Error != null
            ? ErrorHandler.ThrowError<UpdateUserDataResult>(taskResult.Error)
            : new AzfExecuteResult<UpdateUserDataResult>()
            {
                Result = taskResult.Result
            };
    }


    public static string SelectPostcardByWeight(string postcardId)
    {
        var postcardTable = ConfigHandler.Tables.TbTravelPostcard;
        var postcardData = postcardTable.GetOrDefault(postcardId);
        if (postcardData == null) return null;

        // create a accumulative list of the percentage
        var accumulativeList = new List<float>();
        var total = 0f;
        foreach (var percentage in postcardData.Percentage)
        {
            total += percentage;
            accumulativeList.Add(total);
        }

        // get a random number between 0 and 100
        var random = _random.NextDouble() * 100;
        // check which range the random number falls into
        for (int i = 0; i < accumulativeList.Count; i++)
        {
            if (random <= accumulativeList[i])
            {
                return postcardData.PostcardId[i];
            }
        }

        return null;
    }
}