using System.Threading.Tasks;
using PlayFab.EconomyModels;
using Uholumin.Models;
using EntityKey = PlayFab.ProfilesModels.EntityKey;

namespace Uholumin.Ghostmon
{
    public class CurrencyHandler : BaseAzureModule
    {
        public const string GhostCoin = "GhostCoin";
        public const string SpiritualPower = "SpiritualPower";

        public static string GetCurrencyItemIdByKey(string key)
        {
            return key == GhostCoin
                ? "939b0dfd-9516-44a7-b9a1-743f688ececa"
                : "28acf455-7139-411c-890b-7c81b2a75e2c";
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
                            { Type = "FriendlyId", Value = CurrencyConstants.GetFriendlyName(currencyType) }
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
                            { Type = "FriendlyId", Value = CurrencyConstants.GetFriendlyName(currencyType) }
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