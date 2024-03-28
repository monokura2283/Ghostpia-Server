using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Modules;
using dev.Server.StorageTable;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon;
using Uholumin.Ghostmon.Reward;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace dev.Game.Notification;

public class NotificationModule : BaseAzureModule
{
    #region triggers

    [FunctionName(AFunctions.GetNotificationsMethod)]
    public static async Task<dynamic> GetNotificationsTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfGetNotificationRequest>();
        var profileId = request.ProfileId;
        var query = request.Request;
        var maxCount = request.MaxCount;
        var category = request.Category;

        var getResult = await GetNotificationsAsync(profileId, query, maxCount, category);
        if (getResult.Error != null)
        {
            return ErrorHandler.ThrowError(getResult.Error);
        }

        return getResult.Result;
    }

    [FunctionName(AFunctions.SendNotificationMethod)]
    public static async Task<dynamic> SendNotificationTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfSendNotificationRequest>();
        var profileId = request.ProfileId;
        var notificationId = request.Id;

        var getResult = await SendNotificationAsync(notificationId, profileId);
        if (getResult.Error != null)
        {
            return ErrorHandler.ThrowError(getResult.Error);
        }

        return getResult.Result;
    }

    [FunctionName(AFunctions.ReadNotificationMethod)]
    public static async Task<dynamic> ReadNotificationTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfIdRequest>();
        var profileId = request.ProfileId;
        var notificationInstanceId = request.Id;

        var readResult = await ReadNotificationAsync(profileId, notificationInstanceId);
        if (readResult.Error != null)
        {
            return ErrorHandler.ThrowError(readResult.Error);
        }

        return readResult.Result;
    }


    [FunctionName(AFunctions.ClaimNotificationRewardMethod)]
    public static async Task<dynamic> ClaimNotificationRewardTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req, ILogger log)
    {
        var context = JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfIdRequest>();
        var profileId = request.ProfileId;
        var notificationInstanceId = request.Id;

        var entityProfile = context.CallerEntityProfile;
        var entityToken = context.TitleAuthenticationContext.EntityToken;
        var entityKey = entityProfile.Entity;
        var titleId = context.TitleAuthenticationContext.Id;

        var readResult = await ClaimNotificationRewardAsync(profileId, notificationInstanceId, entityKey);
        if (readResult.Error != null)
        {
            return ErrorHandler.ThrowError(readResult.Error);
        }

        return readResult.Result;
    }

    #endregion


    public static async Task<AzfExecuteResult<AzfSendNotificationResult>> SendNotificationAsync(
        GhsNotificationObject notification, string toProfileId)
    {
        var getNotificationDataResult = await GetNotificationDataAsync();
        if (getNotificationDataResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfSendNotificationResult>(getNotificationDataResult.Error);
        }

        var notificationsData = getNotificationDataResult.Result;
        // generate instance id
        var instanceId = System.Guid.NewGuid().ToString();
        notification.InstanceId = instanceId;
        // set date creation
        notification.CreatedDate = ServerTimeUtc;

        var ttl = notificationsData.GetTtl();
        var sendResult = await TableNotificationHelper.SendProfileNotificationAsync(toProfileId, notification, ttl);
        if (sendResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfSendNotificationResult>(sendResult.Error);
        }

        return new AzfExecuteResult<AzfSendNotificationResult>()
        {
            Result = new AzfSendNotificationResult
            {
                Notification = notification
            }
        };
    }


    public static async Task<AzfExecuteResult<AzfSendNotificationResult>> SendNotificationAsync(string notificationId,
        string toProfileId)
    {
        var getNotificationDataResult = await GetNotificationDataAsync();
        if (getNotificationDataResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfSendNotificationResult>(getNotificationDataResult.Error);
        }

        var notificationsData = getNotificationDataResult.Result;
        var notificationDictionary = notificationsData.GetNotificationsAsDictionary();
        if (!notificationDictionary.ContainsKey(notificationId))
        {
            return ErrorHandler.NotificationNotFound<AzfSendNotificationResult>();
        }

        var notification = notificationDictionary[notificationId];
        // generate instance id
        var instanceId = System.Guid.NewGuid().ToString();
        notification.InstanceId = instanceId;
        // set date creation
        notification.CreatedDate = ServerTimeUtc;
        // set target
        var target = string.IsNullOrEmpty(toProfileId) ? NotificationTarget.Global : NotificationTarget.Profile;
        notification.Target = target;

        var ttl = notificationsData.GetTtl();
        var sendResult = target == NotificationTarget.Profile
            ? await TableNotificationHelper.SendProfileNotificationAsync(toProfileId, notification, ttl)
            : await TableNotificationHelper.SendGlobalNotificationAsync(notification, ttl);
        if (sendResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfSendNotificationResult>(sendResult.Error);
        }

        return new AzfExecuteResult<AzfSendNotificationResult>()
        {
            Result = new AzfSendNotificationResult
            {
                Notification = notification
            }
        };
    }


    public static async Task<AzfExecuteResult<AzfModifyNotificationResult>> ReadNotificationAsync(string profileId,
        string notificationInstanceId)
    {
        var markResult =
            await TableNotificationHelper.MarkNotificationAsReadAsync(profileId, notificationInstanceId);
        if (markResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfModifyNotificationResult>(markResult.Error);
        }

        var getNotificationResult =
            await TableNotificationHelper.GetProfileNotificationByInstanceIDAsync(profileId, notificationInstanceId);
        if (getNotificationResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfModifyNotificationResult>(getNotificationResult.Error);
        }

        var notification = getNotificationResult.Result;

        return new AzfExecuteResult<AzfModifyNotificationResult>()
        {
            Result = new AzfModifyNotificationResult()
            {
                Notification = notification
            }
        };
    }

    public static async Task<AzfExecuteResult<AzfClaimNotificationRewardResult>> ClaimNotificationRewardAsync(
        string profileId, string notificationInstanceId, PlayFab.ProfilesModels.EntityKey entityKey)
    {
        var getNotificationResult =
            await TableNotificationHelper.GetProfileNotificationByInstanceIDAsync(profileId, notificationInstanceId);
        if (getNotificationResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfClaimNotificationRewardResult>(getNotificationResult.Error);
        }

        var notification = getNotificationResult.Result;
        if (notification.RewardClaimed)
        {
            return ErrorHandler.AlreadyRewarded<AzfClaimNotificationRewardResult>();
        }

        if (!notification.ContainsReward)
        {
            return ErrorHandler.RewardNotFound<AzfClaimNotificationRewardResult>();
        }

        var reward = notification.Rewards;

        var grantRewardResult = await RewardHandler.GrantRewardToProfileAsync(reward, profileId, entityKey);
        if (grantRewardResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfClaimNotificationRewardResult>(grantRewardResult.Error);
        }

        var grantResult = grantRewardResult.Result;

        var markResult =
            await TableNotificationHelper.MarkNotificationAsRewardedAsync(profileId, notificationInstanceId);
        if (markResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfClaimNotificationRewardResult>(markResult.Error);
        }

        notification.RewardClaimed = true;

        return new AzfExecuteResult<AzfClaimNotificationRewardResult>
        {
            Result = new AzfClaimNotificationRewardResult
            {
                RewardResult = grantResult,
                Notification = notification
            }
        };
    }


    // public static async Task<AzfExecuteResult<AzfGetNotificationResult>> SendNotificationAsync(
    //     GhsNotificationObject notification, string toProfileId)
    // {
    // }

    public static async Task<AzfExecuteResult<AzfGetNotificationResult>> GetNotificationsAsync(string profileId,
        NotificationRequest request, int maxCount, string category)
    {
        var getNotificationDataResult = await GetNotificationDataAsync();
        if (getNotificationDataResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetNotificationResult>(getNotificationDataResult.Error);
        }

        var notificationsData = getNotificationDataResult.Result;
        var ttl = -1;
        var notificationsResult = new AzfExecuteResult<List<GhsNotificationObject>>();
        if (request == NotificationRequest.Profile)
        {
            var getLastUpdate = await GetLastUpdateAsync(profileId);
            if (getLastUpdate.Error != null)
            {
                return ErrorHandler.ThrowError<AzfGetNotificationResult>(getLastUpdate.Error);
            }

            var lastUpdate = getLastUpdate.Result.LastUpdateTicks;
            notificationsResult = await TableNotificationHelper.GetProfileNotificationsAsync(profileId, maxCount,
                lastUpdate, ttl);
        }
        else if (request == NotificationRequest.Global)
        {
            notificationsResult = await TableNotificationHelper.GetGlobalNotificationsAsync(maxCount, ttl);
        }

        if (notificationsResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetNotificationResult>(notificationsResult.Error);
        }

        var notificationsList = notificationsResult.Result;


        return new AzfExecuteResult<AzfGetNotificationResult>()
        {
            Result = new AzfGetNotificationResult()
            {
                Notifications = notificationsList
            }
        };
    }

    public static async Task<AzfExecuteResult<AzfGetNotificationLastUpdateResult>> GetLastUpdateAsync(
        string profileId)
    {
        var getProfileDataResult =
            await PlayerDataHandler.GetUserInternalDataByKeys(profileId,
                new List<string>() { PlayerDataHandler.ProfileNotificationUpdate });

        getProfileDataResult.TryGetValue(PlayerDataHandler.ProfileNotificationUpdate, out var rawRecord);

        if (rawRecord == null || string.IsNullOrEmpty(rawRecord.Value))
        {
            return new AzfExecuteResult<AzfGetNotificationLastUpdateResult>
            {
                Result = new AzfGetNotificationLastUpdateResult
                {
                    LastUpdateTicks = null
                }
            };
        }
        else
        {
            var result = long.TryParse(rawRecord.Value, out var date);
            if (result)
            {
                return new AzfExecuteResult<AzfGetNotificationLastUpdateResult>
                {
                    Result = new AzfGetNotificationLastUpdateResult
                    {
                        LastUpdateTicks = date
                    }
                };
            }
            else
            {
                return new AzfExecuteResult<AzfGetNotificationLastUpdateResult>
                {
                    Result = new AzfGetNotificationLastUpdateResult
                    {
                        LastUpdateTicks = null
                    }
                };
            }
        }
    }

    public static async Task<AzfExecuteResult<AzfEmptyResult>> SaveLastUpdateAsync(string profileId, DateTime lastDate)
    {
        var rawData = lastDate.Ticks.ToString();
        var saveResult =
            await PlayerDataHandler.UpdateUserInternalDataAsync(profileId, new Dictionary<string, string>()
            {
                { PlayerDataHandler.ProfileNotificationUpdate, rawData }
            });

        if (saveResult.Error != null)
        {
            return ErrorHandler.ThrowError<AzfEmptyResult>(saveResult.Error);
        }

        return new AzfExecuteResult<AzfEmptyResult>
        {
            Result = new AzfEmptyResult()
        };
    }

    private static async Task<AzfExecuteResult<NotificationsData>> GetNotificationDataAsync()
    {
        var dataResult =
            await TitleDataModule.GetInternalTitleDataAsObjectAsync<NotificationsData>(Constants.TitleKeys
                .NotificationsDataKey);
        if (dataResult.Error != null)
        {
            return ErrorHandler.ThrowError<NotificationsData>(dataResult.Error);
        }

        return new AzfExecuteResult<NotificationsData>
        {
            Result = dataResult.Result ?? new NotificationsData()
        };
    }
}