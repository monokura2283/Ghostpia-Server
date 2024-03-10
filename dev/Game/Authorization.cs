using System;
using System.Net.Http;
using System.Threading.Tasks;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.Plugins.CloudScript;
using PlayFab.ServerModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon
{
    /// <summary>
    ///  Authorization Module 
    /// </summary>
    public static class AuthorizationModule
    {
        [FunctionName(AFunctions.PostAuthMethod)]
        public static async Task<dynamic> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.Get<AzFPostLoginRequest>();

    
            var displayName = string.Empty;


            var apiSettings = new PlayFabApiSettings
            {
                TitleId =
                    Environment.GetEnvironmentVariable("PLAYFAB_TITLE_ID",
                        EnvironmentVariableTarget.Process),
                DeveloperSecretKey =
                    Environment.GetEnvironmentVariable("PLAYFAB_DEV_SECRET_KEY", EnvironmentVariableTarget.Process),
            };

            var serverApi = new PlayFabServerInstanceAPI(apiSettings);

            // The profile of the entity specified in the 'ExecuteEntityCloudScript' request.
            // Defaults to the authenticated entity in the X-EntityToken header.
            var entityProfile = context.CallerEntityProfile;

            // var api = new PlayFabDataInstanceAPI(
            //     new PlayFabApiSettings
            //     {
            //         TitleId = context.TitleAuthenticationContext.Id
            //     },
            //     new PlayFabAuthenticationContext
            //     {
            //         EntityToken = context.TitleAuthenticationContext.EntityToken
            //     }
            // );
            //
            //
            //
            //
            //
            //
            
            var accountRequest = new GetUserAccountInfoRequest
            {
                PlayFabId = request.ProfileID
            };
            var getAccountInfoResult =
                await serverApi.GetUserAccountInfoAsync(accountRequest);
            if (getAccountInfoResult.Error == null)
            {
                var titleInfo = getAccountInfoResult.Result.UserInfo.TitleInfo;
                displayName = titleInfo.DisplayName;
            }

            // if display name is empty, set a random name
            if (displayName.IsNullOrEmpty())
            {
                var randomNick = ProfileNameHelper.GenerateNickname();
                var nameResult =
                    await ProfileModule.UpdateUserTitleDisplayNameAsync(request.ProfileID, $"Test-{randomNick}");
                if (nameResult.Error != null)
                {
                    return ErrorHandler.ThrowError(nameResult.Error);
                }
                displayName = nameResult.Result.DisplayName;
            }

            // var apiResult = await api.SetObjectsAsync(
            //     new SetObjectsRequest
            //     {
            //         Entity = new EntityKey
            //         {
            //             Id = entityProfile.Entity.Id,
            //             Type = entityProfile.Entity.Type
            //         },
            //         Objects = new List<SetObject>
            //         {
            //             new SetObject
            //             {
            //                 ObjectName = "obj1",
            //                 DataObject = new
            //                 {
            //                     foo = "some server computed value",
            //                     prop1 = "bar"
            //                 }
            //             }
            //         }
            //     });


            var result = new AzFPostLoginResult()
            {
                ProfileID = request.ProfileID,
                DisplayName = displayName,
            };

            return result;
        }
    }
}