using System.Collections.Generic;
using System.Linq;
using Uholumin.Models;

namespace dev.Game.Notification
{
    public class NotificationsData
    {
        public const string ALL_CATEGORY = "ALL";
        public const string UNDEFINED_CATEGORY = "undefined";
        public const int MAX_NOTIFICATIONS_LENGTH = 100;
        public List<GhsNotificationObject> NotificationsList;
        public int? NotificationSecondsTTL;


        public void AddNotification(GhsNotificationObject notification)
        {
            NotificationsList = NotificationsList ?? new List<GhsNotificationObject>();
            NotificationsList.Add(notification);
        }

        public void RemoveNotification(GhsNotificationObject notification)
        {
            if (NotificationsList == null)
                return;
            NotificationsList.Remove(notification);
        }

        public List<GhsNotificationObject> GetNotifications()
        {
            NotificationsList = NotificationsList ?? new List<GhsNotificationObject>();
            return NotificationsList;
        }

        public Dictionary<string, GhsNotificationObject> GetNotificationsAsDictionary()
        {
            var notifications = GetNotifications();
            return notifications.ToDictionary(x => x.Id, x => x);
        }

        //todo add ttl control  
        public int GetTtl()
        {
            if (NotificationSecondsTTL == null)
                return -1;
            return (int)NotificationSecondsTTL;
        }

    }
}