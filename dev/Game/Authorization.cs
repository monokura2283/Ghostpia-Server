using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using PlayFab.ServerModels;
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
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
            var request = context.Get<AzFPostLoginRequest>();

            // basic info
            var profileId = request.ProfileID; // profile id
            var avatarId = string.Empty;

            if (request.NewlyCreated)
            {
                var accountRequest = new GetUserAccountInfoRequest
                {
                    PlayFabId = profileId
                };
                
                var getAccountInfoResult = await PlayFabServerAPI.GetUserAccountInfoAsync(accountRequest);
            }


            // The profile of the entity specified in the 'ExecuteEntityCloudScript' request.
            // Defaults to the authenticated entity in the X-EntityToken header.
            var entityProfile = context.CallerEntityProfile;

            var api = new PlayFabDataInstanceAPI(
                new PlayFabApiSettings
                {
                    TitleId = context.TitleAuthenticationContext.Id
                },
                new PlayFabAuthenticationContext
                {
                    EntityToken = context.TitleAuthenticationContext.EntityToken
                }
            );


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
                ProfileID = profileId,
                DisplayName = $"Test User {entityProfile.DisplayName}, {entityProfile.Entity.Type}",
            };


            return result;
        }
    }
}