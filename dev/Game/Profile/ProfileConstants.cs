using System;

namespace Uholumin.Ghostmon;

public class ProfileConstants
{
    // Profile Entity Data
    public const string PetEntityDataKey = "PetEntityData";
    public const string ProfileEntityDataKey = "ProfileEntityData";

    // Profile Statistic Names
    public const string GoldStatisticName = "ST_GoldCoin";
    public const string SPowerStatisticName = "ST_SPower";
    public const string ActionPointStatisticName = "ST_ActionPoint";

    public const string DailyLoginRewardStatisticName = "ST_DailyLoginReward";

    public enum EntityDataType
    {
        PetEntityDataKey,
        ProfileEntityDataKey
    }


    public static string GetStatisticName(CurrencyHandler.ECurrencyType currencyType)
    {
        switch (currencyType)
        {
            case CurrencyHandler.ECurrencyType.GoldCoin:
                return GoldStatisticName;
            case CurrencyHandler.ECurrencyType.SpiritualPower:
                return SPowerStatisticName;
            case CurrencyHandler.ECurrencyType.ActionPoint:
                return ActionPointStatisticName;
            default:
                throw new ArgumentOutOfRangeException(nameof(currencyType), currencyType, null);
        }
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