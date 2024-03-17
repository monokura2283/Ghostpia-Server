using System.Collections.Generic;
using Newtonsoft.Json;
using PlayFab.ClientModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public static class PlayFabHelper
{
    public static TAzFuncRequest Get<TAzFuncRequest>(this FunctionExecutionContext<dynamic> context)
        where TAzFuncRequest : AzfuncRequest
    {
        var args = context.FunctionArgument;
        var rawData = args == null ? JsonConvert.SerializeObject(new object { }) : JsonConvert.SerializeObject(args);
        return JsonConvert.DeserializeObject<TAzFuncRequest>(rawData);
    }

    /// <summary>
    /// Convert ServerModels.CharacterResult to ClientModels.CharacterResult
    /// </summary>
    public static List<CharacterResult> ToClientCharacterModels(this List<PlayFab.ServerModels.CharacterResult> result)
    {
        var rawData = JsonConvert.SerializeObject(result);
        return JsonConvert.DeserializeObject<List<CharacterResult>>(rawData);
    }
    
    public static List<TOut> ToModels<TIn, TOut>(this List<TIn> result)
    {
        var rawData = JsonConvert.SerializeObject(result);
        return JsonConvert.DeserializeObject<List<TOut>>(rawData);
    }
}