using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;
using Uholumin.Models.Leadboard;

namespace Uholumin.Ghostmon.Leaderboard;

public class LeaderboardModule : BaseAzureModule
{
    public static async Task<dynamic> GetLeaderboardTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfGetLeaderboardRequest>();
        var getResult = await GetLeaderboardAsync(request);
        if (getResult.Error != null)
        {
            return ErrorHandler.ThrowError(getResult.Error);
        }

        return getResult.Result;
    }


    [FunctionName(AFunctions.GetSPowerLeaderboardMethod)]
    public static async Task<dynamic> GetSpiritualPowerLeaderboardTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());

        return new AzfGetLeaderboardResult
        {
            Leaderboard = new List<ProfileLeaderboardEntryObject>()
            {
                new ProfileLeaderboardEntryObject()
                {
                    ProfileId = "1",
                    DisplayName = "Test",
                    LeaderboardPosition = 1,
                    LeaderboardValue = 100
                },
                new ProfileLeaderboardEntryObject()
                {
                    ProfileId = "2",
                    DisplayName = "Test2",
                    LeaderboardPosition = 2,
                    LeaderboardValue = 90
                },
                new ProfileLeaderboardEntryObject()
                {
                    ProfileId = "3",
                    DisplayName = "Test3",
                    LeaderboardPosition = 3,
                    LeaderboardValue = 80
                },
                new ProfileLeaderboardEntryObject()
                {
                    ProfileId = "4",
                    DisplayName = "Test4",
                    LeaderboardPosition = 4,
                    LeaderboardValue = 70
                },
            },
            NextReset = null,
            ProfileEntryObject = null,
        };
    }


    /// <summary>
    /// Get Leaderboard
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    private static async Task<AzfExecuteResult<AzfGetLeaderboardResult>> GetLeaderboardAsync(
        AzfGetLeaderboardRequest request)
    {
        var profileId = request.ProfileId;
        var statisticName = request.StatisticName;
        var maxPlayers = request.MaxCount;
        var version = request.Version;
        var options = request.Options;
        var startPosition = request.StartPosition;

        var leaderboardRequest = new GetLeaderboardRequest
        {
            StartPosition = startPosition,
            StatisticName = statisticName,
            MaxResultsCount = maxPlayers,
            ProfileConstraints = new PlayerProfileViewConstraints()
            {
                ShowAvatarUrl = true,
                ShowDisplayName = true,
            }
        };

        // call fab server api - GetLeaderboardAsync
        var leaderboardResult = await PFabServerApi.GetLeaderboardAsync(leaderboardRequest);
        if (leaderboardResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfExecuteResult<AzfGetLeaderboardRequest>>(leaderboardResult.Error);
        }

        var leaderboard = leaderboardResult.Result;
        var profileEntries = leaderboard.Leaderboard ?? new List<PlayerLeaderboardEntry>();
        var nextReset = leaderboard.NextReset;
        var versionResult = leaderboard.Version;
        //todo query the SPP points by profileIDs
        var profileIDs = profileEntries.Select(x => x.PlayFabId).ToArray();

        // response data
        var profileLeaderboard = new List<ProfileLeaderboardEntryObject>();
        for (int i = 0; i < profileEntries.Count; i++)
        {
            var fabEntry = profileEntries[i];
            var entryId = fabEntry.PlayFabId;
            //todo query datatable
            var profileInfo = new ProfileEntityObject()
            {
                ProfileId = entryId, DisplayName = fabEntry.DisplayName,
                OnlineStatus = new OnlineStatus()
            };
            var entryPosition = fabEntry.Position;
            var entryValue = fabEntry.StatValue;
            var playerLeaderboardEntry =
                ProfileLeaderboardEntryObject.FromProfileEntity(profileInfo, entryPosition, entryValue);
            profileLeaderboard.Add(playerLeaderboardEntry);
        }

        //todo set self leaderboard entry data


        // return the result
        var result = new AzfGetLeaderboardResult()
        {
            Leaderboard = profileLeaderboard,
            NextReset = nextReset,
            Version = versionResult
        };

        return new AzfExecuteResult<AzfGetLeaderboardResult>
        {
            Result = result
        };
    }
}