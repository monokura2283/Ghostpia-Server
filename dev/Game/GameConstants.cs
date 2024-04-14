using System;
using PlayFab.EconomyModels;
using Uholumin.Models;

namespace Uholumin.Ghostmon
{
    public class GameConstants
    {
        // travel team
        public const int TRAVEL_TEAM_TASK_MIN_SIZE = 1;
        public const int TRAVEL_TEAM_MAX_SIZE = 6;

        // food hub hour
        public const int MAX_FOOD_HUB_HOUR = 8;
        public const int PER_PET_CONSUME_GOLD = 5;
        public const int MAX_IN_HOME_PET = 40;
    }

    public class StaticsConstants
    {
        // Profile Statistic Names
        public const string GoldStatisticName = "Static_GoldCoin";
        public const string SPowerStatisticName = "Static_GameSpiritualPower";

        public static string GetStatisticName(EGameFabResType currencyType)
        {
            switch (currencyType)
            {
                case EGameFabResType.GhostCoin:
                    return GoldStatisticName;
                case EGameFabResType.GameSpiritualPower:
                    return SPowerStatisticName;
            }

            return string.Empty;
        }
    }

    public class ProfileConstants
    {
        // Profile Entity Data
        public const string PetEntityDataKey = "PetEntityData";
        public const string ProfileEntityDataKey = "ProfileEntityData";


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

    public class PlayerDataConstants
    {
        public const string MoneyTreeInternalDataInfo = "MoneyTreeDataInfo";
        public const string FoodHubInternalDataInfo = "FoodHubDataInfo";
    }

    public class EconomicSystemConstants
    {
        public const string FriendlyId = "FriendlyId";
        public const string CurrencyGhostCoinFriendlyName = "Currency_GhostCoin";
        public const string CurrencySpiritualPowerFriendlyName = "Currency_SpiritualPower";

        public static string GetCurrencyFriendlyName(EGameFabResType eCurrencyType)
        {
            switch (eCurrencyType)
            {
                case EGameFabResType.GhostCoin:
                    return CurrencyGhostCoinFriendlyName;
                case EGameFabResType.GameSpiritualPower:
                    return CurrencySpiritualPowerFriendlyName;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(eCurrencyType), eCurrencyType, null);
            }
        }

        public static AlternateId GetAlternateId(EGameFabResType eCurrencyType)
        {
            return new AlternateId()
            {
                Type = FriendlyId,
                Value = GetCurrencyFriendlyName(eCurrencyType)
            };
        }

        public static EGameFabResType GetCurrencyTypeByFriendlyName(string currencyFriendlyName)
        {
            return currencyFriendlyName switch
            {
                CurrencyGhostCoinFriendlyName      => EGameFabResType.GhostCoin,
                CurrencySpiritualPowerFriendlyName => EGameFabResType.GameSpiritualPower,
                _ => throw new System.ArgumentOutOfRangeException(nameof(currencyFriendlyName), currencyFriendlyName,
                                                                  null)
            };
        }
    }
}