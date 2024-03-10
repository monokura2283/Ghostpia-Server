using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Utils;
using PlayFab;
using PlayFab.AuthenticationModels;
using PlayFab.ServerModels;
using Uholumin.Models;

namespace Uholumin.Ghostmon
{
    public static class InternalTitleServer
    {

        #region Environment Settings

        public static string TitleId =>
            Environment.GetEnvironmentVariable(Constants.PLAYFAB_TITLE_ID, EnvironmentVariableTarget.Process);

        public static string SecretKey =>
            Environment.GetEnvironmentVariable(Constants.PLAYFAB_DEV_SECRET_KEY,
                EnvironmentVariableTarget.Process);

        /// <summary>
        /// PlayFab settings based on Azure environment variables·
        /// </summary>
        private static readonly PlayFabApiSettings FabSettingApi = new PlayFabApiSettings
        {
            TitleId = TitleId,
            DeveloperSecretKey = SecretKey
        };

        #endregion

        #region singleton

        private static PlayFabServerInstanceAPI _fabServerApi;

        public static PlayFabServerInstanceAPI PFabServerApi =>
            _fabServerApi ??= new PlayFabServerInstanceAPI(FabSettingApi);

        private static PlayFabAdminInstanceAPI _fabAdminAPI;

        public static async Task<PlayFabAdminInstanceAPI> PFabAdminAPIAsync()
        {
            if (_fabAdminAPI == null)
            {
                var auth = await GetServerAuthContextAsync();
                _fabAdminAPI = new PlayFabAdminInstanceAPI(FabSettingApi, auth);
            }
            return _fabAdminAPI;
        }

        #endregion

        #region internal context

        private static async Task<PlayFabAuthenticationContext> GetServerAuthContextAsync()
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

        #endregion


        public static async Task<AzFExecuteResult<string>> GetRawInternalTitleDataAsync(string titleKey)
        {
            var request = new GetTitleDataRequest
            {
                Keys = new List<string>() { titleKey }
            };
            var result = await PFabServerApi.GetTitleInternalDataAsync(request);
            if (result.Error != null)
            {
                return ErrorHandler.ThrowError<string>(result.Error);
            }

            var data = result.Result.Data;
            var rawData = data.TryGetValue(titleKey, out var value) ? value : string.Empty;
            return new AzFExecuteResult<string>()
            {
                Result = rawData
            };
        }
    }
}