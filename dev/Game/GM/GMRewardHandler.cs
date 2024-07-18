using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Reward;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.GM;

public class GMRewardHandler : RewardHandler
{
    #region triggers
    
    [FunctionName(AFunctions.GmGetGhostCoinMethod)]
    public static async Task<dynamic> GmGetGhostCoin(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfGMGhostCoinRewardRequest>();
        var entityProfile = context.CallerEntityProfile;
        var profileId = request.ProfileId;
        var profileEntity = entityProfile.Entity;
        
        var result = await GrantRewardToProfileAsync(new BundledRewardDataObject
        {
            CurrencyPacks = new List<CurrencyPackObject>
            {
                new()
                {
                    CurrencyType = EGameFabResType.GhostCoin,
                    Amount = request.Amount
                }
            },
        }, profileId, profileEntity, log);
        
        return new AzfGrantRewardResult()
        {
            OriginReward = result.Result.OriginReward
        };
    }
    
    #endregion
}