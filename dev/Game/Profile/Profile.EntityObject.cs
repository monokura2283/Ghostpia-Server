using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using Uholumin.Models;
using EntityKey = PlayFab.ProfilesModels.EntityKey;

namespace Uholumin.Ghostmon;

/// <summary>
///  Profile Module for Entity Object
/// </summary>
public partial class ProfileModule
{
    public static async Task<AzFExecuteResult<ProfileEntity>> GetProfileEntity(EntityKey entityKey)
    {
        var executeResult = await GetEntityObjectData(entityKey, ProfileConstants.PetEntityDataKey);
        if (executeResult.Error != null)
        {
            return ErrorHandler.ThrowError<ProfileEntity>(executeResult.Error.NetworkErrorCode,
                executeResult.Error.Message);
        }

        // process data
        var objResult = executeResult.Result;
        if (objResult is not { DataObject: not null }) return new AzFExecuteResult<ProfileEntity>();
        var json = objResult.DataObject.ToString();
        var profileEntity = JsonConvert.DeserializeObject<ProfileEntity>(json);
        return new AzFExecuteResult<ProfileEntity>
        {
            Result = profileEntity
        };
    }

    public static async Task<AzFExecuteResult<ObjectResult>> GetEntityObjectData(EntityKey entityKey,
        string objectDataKey)
    {
        var api = await GetFabDataAPIAsync();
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
        var api = await GetFabDataAPIAsync();
        var getRequest = new GetObjectsRequest
            { Entity = new PlayFab.DataModels.EntityKey { Id = entityKey.Id, Type = entityKey.Type } };
        var objects = await api.GetObjectsAsync(getRequest);

        return objects.Error != null
            ? (Dictionary<string, ObjectResult>)ErrorHandler.ThrowError<Dictionary<string, ObjectResult>>(objects.Error)
            : objects.Result.Objects;
    }


    public static async Task<AzFExecuteResult<PlayFabResult<SetObjectsResponse>>> SetEntityObjectData(
        EntityKey entityKey,
        ProfileConstants.EntityDataType entityDataType, object data)
    {
        switch (entityDataType)
        {
            case ProfileConstants.EntityDataType.PetEntityDataKey:
                return await SetEntityObjectData(entityKey, ProfileConstants.PetEntityDataKey, data);
        }

        return new AzFExecuteResult<PlayFabResult<SetObjectsResponse>>();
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
        var api = await GetFabDataAPIAsync();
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