using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Pet;

public class PetModule : BaseAzureModule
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
        var request = context.GetRequest<AzfBaseRequest>();

        var entityProfile = context.CallerEntityProfile;
        var entityToken = context.TitleAuthenticationContext.EntityToken;
        var entityKey = entityProfile.Entity;
        var titleId = context.TitleAuthenticationContext.Id;

        // log.LogInformation($"objResult Data Object is null: {objResult.DataObject == null}");
        // log.LogInformation($"objResult Data string is null: {objResult.EscapedDataObject}");
        // log.LogInformation($"profileEntity Data string is null: {profileEntity == null}");

        var executeResult = await GetAllPetsFromUser(request.ProfileId, log);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfAllUserPetsResult>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        var pets = executeResult.Result;
        var petEntityObjects = new List<PetEntityObject>();

        pets?.ForEach(pet => { petEntityObjects.Add(pet.ToClientObject()); });

        var result = new AzfAllUserPetsResult()
        {
            ProfileId = request.ProfileId,
            Pets = petEntityObjects
        };
        return result;
    }

    /// <summary>
    ///  get pet infos from user player data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<List<PetServerEntity>>> GetAllPetsFromUser(
        string playFabId, ILogger log)
    {
        var executeResult =
            await PlayerDataHandler.GetUserInternalDataByKey<PetPlayerDataInfo>(playFabId,
                PlayerDataConstants.UserPetsInternalDataInfo);
        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<ObjectResult>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        return new AzfExecuteResult<List<PetServerEntity>>()
        {
            Result = executeResult.Result?.Pets
        };
    }

    /// <summary>
    ///   Get all pets entity objects for client
    /// </summary>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<List<PetEntityObject>>> GetClientPetObjectsAsync(
        string playFabId, ILogger log)
    {
        var executeResult = await GetAllPetsFromUser(playFabId, log);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<List<PetEntityObject>>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        var pets = executeResult.Result;
        var petEntityObjects = new List<PetEntityObject>();

        pets?.ForEach(pet => { petEntityObjects.Add(pet.ToClientObject()); });

        return new AzfExecuteResult<List<PetEntityObject>>()
        {
            Result = petEntityObjects
        };
    }


    /// <summary>
    ///  Set pet data to player internal data
    /// </summary>
    /// <param name="profileId"></param>
    /// <param name="dataInfoObject"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetPetPlayerDataAsync(
        string profileId, PetPlayerDataInfo dataInfoObject)
    {
        var executeRes = await PlayerDataHandler.UpdateUserInternalDataAsync(profileId,
            PlayerDataUtil.CreatePlayerDataObject(PlayerDataConstants.UserPetsInternalDataInfo, dataInfoObject));
        return executeRes;
    }
}