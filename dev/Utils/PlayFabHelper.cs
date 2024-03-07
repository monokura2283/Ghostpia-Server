using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public static class PlayFabHelper
{
    public static TAzFuncRequest Get<TAzFuncRequest>(this FunctionExecutionContext<dynamic> context)
        where TAzFuncRequest : AzFuncRequest
    {
        var args = context.FunctionArgument;
        var rawData = args == null ? JsonConvert.SerializeObject(new object { }) : JsonConvert.SerializeObject(args);
        return JsonConvert.DeserializeObject<TAzFuncRequest>(rawData);
    }
}