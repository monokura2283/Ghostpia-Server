using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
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
        var petEntityObjects = new List<PetEntityObject>();

        pets?.ForEach(pet => { petEntityObjects.Add(pet.ToPetEntityObject()); });

        var result = new AzfAllUserPetsResult()
        {
            ProfileId = request.ProfileId,
            Pets = petEntityObjects
        };
        return result;
    }

    public static async Task<AzFExecuteResult<List<PetServerEntity>>> GetAllPetsFromUser(
        PlayFab.ProfilesModels.EntityKey entityKey, ILogger log)
    {
        var executeResult =
            await Profile.GetProfileEntityData<PetEntityData>(entityKey, EntityDataType.PetEntityDataKey);
        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<ObjectResult>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        return new AzFExecuteResult<List<PetServerEntity>>()
        {
            Result = executeResult.Result?.Pets
        };
    }

    /// <summary>
    ///   Get all pets entity objects for client
    /// </summary>
    /// <param name="entityKey"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzFExecuteResult<List<PetEntityObject>>> GetAllPetsEntityObjectsAsync(
        PlayFab.ProfilesModels.EntityKey entityKey, ILogger log)
    {
        var executeResult = await GetAllPetsFromUser(entityKey, log);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<List<PetEntityObject>>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        var pets = executeResult.Result;
        var petEntityObjects = new List<PetEntityObject>();

        pets?.ForEach(pet => { petEntityObjects.Add(pet.ToPetEntityObject()); });

        return new AzFExecuteResult<List<PetEntityObject>>()
        {
            Result = petEntityObjects
        };
    }


    /// <summary>
    ///  Set pet data to entity object 
    /// </summary>
    /// <param name="entityKey"></param>
    /// <param name="dataObject"></param>
    /// <returns></returns>
    public static async Task<AzFExecuteResult<PlayFabResult<SetObjectsResponse>>> SetPetDataAsync(
        PlayFab.ProfilesModels.EntityKey entityKey, PetEntityData dataObject)
    {
        var executeRes = await Profile.SetEntityObjectData(entityKey, EntityDataType.PetEntityDataKey,
            dataObject);
        return executeRes;
    }
}