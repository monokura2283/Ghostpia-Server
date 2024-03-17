using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.DataModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Pet;

public class PetModule : BaseFunctionModule
{
    [FunctionName(AFunctions.GetAllUsersPets)]
    public static async Task<dynamic> GetAllUsersPetsTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.Get<AzfuncRequest>();

        var entityProfile = context.CallerEntityProfile;
        var entityToken = context.TitleAuthenticationContext.EntityToken;
        var entityKey = entityProfile.Entity;
        var titleId = context.TitleAuthenticationContext.Id;

        // log.LogInformation($"objResult Data Object is null: {objResult.DataObject == null}");
        // log.LogInformation($"objResult Data string is null: {objResult.EscapedDataObject}");
        // log.LogInformation($"profileEntity Data string is null: {profileEntity == null}");

        var executeResult = await GetAllPetsFromUser(entityProfile.Entity, log);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfAllUserPetsResult>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        var pets = executeResult.Result;
        var entityResults = pets.ConvertAll(a => new AzfPetEntityResult()
        {
            PetGameId = a.PetGameId,
            PetTableId = a.PetTableId,
            Abilities = a.Abilities
        }).ToList();

        var result = new AzfAllUserPetsResult()
        {
            ProfileId = request.ProfileId,
            Pets = entityResults
        };
        return result;
    }

    public static async Task<AzFExecuteResult<List<PetServerEntity>>> GetAllPetsFromUser(
        PlayFab.ProfilesModels.EntityKey entityKey, ILogger log)
    {
        var executeResult =
            await Profile.GetProfileEntityData<PetEntityData>(entityKey,
                ProfileConstants.EntityDataType.PetEntityDataKey);
        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<ObjectResult>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        var profileEntity = executeResult.Result;

        return new AzFExecuteResult<List<PetServerEntity>>()
        {
            Result = profileEntity.Pets
        };
    }
}