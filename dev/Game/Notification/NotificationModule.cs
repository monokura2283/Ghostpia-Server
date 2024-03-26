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

    #endregion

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