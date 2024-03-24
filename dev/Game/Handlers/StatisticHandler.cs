using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.AdminModels;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class StatisticHandler : BaseAzureModule
{
    #region trigger

    [FunctionName(AFunctions.UpdateStatisticMethod)]
    public static async Task<dynamic> UpdateStatisticTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfUpdateStatisticRequest>();
        var profileId = request.ProfileId;
        var statisticName = request.StatisticName;
        var statisticValue = request.StatisticValue;

        var updateResult = await UpdateProfileStatisticValueAsync(profileId, statisticName, statisticValue);
        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError(updateResult.Error);
        }

        return updateResult.Result;
    }

    #endregion

    // [FunctionName(AFunctions.GetProfileStatistic)]
    // public static async Task<dynamic> GetProfileStatistic(FunctionExecutionContext<dynamic> context)
    // {
    //     var request = context.Get<GetProfileStatisticRequest>();
    //     var result = new GetProfileStatisticResult();
    //     var profile = await ProfileModule.GetProfile(request.ProfileID);
    //     if (profile == null)
    //     {
    //         result.Error = new UlmError
    //         {
    //             Code = "ProfileNotFound",
    //             Message = "Profile not found"
    //         };
    //         return result;
    //     }
    //     result.ProfileID = profile.ProfileID;
    //     result.Statistic = profile.Statistic;
    //     return result;
    // }

    #region server-level

    public static async Task<AzfExecuteResult<AzfUpdateStatisticResult>> UpdateProfileStatisticValueAsync(
        string profileId, string statisticName, int statisticValue)
    {
        var request = new UpdatePlayerStatisticsRequest
        {
            PlayFabId = profileId,
            Statistics = new List<StatisticUpdate>()
            {
                new StatisticUpdate
                {
                    StatisticName = statisticName,
                    Value = statisticValue
                }
            }
        };

        var playerStatResult = await PFabServerApi.UpdatePlayerStatisticsAsync(request);

        if (playerStatResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfUpdateStatisticResult>(playerStatResult.Error);
        }

        #region update with azure table

        // // update with azure table
        // var getRequest = new FunctionGetLeaderboardRequest
        // {
        //     ProfileID = profileID,
        //     StatisticName = statisticName,
        //     MaxCount = 1
        // };
        // var getResult = await GetLeaderboardAroundProfileAsync(getRequest);
        // if (getResult.Error != null)
        // {
        //     return ErrorHandler.ThrowError<FunctionUpdateStatisticResult>(getResult.Error);
        // }
        // var leaderboardResult = getResult.Result;
        // var userResult = leaderboardResult.Leaderboard.FirstOrDefault();
        // var stats = userResult.StatisticValue;
        // var position = userResult.StatisticPosition;
        // var tableResult = await TableProfileAssistant.UpdateProfileStatisticAsync(profileID, statisticName, stats, position);
        // if (tableResult.Error != null)
        // {
        //     return ErrorHandler.ThrowError<FunctionUpdateStatisticResult>(tableResult.Error);
        // }

        #endregion


        return new AzfExecuteResult<AzfUpdateStatisticResult>()
        {
            Result = new AzfUpdateStatisticResult
            {
                ProfileId = profileId,
                StatisticName = statisticName,
                StatisticValue = statisticValue
            }
        };
    }

    #endregion


    #region admin-level

    public static async Task<AzfExecuteResult<AzfEmptyResult>> ResetStatisticsAsync(string statisticName)
    {
        var adminApi = await PFabAdminApiAsync();

        var request = new IncrementPlayerStatisticVersionRequest
        {
            StatisticName = statisticName
        };

        var resetResult = await adminApi.IncrementPlayerStatisticVersionAsync(request);
        if (resetResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(resetResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>()
        {
            Result = new AzfEmptyResult()
        };
    }

    public static async Task<AzfExecuteResult<AzfEmptyResult>> ResetProfileStatisticsAsync(string profileId)
    {
        var adminApi = await PFabAdminApiAsync();

        var resetRequest = new PlayFab.AdminModels.ResetUserStatisticsRequest
        {
            PlayFabId = profileId
        };
        var resetResult = await adminApi.ResetUserStatisticsAsync(resetRequest);
        if (resetResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(resetResult.Error);
        }

        //todo add dataTable reset
        // var resetLevelResult = await TableProfileAssistant.UpdateProfileExpirienceAsync(profileId, 0, 0);
        // if (resetLevelResult.Error != null)
        // {
        //     return ErrorHandler.ThrowError<AzfEmptyResult>(resetLevelResult.Error);
        // }
        //
        // var resetStatisticsResult = await TableProfileAssistant.ResetProfileStatisticAsync(profileId);
        // if (resetStatisticsResult.Error != null)
        // {
        //     return ErrorHandler.ThrowError<FunctionEmptyResult>(resetStatisticsResult.Error);
        // }

        return new AzfExecuteResult<AzfEmptyResult>()
        {
            Result = new AzfEmptyResult()
        };
    }

    #endregion


    public static async Task<AzfExecuteResult<StatisticValue>> GetProfileStatisticValueAsync(string profileID,
        string statisticName)
    {
        var request = new GetPlayerStatisticsRequest
        {
            PlayFabId = profileID,
            StatisticNames = new List<string>() { statisticName }
        };

        var result = await PFabServerApi.GetPlayerStatisticsAsync(request);

        if (result.Error != null)
        {
            return ErrorHandler.ThrowError<StatisticValue>(result.Error);
        }

        if (result.Result.Statistics.Count > 0)
        {
            var experienceStats = result.Result.Statistics.FirstOrDefault();
            return new AzfExecuteResult<StatisticValue>
            {
                Result = experienceStats
            };
        }
        else
        {
            return new AzfExecuteResult<StatisticValue>()
            {
                Result = new StatisticValue
                {
                    Value = 0
                }
            };
        }
    }
}