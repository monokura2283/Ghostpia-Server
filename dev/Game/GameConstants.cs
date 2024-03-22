using System;

namespace Uholumin.Ghostmon
{
    public class GameConstants
    {
    }

    public class CurrencyConstants
    {
        public const string GoldCoinFriendlyName = "GC";
        public const string SPowerFriendlyName = "SPP";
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


        public static string GetStatisticName(ECurrencyType currencyType)
        {
            switch (currencyType)
            {
                case ECurrencyType.GoldCoin:
                    return GoldStatisticName;
                case ECurrencyType.SpiritualPower:
                    return SPowerStatisticName;
            }

            return string.Empty;
        }

        public static string GetEntityDataKey(EntityDataType entityDataType)
        {
            return entityDataType switch
            {
                EntityDataType.PetEntityDataKey => PetEntityDataKey,
                EntityDataType.ProfileEntityDataKey => ProfileEntityDataKey,
                _ => throw new ArgumentOutOfRangeException(nameof(entityDataType), entityDataType, null)
            };
        }
    }
}