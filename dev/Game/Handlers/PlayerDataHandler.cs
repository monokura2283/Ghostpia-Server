using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PlayerDataHandler : BaseFunctionModule
{
    [FunctionName(AFunctions.UpdatePlayerDataMethod)]
    public static async Task<dynamic> UpdateUserDataAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.Get<AzfuncRequest>();

        var data = new Dictionary<string, string>()
        {
            { "Father", "Fred" },
            { "Mother", "Alice" },
            { "Sister", "Lucy" },
            { "Brother", "Doug" }
        };

        var updateResult = await UpdateUserData(request.ProfileId, data, UserDataPermission.Public);

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(updateResult.Error.NetworkErrorCode,
                updateResult.Error.Message);
        }

        return updateResult;
    }

    public static async Task<AzFExecuteResult<UpdateUserDataResult>> UpdateUserData(string playFabId,
        Dictionary<string, string> data,
        UserDataPermission permission)
    {
        var updateResult = await PFabServerApi.UpdateUserReadOnlyDataAsync(new UpdateUserDataRequest()
        {
            PlayFabId = playFabId,
            Data = data,
            Permission = permission
        });

        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(updateResult.Error);
        }

        return new AzFExecuteResult<UpdateUserDataResult>()
        {
            Result = updateResult.Result
        };
    }
}