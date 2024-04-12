using System.Threading.Tasks;
using dev.Utils;
using PlayFab.EconomyModels;
using Uholumin.Models;
using EntityKey = PlayFab.ProfilesModels.EntityKey;

namespace Uholumin.Ghostmon
{
    public class CurrencyHandler : BaseAzureModule
    {
        private const string CurrencyGhostCoinFriendlyName = "Currency_GhostCoin";
        private const string CurrencySpiritualPowerFriendlyName = "Currency_SpiritualPower";

        public static string GetCurrencyItemIdByKey(string key)
        {
            return EconomicUtil.GetEconomicItemId(key);
        }

        public static string GetFriendlyName(ECurrencyType eCurrencyType)
        {
            switch (eCurrencyType)
            {
                case ECurrencyType.GhostCoin:
                    return CurrencyGhostCoinFriendlyName;
                case ECurrencyType.SpiritualPower:
                    return CurrencySpiritualPowerFriendlyName;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(eCurrencyType), eCurrencyType, null);
            }
        }

        #region operation

        /// <summary>
        /// ADD CURRENCY - By friendly name
        /// </summary>
        /// <param name="profileId"></param>
        /// <param name="entityKey"></param>
        /// <param name="currencyType"></param>
        /// <param name="amount"></param>
        /// <returns></returns>
        public static async Task<AzfExecuteResult<AzfUpdateStatisticResult>> AddCurrencyAsync(string profileId,
            EntityKey entityKey,
            ECurrencyType currencyType, int amount)
        {
            await EconomicHandler.OperateInventoryItem(
                new PlayFab.EconomyModels.EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
                EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Add,
                    new InventoryItemReference
                    {
                        AlternateId = new AlternateId
                            { Type = "FriendlyId", Value = CurrencyHandler.GetFriendlyName(currencyType) }
                    }, amount));
            return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                CurrencyConstants.GetStatisticName(currencyType), amount);
        }

        /// <summary>
        ///  SUBTRACT CURRENCY - By friendly name
        /// </summary>
        /// <param name="profileId"></param>
        /// <param name="entityKey"></param>
        /// <param name="currencyType"></param>
        /// <param name="amount"></param>
        /// <returns></returns>
        public static async Task<AzfExecuteResult<AzfUpdateStatisticResult>> SubtractCurrencyAsync(string profileId,
            EntityKey entityKey,
            ECurrencyType currencyType, int amount)
        {
            await EconomicHandler.OperateInventoryItem(
                new PlayFab.EconomyModels.EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
                EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Subtract,
                    new InventoryItemReference()
                    {
                        AlternateId = new AlternateId
                            { Type = "FriendlyId", Value = CurrencyHandler.GetFriendlyName(currencyType) }
                    }, amount));
            return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                CurrencyConstants.GetStatisticName(currencyType), amount);
        }


        /// <summary>
        ///   Update the currency statistics of the profile
        /// </summary>
        /// <param name="profileId"></param>
        /// <param name="currencyType"></param>
        /// <param name="amount"></param>
        /// <returns></returns>
        public static async Task<AzfExecuteResult<AzfUpdateStatisticResult>> UpdateProfileCurrencyStatistics(
            string profileId,
            ECurrencyType currencyType, int amount)
        {
            if (currencyType == ECurrencyType.SpiritualPower)
            {
                return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                    CurrencyConstants.GetStatisticName(currencyType), amount);
            }

            // other types do not need to be updated
            return new AzfExecuteResult<AzfUpdateStatisticResult>
            {
                Error = null,
                Result = new AzfUpdateStatisticResult()
            };
        }

        #endregion
    }
}