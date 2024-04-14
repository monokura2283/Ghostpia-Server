using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Utils;
using PlayFab;
using PlayFab.AuthenticationModels;
using PlayFab.ServerModels;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class BaseAzureModule
{
    #region Environment Settings

    protected static string TitleId =>
        Environment.GetEnvironmentVariable(Constants.PLAYFAB_TITLE_ID, EnvironmentVariableTarget.Process);

    protected static string SecretKey =>
        Environment.GetEnvironmentVariable(Constants.PLAYFAB_DEV_SECRET_KEY, EnvironmentVariableTarget.Process);

    public static string StorageConnectionString =>
        Environment.GetEnvironmentVariable(Constants.StorageConnectionKey, EnvironmentVariableTarget.Process);

    public static string CosmosConnectionString =>
        Environment.GetEnvironmentVariable(Constants.CosmosTableConnectionKey, EnvironmentVariableTarget.Process);


    /// <summary>
    /// PlayFab settings based on Azure environment variables·
    /// </summary>
    private static readonly PlayFabApiSettings FabSettingApi = new PlayFabApiSettings
    {
        TitleId = TitleId,
        DeveloperSecretKey = SecretKey
    };

    #endregion

    #region Playfab Apis

    private static PlayFabDataInstanceAPI _fabDataApi;

    protected static async Task<PlayFabDataInstanceAPI> GetFabDataApiAsync()
    {
        if (_fabDataApi == null)
        {
            var auth = await GetServerAuthContextAsync();
            _fabDataApi = new PlayFabDataInstanceAPI(FabSettingApi, auth);
        }

        return _fabDataApi;
    }


    private static PlayFabServerInstanceAPI _fabServerApi;

    protected static PlayFabServerInstanceAPI PFabServerApi =>
        _fabServerApi ??= new PlayFabServerInstanceAPI(FabSettingApi);


    private static PlayFabAdminInstanceAPI _fabAdminAPI;

    protected static async Task<PlayFabAdminInstanceAPI> PFabAdminApiAsync()
    {
        if (_fabAdminAPI != null) return _fabAdminAPI;
        var auth = await GetServerAuthContextAsync();
        _fabAdminAPI = new PlayFabAdminInstanceAPI(FabSettingApi, auth);

        return _fabAdminAPI;
    }


    private static PlayFabEconomyInstanceAPI _economyInstanceApi;

    protected static async Task<PlayFabEconomyInstanceAPI> PFabEconomyInstanceApi()
    {
        if (_economyInstanceApi != null) return _economyInstanceApi;
        var auth = await GetServerAuthContextAsync();
        _economyInstanceApi = new PlayFabEconomyInstanceAPI(FabSettingApi, auth);

        return _economyInstanceApi;
    }


    public static async Task<PlayFabAuthenticationContext> GetServerAuthContextAsync()
    {
        var entityTokenRequest = new GetEntityTokenRequest();
        var authApi = new PlayFabAuthenticationInstanceAPI(FabSettingApi);
        var entityTokenResult = await authApi.GetEntityTokenAsync(entityTokenRequest);
        var authContext = new PlayFabAuthenticationContext
        {
            EntityId = entityTokenResult.Result.Entity.Id,
            EntityType = entityTokenResult.Result.Entity.Type,
            EntityToken = entityTokenResult.Result.EntityToken
        };
        return authContext;
    }

    /// <summary>
    ///  title data 
    /// </summary>
    /// <param name="titleKey"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<string>> GetRawInternalTitleDataAsync(string titleKey)
    {
        var request = new GetTitleDataRequest
        {
            Keys = new List<string>() {titleKey}
        };
        var result = await PFabServerApi.GetTitleInternalDataAsync(request);
        if (result.Error != null)
        {
            return ErrorHandler.ThrowError<string>(result.Error);
        }

        var data = result.Result.Data;
        var rawData = data.TryGetValue(titleKey, out var value) ? value : string.Empty;
        return new AzfExecuteResult<string>()
        {
            Result = rawData
        };
    }

    #endregion

    #region Time

    public static DateTime ServerTimeUtc => DateTime.UtcNow;

    /// <summary>
    ///  Unix Time Milliseconds
    /// </summary>
    public static long ServerTimestamp => DateToTimestamp(ServerTimeUtc);

    /// <summary>
    ///  Unix Time Milliseconds
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    private static long DateToTimestamp(DateTime data)
    {
        return new DateTimeOffset(data).ToUnixTimeMilliseconds();
    }

    /// <summary>
    ///  server local time offset
    /// </summary>
    public static long ServerTimezoneOffset
    {
        get
        {
            var curTimeZone = TimeZoneInfo.Local;
            var offset = curTimeZone.GetUtcOffset(DateTime.Now);
            return (long) offset.TotalMilliseconds;
        }
    }

    #endregion

    #region economy database

    public static Dictionary<string, string> ItemLookupDatabase => ConfigHandler.ItemLookupDatabase;

    #endregion
}