using System;

namespace Uholumin.Ghostmon
{
    public class GameConstants
    {
        public const int TRAVEL_TEAM_TASK_MIN_SIZE = 1;
        public const int TRAVEL_TEAM_MAX_SIZE = 4;
    }

    public class CurrencyConstants
    {
        public const string GoldCoinFriendlyName = "GC";
        public const string SPowerFriendlyName = "SPP";

        public static string GetFriendlyName(ECurrencyType currencyType)
        {
            return currencyType switch
            {
                ECurrencyType.GoldCoin => GoldCoinFriendlyName,
                ECurrencyType.SpiritualPower => SPowerFriendlyName,
                _ => throw new ArgumentOutOfRangeException(nameof(currencyType), currencyType, null)
            };
        }

        public static string GetStatisticName(ECurrencyType currencyType)
        {
            switch (currencyType)
            {
                case ECurrencyType.GoldCoin:
                    return ProfileConstants.GoldStatisticName;
                case ECurrencyType.SpiritualPower:
                    return ProfileConstants.SPowerStatisticName;
            }

            return string.Empty;
        }
    }

    public class ProfileConstants
    {
        // Profile Entity Data
        public const string PetEntityDataKey = "PetEntityData";
        public const string ProfileEntityDataKey = "ProfileEntityData";

        // Profile Statistic Names
        public const string GoldStatisticName = "ST_GoldCoin";

        public const string SPowerStatisticName = "ST_SPower";

        // Daily Login Reward Statistic Name
        public const string DailyLoginRewardStatisticName = "ST_DailyLoginReward";


        public static string GetEntityDataKey(EntityDataType entityDataType)
        {
            return entityDataType switch
            {
                EntityDataType.PetEntityDataKey => PetEntityDataKey,
                EntityDataType.ProfileTeamDataKey => ProfileEntityDataKey,
                _ => throw new ArgumentOutOfRangeException(nameof(entityDataType), entityDataType, null)
            };
        }
    }


    public class InventoryConstants
    {
        public const string GoldCoinStackId = "GoldCoin";
        public const string SpiritualPowerStackId = "SpiritualPower";
    }
}