using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.Data.Tables;
using dev.Game.Notification;
using Newtonsoft.Json;
using Uholumin.Ghostmon;
using Uholumin.Models;

namespace dev.Server.StorageTable;

public class TableNotificationHelper
{
    private static readonly string NotificationTableId = "GhostmonNotificationTable";
    private static readonly string ProfileTablePrefix = "notification";

    private static readonly string RawDataKey = "RawData";
    private static readonly string RowKey = "RowKey";
    private static readonly string PartitionKey = "PartitionKey";
    private static readonly string ReadStateKey = "Read";
    private static readonly string RewardStateKey = "Rewarded";


    #region global

    public static async Task<AzfExecuteResult<List<GhsNotificationObject>>> GetGlobalNotificationsAsync(int maxCount,
        int ttl)
    {
        var entityResult = await CosmosTable.GetTopFromTableAsync(NotificationTableId, maxCount, ttl: ttl);
        if (entityResult.Error != null)
        {
            return ErrorHandler.ThrowError<List<GhsNotificationObject>>(entityResult.Error);
        }

        var entities = entityResult.Result ?? new List<TableEntity>();
        var notifications = ParseNotificationFromEntities(entities);

        return new AzfExecuteResult<List<GhsNotificationObject>>()
        {
            Result = notifications
        };
    }



    public static async Task<AzfExecuteResult<AzfEmptyResult>> SendGlobalNotificationAsync(
        GhsNotificationObject notification, int ttl)
    {
        var sendResult = await SendNotificationAsync(NotificationTableId, notification, ttl);
        if (sendResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(sendResult.Error);
        }

        var checkOutDatedResult = await CosmosTable.GetTopFromTableAndDeleteOutDatesAsync(NotificationTableId,
            NotificationsData.MAX_NOTIFICATIONS_LENGTH, ttl);
        if (checkOutDatedResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(checkOutDatedResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>()
        {
            Result = new AzfEmptyResult()
        };
    }

    #endregion

    #region profile player

    
    public static async Task<AzfExecuteResult<List<GhsNotificationObject>>> GetProfileNotificationsAsync(
        string profileID,
        int maxCount, long? lastUpdate, int ttl)
    {
        var sBuilder = new StringBuilder(ProfileTablePrefix);
        sBuilder.Append(profileID);
        var tableID = sBuilder.ToString();

        var topEntityResult = await CosmosTable.GetFirstEntityAsync(NotificationTableId, ttl: ttl);
        if (topEntityResult.Error != null)
        {
            return ErrorHandler.ThrowError<List<GhsNotificationObject>>(topEntityResult.Error);
        }

        var topEntityExist = topEntityResult.Result != null;
        if (topEntityExist)
        {
            var topEntity = topEntityResult.Result;
            var lastNotificationTimestampe = topEntity.Timestamp;
            var lastNotificationDate = lastNotificationTimestampe.GetValueOrDefault().UtcDateTime;
            var checkUpdate = lastUpdate == null || lastNotificationDate.Ticks > (long)lastUpdate;
            if (checkUpdate)
            {
                var getGlobalNotificationResult =
                    await CosmosTable.GetTopFromTableAsync(NotificationTableId, maxCount, ttl: ttl);
                if (getGlobalNotificationResult.Error != null)
                {
                    return ErrorHandler.ThrowError<List<GhsNotificationObject>>(getGlobalNotificationResult.Error);
                }

                var globalNotifications = getGlobalNotificationResult.Result ?? new List<TableEntity>();
                var entitiesToUpdate = lastUpdate == null
                    ? globalNotifications
                    : globalNotifications.Where(x =>
                        x.Timestamp.GetValueOrDefault().UtcDateTime.Ticks > (long)lastUpdate);

                var addEntityTaskList = new List<Task<AzfExecuteResult<Azure.Response>>>();
                foreach (var entity in entitiesToUpdate)
                {
                    var addTask = CosmosTable.AddEntityAsync(tableID, entity, ttl: ttl);
                    addEntityTaskList.Add(addTask);
                }

                await Task.WhenAll(addEntityTaskList);

                // save last update
                var saveResult = await NotificationModule.SaveLastUpdateAsync(profileID, lastNotificationDate);
                if (saveResult.Error != null)
                {
                    return ErrorHandler.ThrowError<List<GhsNotificationObject>>(saveResult.Error);
                }
            }
        }

        var entityResult = await CosmosTable.GetTopFromTableAndDeleteOutDatesAsync(tableID, maxCount, ttl: ttl);
        if (entityResult.Error != null)
        {
            return ErrorHandler.ThrowError<List<GhsNotificationObject>>(entityResult.Error);
        }

        var entities = entityResult.Result ?? new List<TableEntity>();
        var notifications = ParseNotificationFromEntities(entities);

        return new AzfExecuteResult<List<GhsNotificationObject>>
        {
            Result = notifications
        };
    }
    

    #endregion
   
    #region operates

    public static async Task<AzfExecuteResult<AzfEmptyResult>> SendProfileNotificationAsync(string profileId,
        GhsNotificationObject notification, int ttl)
    {
        var sBuilder = new StringBuilder(ProfileTablePrefix).Append(profileId);
        var tableId = sBuilder.ToString();
        var sendResult = await SendNotificationAsync(tableId, notification, ttl);
        if (sendResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(sendResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>()
        {
            Result = new AzfEmptyResult()
        };
    }


    public static async Task<AzfExecuteResult<AzfEmptyResult>> SendNotificationAsync(string tableId,
        GhsNotificationObject notification, int ttl)
    {
        var partitionKey = TicksKey();
        notification.InstanceId = partitionKey;
        var notificationEntity = GetEntityFromNotification(partitionKey, notification);
        var addResult = await CosmosTable.AddEntityAsync(tableId, notificationEntity, ttl: ttl);
        if (addResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(addResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>()
        {
            Result = new AzfEmptyResult()
        };
    }

    public static async Task<AzfExecuteResult<GhsNotificationObject>> GetProfileNotificationByInstanceIDAsync(
        string profileId, string notificationInstanceId)
    {
        var sBuilder = new StringBuilder(ProfileTablePrefix);
        sBuilder.Append(profileId);
        var tableId = sBuilder.ToString();

        var getEntityResult = await CosmosTable.GetEntityAsync(tableId, notificationInstanceId, notificationInstanceId,
            GetNotificationEntityKeys());
        if (getEntityResult.Error != null)
        {
            return ErrorHandler.ThrowError<GhsNotificationObject>(getEntityResult.Error);
        }

        var notificationEntity = getEntityResult.Result;
        var notification = ParseNotificationFromEntity(notificationEntity);

        return new AzfExecuteResult<GhsNotificationObject>()
        {
            Result = notification
        };
    }

    public static async Task<AzfExecuteResult<AzfEmptyResult>> MarkNotificationAsReadAsync(string profileId,
        string notificationInstanceId)
    {
        var sBuilder = new StringBuilder(ProfileTablePrefix);
        sBuilder.Append(profileId);
        var tableID = sBuilder.ToString();

        var updateEntity = new TableEntity();
        updateEntity.PartitionKey = notificationInstanceId;
        updateEntity.RowKey = notificationInstanceId;
        updateEntity[ReadStateKey] = true;

        var upsertResult = await CosmosTable.UpsertEntityAsync(tableID, updateEntity);
        if (upsertResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(upsertResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>
        {
            Result = new AzfEmptyResult { }
        };
    }

    public static async Task<AzfExecuteResult<AzfEmptyResult>> MarkNotificationAsRewardedAsync(string profileID,
        string notificationInstanceID)
    {
        var sBuilder = new StringBuilder(ProfileTablePrefix);
        sBuilder.Append(profileID);
        var tableID = sBuilder.ToString();

        var updateEntity = new TableEntity();
        updateEntity.PartitionKey = notificationInstanceID;
        updateEntity.RowKey = notificationInstanceID;
        updateEntity[RewardStateKey] = true;

        var upsertResult = await CosmosTable.UpsertEntityAsync(tableID, updateEntity);
        if (upsertResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(upsertResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>
        {
            Result = new AzfEmptyResult { }
        };
    }

    public static async Task<AzfExecuteResult<AzfEmptyResult>> RemoveNotificationAsync(string profileId,
        string notificationInstanceId)
    {
        var sBuilder = new StringBuilder(ProfileTablePrefix);
        sBuilder.Append(profileId);
        var tableID = sBuilder.ToString();

        var removeResult =
            await CosmosTable.DeleteEntityAsync(tableID, notificationInstanceId, notificationInstanceId);
        if (removeResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(removeResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>
        {
            Result = new AzfEmptyResult { }
        };
    }

    #endregion

    #region internal

    private static string[] GetNotificationEntityKeys()
    {
        return new string[]
        {
            RowKey,
            PartitionKey,
            RawDataKey,
            ReadStateKey,
            RewardStateKey
        };
    }

    private static List<GhsNotificationObject> ParseNotificationFromEntities(List<TableEntity> entities)
    {
        var notifications = new List<GhsNotificationObject>();
        foreach (var entity in entities)
        {
            var notification = ParseNotificationFromEntity(entity);

            if (notification != null)
            {
                notifications.Add(notification);
            }
        }

        notifications.Sort((x, y) => DateTime.Compare(x.CreatedDate, y.CreatedDate));
        notifications.Reverse();
        return notifications;
    }

    private static GhsNotificationObject ParseNotificationFromEntity(TableEntity entity)
    {
        var instanceID = entity.PartitionKey;
        var rawData = entity.GetString(RawDataKey);
        var readState = entity.GetBoolean(ReadStateKey).GetValueOrDefault();
        var rewardedState = entity.GetBoolean(RewardStateKey).GetValueOrDefault();
        try
        {
            var notification = JsonConvert.DeserializeObject<GhsNotificationObject>(rawData);
            notification.HasRead = readState;
            notification.RewardClaimed = rewardedState;
            notification.InstanceId = instanceID;

            return notification;
        }
        catch
        {
            return null;
        }
    }

    private static TableEntity GetEntityFromNotification(string partitionKey, GhsNotificationObject notification)
    {
        var rawData = JsonConvert.SerializeObject(notification);
        var entity = new TableEntity
        {
            RowKey = partitionKey,
            PartitionKey = partitionKey
        };
        entity[RawDataKey] = rawData;
        return entity;
    }

    public static string TicksKey()
    {
        return (DateTime.MaxValue.Ticks - DateTime.UtcNow.Ticks).ToString("d19");
    }

    public static DateTimeOffset TicksKeyToDateTimeOffset(string ticksKey)
    {
        return new DateTimeOffset(DateTime.MaxValue.Ticks - long.Parse(ticksKey), TimeSpan.Zero);
    }

    #endregion
}