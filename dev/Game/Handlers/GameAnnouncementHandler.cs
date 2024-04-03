using System.Collections.Generic;
using System.Threading.Tasks;
using Castle.Core.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class GameAnnouncementHandler : BaseAzureModule
{
    private const string GameAnnouncementKey = "GameAnnouncementObject";

    [FunctionName(AFunctions.GetAnnouncementMethod)]
    public static async Task<dynamic> GetGameAnnouncementTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());

        var getResult = await PFabServerApi.GetTitleDataAsync(new GetTitleDataRequest()
        {
            Keys = new List<string>() { GameAnnouncementKey }
        });

        if (getResult.Error != null)
        {
            return ErrorHandler.ThrowError<GameAnnouncementObject>(getResult.Error);
        }

        getResult.Result.Data.TryGetValue(GameAnnouncementKey, out var gameAnnouncement);


        return new AzfGameAnnouncementResult()
        {
            Announcement = gameAnnouncement != null
                ? JsonConvert.DeserializeObject<GameAnnouncementObject>(gameAnnouncement)
                : null
        };
    }
}