using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PostcardHandler
{
    [FunctionName("Test Photo")]
    public static async Task<dynamic> AdminTestPostcardTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var azfRequest = context.GetRequest<AzfInventoryItemRequest>();
        return new OkResult();
    }


    public static async Task<PostcardEntityObject> CreatePostcardAsync(TravelTeamEntityObject travelTeam, DateTime dateTime, string postcardId)
    {
        // 1. save postcard info
        var newPostcard = new PostcardEntityObject();
        return newPostcard;
    }
}


/// <summary>
///  post card entity object
/// </summary>
public partial class PostcardEntityObject
{
    public bool Locked = true;

    public DateTime TakeShotTime;
    
    public List<TeamPlayerShotObject> PetShots = new List<TeamPlayerShotObject>();

    public List<TravelItemShotObject> TravelItemShots = new List<TravelItemShotObject>();

}