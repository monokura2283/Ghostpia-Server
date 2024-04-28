using System;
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
using Uholumin.Ghostmon.Experience;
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

        // check if the last used time is today, if yes, return error.
        if (pet.LastUsedItemTime.Date == DateTime.UtcNow.Date)
        {
            return ErrorHandler.ThrowError<AzfUsePetItemResult>(NetworkErrorCode.HasFedFood);
        }

        var itemTableId = EconomicUtil.GetTableId(request.ItemFriendlyId);
        var petItemData = ConfigHandler.Tables.TbPetItem.GetOrDefault(itemTableId);
        if (petItemData == null)
        {
            return ErrorHandler.DataTableNotFound<AzfUsePetItemResult>();
        }

        // consume item
        var operation = await EconomicHandler.AddOrConsumeItemAsync(entityProfile.Entity.Id, entityProfile.Entity.Type,
            request.ItemFriendlyId,
            EconomicHandler.OperationType.Subtract,
            request.Amount, log);

        if (operation.Error != null)
        {
            return ErrorHandler.ThrowError<AzfUsePetItemResult>(operation.Error);
        }

        // calculate inhome bond modifier
        var inHomeModifier = 0f;

        if (!pet.IsInTeam)
        {
            if (pet.PetData != null &&
                pet.PetData.UnlockAbilityIdList.TryGetValue(pet.CurrentBoundLevel, out var unlockId))
            {
                var unlockData = ConfigHandler.Tables.TbPetUnlockAbility.GetOrDefault(unlockId);
                if (unlockData != null)
                {
                    var abilityIdList = unlockData.AbilityIdList;

                    inHomeModifier = abilityIdList.Sum(abilityId =>
                    {
                        var ability = ConfigHandler.Tables.TbPetAbility.GetOrDefault(abilityId);
                        if (ability != null)
                        {
                            return ability.InsideBondModifier;
                        }

                        return 0;
                    });
                }
            }
        }

        var totalBondVal = (petItemData.BondIncrease * request.Amount) * (1 + inHomeModifier);

        var levelInfo = await ExpModule.AddExpToEntityAsync<AzfAddPetBondExpResult>(request.ProfileId,
            EGhsEntityType.Pet,
            pet.PetGameId, (int)totalBondVal);

        #endregion


        // add item function to pet
        if (levelInfo.Error != null)
        {
            return ErrorHandler.ThrowError<AzfUsePetItemResult>(levelInfo.Error);
        }

        log?.LogInformation($"Pet Item Used Successfully. {pet.ToClientObject().PetBond}");

        // write new pets into player data
        pet.LastUsedItemTime = DateTime.UtcNow;
        var setPetsResult = await SetWithNewestGamePetsAsync(request.ProfileId, pet, log);

        if (setPetsResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfUsePetItemResult>(setPetsResult.Error);
        }

        return new AzfExecuteResult<AzfUsePetItemResult>()
        {
            Result = new AzfUsePetItemResult()
            {
                IsSuccess = true,
                UpdatedPetInfo = levelInfo?.Result?.UpdatedPetInfo,
                AddPetBondExpResult = levelInfo.Result
            }
        };
    }

    #endregion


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


    /// <summary>
    ///  write wallet pet data to player data
    ///  add locked pets to game pets
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="walletPetDataInfo"></param>
    /// <param name="logger"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<PetPlayerDataInfo>> UpdateWalletToGamePets(string playFabId,
        WalletPetDataInfo walletPetDataInfo, ILogger logger)
    {
        if (walletPetDataInfo == null || walletPetDataInfo.WalletPets.IsNullOrEmpty())
        {
            return new AzfExecuteResult<PetPlayerDataInfo>();
        }

        var getGamePets = await GetAllPetsFromUser(playFabId, logger);

        if (getGamePets.Error != null)
        {
            return ErrorHandler.ThrowError<PetPlayerDataInfo>(getGamePets.Error);
        }

        var walletPets = walletPetDataInfo.WalletPets ?? new List<WalletPetEntity>();
        // check if the game pets is null
        getGamePets.Result ??= new PetPlayerDataInfo();
        getGamePets.Result.Pets ??= new List<PetServerEntity>();
        // all locked pets can be put into game pets
        // check if the pet is already in the game pets
        var gamePetsBondIdDic = getGamePets.Result.Pets.ToDictionary(k => k.BoundWalletPetId, v => v);
        // update new locked wallet pets to game pets
        for (int i = 0; i < walletPets.Count; i++)
        {
            var walletPet = walletPets[i];

            // if it is a locked pet, add it to game pets
            if (walletPet.IsLockedInGame && !gamePetsBondIdDic.ContainsKey(walletPet.PetWalletId))
            {
                gamePetsBondIdDic.Add(walletPet.PetWalletId, new()
                {
                    PetGameId = ProfileNameHelper.GenerateNewGuid(),
                    PetTableId = walletPet.PetTableId,
                    BoundWalletPetId = walletPet.PetWalletId,
                    Bound = 0,
                    CurrentBoundLevel = 1,
                    IsInTeam = false
                });
            }
            // if it is not a locked pet, remove it from game pets
            else if (!walletPet.IsLockedInGame && gamePetsBondIdDic.ContainsKey(walletPet.PetWalletId))
            {
                gamePetsBondIdDic.Remove(walletPet.PetWalletId);
            }
        }

        // write game pet info to player data
        getGamePets.Result.Pets = gamePetsBondIdDic.Values.ToList();
        var setGamePets = await SetGamePetsAsync(playFabId, getGamePets.Result);
        if (setGamePets.Error != null)
        {
            return ErrorHandler.ThrowError<WalletPetDataInfo>(setGamePets.Error);
        }

        return new AzfExecuteResult<PetPlayerDataInfo>()
        {
            Result = getGamePets.Result
        };
    }


    [FunctionName(AFunctions.LookWalletPetToGame)]
    public static async Task<dynamic> LockWalletPetTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfLockWalletPetRequest>();

        var entityProfile = context.CallerEntityProfile;
        var entityToken = context.TitleAuthenticationContext.EntityToken;
        var entityKey = entityProfile.Entity;
        var titleId = context.TitleAuthenticationContext.Id;
        var walletPetData = await LockWalletPetsAsync(request.ProfileId, request.WalletPetId, request.Locked, log);
        return walletPetData.Result; // return updated wallet pet data
    }


    public static async Task<AzfExecuteResult<WalletPetDataInfo>> LockWalletPetsAsync(string profileId,
        string walletPetId, bool isLocked,
        ILogger log)
    {
        // get wallet pets from fab server
        var walletPetData = await GetWalletPetsDataFromUser(profileId, log);

        if (walletPetData.Error != null)
        {
            return ErrorHandler.ThrowError<WalletPetDataInfo>(walletPetData.Error);
        }

        var walletPetDic = walletPetData.Result?.WalletPets?.ToDictionary(k => k.PetWalletId, v => v);

        if (walletPetDic == null || !walletPetDic.TryGetValue(walletPetId, out var updatePet))
        {
            return ErrorHandler.PetNotFound<WalletPetDataInfo>();
        }
        //todo add other conditions for lock and unlock

        updatePet.IsLockedInGame = isLocked;
        walletPetDic[walletPetId] = updatePet;
        walletPetData.Result.WalletPets = walletPetDic.Values.ToList();
        var updateOperation = await PetModule.SetWalletPetsAsync(profileId, walletPetData.Result, log);

        if (updateOperation.Error != null)
        {
            return ErrorHandler.ThrowError<WalletPetDataInfo>(updateOperation.Error);
        }

        await UpdateWalletToGamePets(profileId, walletPetData.Result, log);

        return walletPetData;
    }

    #endregion


    #region pet server

    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetWithNewestGamePetsAsync(
        string profileId, PetServerEntity newPet, ILogger logger)
    {
        var allUserPets = await GetAllPetsFromUser(profileId, null);

        if (allUserPets.Error != null)
        {
            return ErrorHandler.ThrowError<UpdateUserDataResult>(allUserPets.Error);
        }

        var petDict = allUserPets.Result.Pets.ToDictionary(k => k.PetGameId, v => v);
        petDict[newPet.PetGameId] = newPet;
        allUserPets.Result.Pets = petDict.Values.ToList();
        var executeRes = await SetGamePetsAsync(profileId, allUserPets.Result);
        return executeRes;
    }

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

    /// <summary>
    ///  get pet infos from user player data
    /// </summary>
    /// <param name="playFabId"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static async Task<AzfExecuteResult<PetPlayerDataInfo>> GetAllPetsFromUser(
        string playFabId, ILogger log = null)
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

    #endregion

    #region wallet pet

    public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetWalletPetsAsync(
        string profileId, WalletPetDataInfo dataInfoObject, ILogger logger)
    {
        var executeRes = await PlayerDataHandler.UpdateUserInternalDataAsync(profileId,
            PlayerDataUtil.CreatePlayerDataObject(
                PlayerDataConstants
                    .WalletPetsInternalDataInfo,
                dataInfoObject));
        return executeRes;
    }

    #endregion
}