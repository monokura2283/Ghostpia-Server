using System;
using System.Collections.Generic;
using PlayFab.EconomyModels;
using Uholumin.Models;

namespace Uholumin.Ghostmon
{
    public class GameConstants
    {
        // travel team
        public const int TRAVEL_TEAM_TASK_MIN_SIZE = 1;
        public const int TRAVEL_TEAM_MAX_SIZE = 6;
        public const int SUITCASE_MAX_SIZE = 2;

        // food hub hour
        public const int MAX_FOOD_HUB_HOUR = 8;
        public const int PER_PET_CONSUME_GOLD = 5;
        public const int MAX_IN_HOME_PET = 40;

        // money tree
        public const int MaxMoneyTreeReward = 200;
        public const int CoinPerHour = 20;

        // store count
        // public const int MaxDailyFurnitureStoreCount = 6;
        // public const int MaxDailyTravelItemCount = 3;
        public const int MaxDailyFurnitureStoreCount = 99;
        public const int MaxDailyTravelItemCount = 3;

        // pet count
        public const int MAX_PET_LEVEL = 6;

        public const string START_AREA_ID = "100001";
        public const string MAP_AREA_ID = "Area_001";

        public const float GHOST_COIN_AFTER_TRAVEL_DIVIDER = 5f;
        public const float SPP_AFTER_TRAVEL_DIVIDER = 12f;
        public const float BOND_AFTER_TRAVEL_BASE = 25f;

        //

        public static readonly Dictionary<int, int> PathCountToPathsToSelectMap = new()
        {
            { 5, 1 },
            { 10, 2 },
            { 15, 3 },
            { 20, 4 }
            // 如果有其他情况，可以继续添加
        };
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

    public class PlayerDataConstants
    {
        public const string MoneyTreeInternalDataInfo = "MoneyTreeDataInfo";
        public const string FoodHubInternalDataInfo = "FoodHubDataInfo";
        public const string UserPetsInternalDataInfo = "UserPetsDataInfo";
        public const string WalletPetsInternalDataInfo = "WalletPetsDataInfo";

        public const string TravelRewardInternalDataKey = "TravelRewardDataInfo";
        public const string TravelTeamInternalDataKey = "TravelTeamDataInfo";
        public const string HouseInternalDataKey = "HouseDataInfo";
        public const string ToClaimPostcardDataKey = "ToClaimPostcardData";

        public const string DevLogTravelRouteDataKey = "Dev_TravelRouteDataInfo";
        public const string DevLogTravelTeamDataKey = "Dev_TravelTeamDataInfo";
    }

    public class EconomicSystemConstants
    {
        public const string FriendlyId = "FriendlyId";
        public const string CurrencyGhostCoinFriendlyName = "Currency_GhostCoin";
        public const string CurrencySpiritualPowerFriendlyName = "Currency_SpiritualPower";
    }

    public class DataTableConstants
    {
        public const string SSR_POSTCARD_PREFIX = "4";
        public const string MAP_TRAVEL_ITEM_PREFIX = "4";
        public const string SPHOTO_TRAVEL_ITEM_PREFIX = "8";
        public const string BUS_TICKET_TRAVEL_ITEM_PREFIX = "3";
    }


    public class TitleDataConstants
    {
        public const string GameStoreTitleDataKey = "GameStoreData";
        public const string GameStoreUpdateTime = "GameStoreUpdateTime";
    }
}