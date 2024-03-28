using Newtonsoft.Json;

namespace Uholumin.Models
{
    public abstract class NotificationTemplate
    {
    
    }

    public class RewardNotificationTemplate : NotificationTemplate
    {
        public string Title;
        public string Message;
        public BundledRewardDataObject RewardObject;
    }
}