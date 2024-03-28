using System;

namespace Uholumin.Models;

public partial class GhsNotificationObject
{
    public static GhsNotificationObject Build(BundledRewardDataObject bundledRewardData, RewardDelivery rewardDelivery)
    {
        return new GhsNotificationObject
        {
            Id = Guid.NewGuid().ToString(),
            Title = rewardDelivery.NotificationTitle,
            Message = rewardDelivery.NotificationMessage,
            Rewards = bundledRewardData,
            ContainsReward = bundledRewardData == null
        };
    }

    public static GhsNotificationObject Build(RewardNotificationTemplate notificationTemplate)
    {
        return new GhsNotificationObject
        {
            Id = Guid.NewGuid().ToString(),
            Title = notificationTemplate.Title,
            Message = notificationTemplate.Message,
            ContainsReward = notificationTemplate.RewardObject != null,
            Rewards = notificationTemplate.RewardObject,
        };
    }
}