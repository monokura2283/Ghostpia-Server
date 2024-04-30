using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using cfg;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Store;

/// <summary>
///  Store Manager Handler - update store data by rules
/// </summary>
public class StoreManagerHandler : StoreHandlerModule
{
    #region trigger

    [FunctionName("UpdateStores")]
    public static async Task<dynamic> UpdateStoresTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        await UpdateGameStores(log);
        return new OkResult();
    }

    #endregion
}