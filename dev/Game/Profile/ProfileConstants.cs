
using System;

namespace Uholumin.Ghostmon;

public class ProfileConstants
{
    // Profile Entity Data
    public const string PetEntityDataKey = "PetEntityData";

    // Profile Statistic Names
    public const string GoldStatisticName = "ST_GoldCoin";
    public const string SPowerStatisticName = "ST_SPower";
    public const string ActionPointStatisticName = "ST_ActionPoint";

    public const string DailyLoginRewardStatisticName = "ST_DailyLoginReward";

    public enum EntityDataType
    {
        PetEntityDataKey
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
}