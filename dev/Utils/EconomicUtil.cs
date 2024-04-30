using System;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon;
using Uholumin.Models;

namespace dev.Utils;

public class EconomicUtil
{
    public static string GetEconomicItemId(string friendlyName)
    {
        if (friendlyName.IsNullOrEmpty()) return string.Empty;
        if (ConfigHandler.ItemLookupDatabase.TryGetValue(friendlyName, out var itemId))
        {
            return itemId;
        }

        return string.Empty;
    }

    public static string GetTableId(string friendlyName)
    {
        if (friendlyName.IsNullOrEmpty()) return string.Empty;
        friendlyName = friendlyName.Trim();
        var split = friendlyName.Split('_');
        if (split.Length == 2)
        {
            return split[1];
        }

        return string.Empty;
    }

    public static EGameFabResType GetResType(string friendlyName)
    {
        if (friendlyName.IsNullOrEmpty()) return EGameFabResType.None;
        var split = friendlyName.Split('_');
        if (split.Length == 2)
        {
            // convert string to enum
            return (EGameFabResType)Enum.Parse(typeof(EGameFabResType), split[0]);
        }

        return EGameFabResType.None;
    }

    public static string GetFriendlyName(string resType, string resTableId)
    {
        return $"{resType}_{resTableId}";
    }


    public static AlternateId GetCurrencyAlternateId(EGameFabResType eCurrencyType)
    {
        return new AlternateId()
        {
            Type = EconomicSystemConstants.FriendlyId,
            Value = GetCurrencyFriendlyName(eCurrencyType)
        };
    }

    public static AlternateId GetAlternateId(string itemFriendlyId)
    {
        return new AlternateId()
        {
            Type = EconomicSystemConstants.FriendlyId,
            Value = itemFriendlyId
        };
    }

    public static string GetCurrencyFriendlyName(EGameFabResType eCurrencyType)
    {
        switch (eCurrencyType)
        {
            case EGameFabResType.GhostCoin:
                return EconomicSystemConstants.CurrencyGhostCoinFriendlyName;
            case EGameFabResType.GameSpiritualPower:
                return EconomicSystemConstants.CurrencySpiritualPowerFriendlyName;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(eCurrencyType), eCurrencyType, null);
        }
    }


    public static EGameFabResType GetCurrencyTypeByFriendlyName(string currencyFriendlyName)
    {
        return currencyFriendlyName switch
        {
            EconomicSystemConstants.CurrencyGhostCoinFriendlyName => EGameFabResType.GhostCoin,
            EconomicSystemConstants.CurrencySpiritualPowerFriendlyName => EGameFabResType.GameSpiritualPower,
            _ => throw new System.ArgumentOutOfRangeException(nameof(currencyFriendlyName), currencyFriendlyName,
                null)
        };
    }
}