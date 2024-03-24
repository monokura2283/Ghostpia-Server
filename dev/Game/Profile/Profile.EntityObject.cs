using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using Uholumin.Models;
using EntityKey = PlayFab.ProfilesModels.EntityKey;

namespace Uholumin.Ghostmon;

/// <summary>
///  Profile Module for Entity Object
/// </summary>
public partial class Profile
{
    /// <summary>
    ///  Get Profile Entity Data by EntityKey
    /// </summary>
    /// <param name="entityKey"></param>
    /// <param name="eDataType"></param>
    /// <typeparam name="TEntityData"></typeparam>
    /// <returns></returns>
    public static async Task<AzFExecuteResult<TEntityData>> GetProfileEntityData<TEntityData>(EntityKey entityKey,
        EntityDataType eDataType)
        where TEntityData : SeverEntityData
    {
        var executeResult = await GetEntityObjectData(entityKey, ProfileConstants.GetEntityDataKey(eDataType));

        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<TEntityData>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        // process data
        var objResult = executeResult.Result;
        if (objResult is not { DataObject: not null }) return new AzFExecuteResult<TEntityData>();
        var json = objResult.DataObject.ToString();
        var severEntityData = JsonConvert.DeserializeObject<TEntityData>(json);
        return new AzFExecuteResult<TEntityData>
        {
            Result = severEntityData
        };
    }

    // get pet entity
    public static async Task<AzFExecuteResult<PetEntityData>> GetPetEntity(EntityKey entityKey)
    {
        var executeResult = await GetEntityObjectData(entityKey, ProfileConstants.PetEntityDataKey);
        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<PetEntityData>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        // process data
        var objResult = executeResult.Result;
        if (objResult is not { DataObject: not null }) return new AzFExecuteResult<PetEntityData>();
        var json = objResult.DataObject.ToString();
        var profileEntity = JsonConvert.DeserializeObject<PetEntityData>(json);
        return new AzFExecuteResult<PetEntityData>
        {
            Result = profileEntity
        };
    }
    
    /// <summary>
    /// get profile entity data 
    /// </summary>
    /// <param name="entityKey"></param>
    /// <returns></returns>
    public static async Task<AzFExecuteResult<ProfileServerEntityData>> GetProfileEntityAsync(EntityKey entityKey)
    {
        var executeResult = await GetEntityObjectData(entityKey, ProfileConstants.ProfileEntityDataKey);
        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<ProfileServerEntityData>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        // process data
        var objResult = executeResult.Result;
        if (objResult is not { DataObject: not null }) return new AzFExecuteResult<ProfileServerEntityData>();
        var json = objResult.DataObject.ToString();
        var profileEntity = JsonConvert.DeserializeObject<ProfileServerEntityData>(json);
        return new AzFExecuteResult<ProfileServerEntityData>
        {
            Result = profileEntity
        };
    }
    


    private static async Task<AzFExecuteResult<ObjectResult>> GetEntityObjectData(EntityKey entityKey,
        string objectDataKey)
    {
        var api = await GetFabDataApiAsync();
        var getRequest = new GetObjectsRequest
            { Entity = new PlayFab.DataModels.EntityKey { Id = entityKey.Id, Type = entityKey.Type } };
        var objects = await api.GetObjectsAsync(getRequest);

        if (objects.Error != null)
        {
            return ErrorHandler.ThrowError<ObjectResult>(objects.Error);
        }

        var dataObjects = objects.Result.Objects;
        dataObjects.TryGetValue(objectDataKey, out var objResult);
        return new AzFExecuteResult<ObjectResult>() { Result = objResult };
    }

    public static async Task<Dictionary<string, ObjectResult>> GetAllEntityObjectData(EntityKey entityKey)
    {
        var api = await GetFabDataApiAsync();
        var getRequest = new GetObjectsRequest
            { Entity = new PlayFab.DataModels.EntityKey { Id = entityKey.Id, Type = entityKey.Type } };
        var objects = await api.GetObjectsAsync(getRequest);

        return objects.Error != null
            ? (Dictionary<string, ObjectResult>)ErrorHandler.ThrowError<Dictionary<string, ObjectResult>>(objects.Error)
            : objects.Result.Objects;
    }


    public static async Task<AzFExecuteResult<PlayFabResult<SetObjectsResponse>>> SetEntityObjectData(
        EntityKey entityKey,
        EntityDataType entityDataType, object data)
    {
        return await SetEntityObjectData(entityKey, ProfileConstants.GetEntityDataKey(entityDataType), data);
    }

    /// <summary>
    ///  Set Entity Object Data
    /// </summary>
    /// <param name="entityKey"></param>
    /// <param name="objectDataKey"></param>
    /// <param name="data"></param>
    /// <returns></returns>
    private static async Task<AzFExecuteResult<PlayFabResult<SetObjectsResponse>>> SetEntityObjectData(
        EntityKey entityKey, string objectDataKey,
        object data)
    {
        var api = await GetFabDataApiAsync();
        var updateRequest = new SetObjectsRequest
        {
            Entity = new PlayFab.DataModels.EntityKey { Id = entityKey.Id, Type = entityKey.Type },
            Objects = new List<SetObject>
            {
                new()
                {
                    ObjectName = objectDataKey,
                    DataObject = data
                }
            }
        };
        var updateResult = await api.SetObjectsAsync(updateRequest);
        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<PlayFabResult<SetObjectsResponse>>(updateResult.Error);
        }

        return new AzFExecuteResult<PlayFabResult<SetObjectsResponse>>() { Result = updateResult };
    }
}