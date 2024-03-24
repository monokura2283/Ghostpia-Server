using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.ClientModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;
using ListUsersCharactersRequest = PlayFab.ServerModels.ListUsersCharactersRequest;

namespace Uholumin.Ghostmon;

public partial class Profile
{
    [FunctionName(AFunctions.GetCharacterList)]
    public static async Task<dynamic> Run(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfBaseRequest>();


        // Call PlayFab API to get the list of characters for the player
        var charactersRequest = new ListUsersCharactersRequest() { PlayFabId = request.ProfileId };
        var result = await PFabServerApi.GetAllUsersCharactersAsync(charactersRequest);

        if (result.Error != null)
        {
            // If there's an error, return the error message
            return ErrorHandler.ThrowError<AzfCharacterListResult>(result.Error);
        }
        else
        {
            log.LogInformation(
                $"GetCharacterList: {result.Result.Characters.Count} characters found for {request.ProfileId}");

            var response = new AzfCharacterListResult()
            {
                Characters = result.Result.Characters.SwitchNameSpaceList<PlayFab.ServerModels.CharacterResult, CharacterResult>()
            };
            // If successful, return the list of characters
            return response;
        }
    }
}