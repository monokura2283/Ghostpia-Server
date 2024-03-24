using System.Collections.Generic;
using Newtonsoft.Json;
using PlayFab.ClientModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public static class PlayFabHelper
{
    public static TAzFuncRequest Get<TAzFuncRequest>(this FunctionExecutionContext<dynamic> context)
        where TAzFuncRequest : AzfBaseRequest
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
    
    /// <summary>
    ///  use json converter to change same structure in different namespace
    /// </summary>
    /// <param name="result"></param>
    /// <typeparam name="TIn"></typeparam>
    /// <typeparam name="TOut"></typeparam>
    /// <returns></returns>
    public static List<TOut> ToModels<TIn, TOut>(this List<TIn> result)
    {
        var rawData = JsonConvert.SerializeObject(result);
        return JsonConvert.DeserializeObject<List<TOut>>(rawData);
    }

    /// <summary>
    ///  use json converter to change same structure in different namespace
    /// </summary>
    public static TOut SwitchNameSpace<TIn, TOut>(TIn toConvert)
    {
        var rawData = JsonConvert.SerializeObject(toConvert);
        return JsonConvert.DeserializeObject<TOut>(rawData);
    }
    
    
}