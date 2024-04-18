using System.Collections.Generic;
using System.Linq;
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
using PlayFab.EconomyModels;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;
using EntityKey = PlayFab.EconomyModels.EntityKey;

namespace Uholumin.Ghostmon.Pet;

public class PetModule : BaseAzureModule
{
    #region triggers

    [FunctionName(AFunctions.GetAllUsersPets)]
    public static async Task<dynamic> GetAllUsersPetsTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfProfileIdRequest>();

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
            return ErrorHandler.ThrowError<AzfAllUserPetsResult>(executeResult.Error);
        }

        var pets = executeResult.Result?.Pets;
        log.LogInformation($" Received pets: {pets?.Count}");

        var petEntityObjects = new List<PetEntityObject>();

        pets?.ForEach(pet => { petEntityObjects.Add(pet.ToClientObject()); });

        var result = new AzfAllUserPetsResult()
        {
            ProfileId = request.ProfileId,
            Pets = petEntityObjects
        };
        return result;
    }


    [FunctionName(AFunctions.UsePetItemMethod)]
    public static async Task<dynamic> UsePetItemToPetTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfUsePetItemRequest>();

        var entityProfile = context.CallerEntityProfile;
        var entityToken = context.TitleAuthenticationContext.EntityToken;
        var entityKey = entityProfile.Entity;
        var titleId = context.TitleAuthenticationContext.Id;

        #region prepare data

        // --- check request
        if (request.ItemFriendlyId.IsNullOrEmpty())
        {
            return ErrorHandler.InvalidRequest<AzfUsePetItemResult>();
        }

        if (request.Amount <= 0)
        {
            return ErrorHandler.InvalidRequest<AzfUsePetItemResult>();
        }

        if (request.PetGameId.IsNullOrEmpty())
        {
            return ErrorHandler.InvalidRequest<AzfUsePetItemResult>();
        }

        if (ItemLookupDatabase.TryGetValue(request.ItemFriendlyId, out var itemData) == false)
        {
            return ErrorHandler.ItemNotFound<AzfUsePetItemResult>();
        }

        // get users pet data
        var executeResult = await GetAllPetsFromUser(request.ProfileId, log);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfAllUserPetsResult>(executeResult.Error);
        }

        var pets = executeResult.Result?.Pets.ToDictionary(k => k.PetGameId, v => v);

        if (pets == null || pets.TryGetValue(request.PetGameId, out var pet) == false)
        {
            return ErrorHandler.PetNotFound<AzfUsePetItemResult>();
        }

        #endregion

        // --- use item

        // consume item
        var operation = EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Subtract,
                                                                   new InventoryItemReference()
                                                                   {
                                                                       AlternateId =
                                                                           EconomicSystemConstants.GetAlternateId(
                                                                               request.ItemFriendlyId)
                                                                   }, request.Amount);

        // execute the operation
        var operationResult =
            await EconomicHandler.OperateInventoryItemByFriendlyId(new EntityKey()
            {
                Id = entityProfile.Entity.Id,
                Type = entityProfile.Entity.Type
            }, operation, log);

        if (operationResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfUsePetItemResult>(operationResult.Error);
        }

        // add item function to pet

        var tableId = request.ItemFriendlyId.Split("_")[1];
        var petItemData = ConfigHandler.Tables.TbPetItem.GetOrDefault(tableId);

        if (petItemData == null)
        {
            return ErrorHandler.DataTableNotFound<AzfUsePetItemResult>();
        }

        pet.Bound += petItemData.BondIncrease;
        pets[pet.PetGameId] = pet;
        executeResult.Result.Pets = pets.Values.ToList();
        var setResult = await SetGamePetsAsync(request.ProfileId, executeResult.Result);
        if (setResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfUsePetItemResult>(setResult.Error);
        }

        log?.LogInformation($"Pet Item Used Successfully. {pet.ToClientObject().PetBond}");

        return new AzfExecuteResult<AzfUsePetItemResult>()
        {
            Result = new AzfUsePetItemResult()
            {
                IsSuccess = true,
                UpdatedPetInfo = pet.ToClientObject()
            }
        };
    }

    #endregion


    /// <summary>
    ///  get pet infos from user player data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<PetPlayerDataInfo>> GetAllPetsFromUser(
        string playFabId, ILogger log)
    {
        log?.LogInformation("Get All Pets From User");
        var executeResult =
            await PlayerDataHandler.GetUserInternalDataByKey<PetPlayerDataInfo>(playFabId,
                PlayerDataConstants.UserPetsInternalDataInfo);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<PetPlayerDataInfo>(executeResult.Error.NetworkErrorCode,
                                                              executeResult.Error.Message);
        }

        return executeResult;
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

        var pets = executeResult.Result?.Pets;
        var petEntityObjects = new List<PetEntityObject>();

        pets?.ForEach(pet => { petEntityObjects.Add(pet.ToClientObject()); });

        return new AzfExecuteResult<List<PetEntityObject>>()
        {
            Result = petEntityObjects
        };
    }


    #region wallet pet

    /// <summary>
    ///  get pet infos from user player data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<WalletPetDataInfo>> GetWalletPetsDataFromUser(
        string playFabId, ILogger log)
    {
        log?.LogInformation("Get wallet pet ");
        var executeResult =
            await PlayerDataHandler.GetUserInternalDataByKey<WalletPetDataInfo>(playFabId,
                PlayerDataConstants.WalletPetsInternalDataInfo);

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<WalletPetDataInfo>(executeResult.Error);
        }

        return executeResult;
    }

  

    #endregion


    /// <summary>
    ///  Set pet data to player internal data
    /// </summary>
    /// <param name="profileId"></param>
    /// <param name="dataInfoObject"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetGamePetsAsync(
        string profileId, PetPlayerDataInfo dataInfoObject)
    {
        var executeRes = await PlayerDataHandler.UpdateUserInternalDataAsync(profileId,
                                                                             PlayerDataUtil.CreatePlayerDataObject(
                                                                                 PlayerDataConstants
                                                                                     .UserPetsInternalDataInfo,
                                                                                 dataInfoObject));
        return executeRes;
    }

    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetWalletPetsAsync(
        string profileId, WalletPetDataInfo dataInfoObject, ILogger logger)
    {
        var executeRes = await PlayerDataHandler.UpdateUserInternalDataAsync(profileId,
                                                                             PlayerDataUtil.CreatePlayerDataObject(
                                                                                 PlayerDataConstants
                                                                                     .UserPetsInternalDataInfo,
                                                                                 dataInfoObject));
        return executeRes;
    }
}