using System.Threading.Tasks;
using dev.Utils;
using PlayFab.EconomyModels;
using Uholumin.Models;
using EntityKey = PlayFab.ProfilesModels.EntityKey;

namespace Uholumin.Ghostmon
{
    public class CurrencyHandler : BaseAzureModule
    {
        public static string GetCurrencyItemIdByKey(string key)
        {
            return EconomicUtil.GetEconomicItemId(key);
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
            EGameFabResType currencyType, int amount)
        {
            
            await EconomicHandler.OperateInventoryItemByFriendlyId(
                new PlayFab.EconomyModels.EntityKey() {Id = entityKey.Id, Type = entityKey.Type},
                EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Add,
                                                           new InventoryItemReference
                                                           {
                                                               AlternateId =
                                                                   EconomicSystemConstants.GetAlternateId(currencyType)
                                                           }, amount), null);
        
            return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                                                                           StaticsConstants.GetStatisticName(
                                                                               currencyType), amount);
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
            EGameFabResType currencyType, int amount)
        {
            await EconomicHandler.OperateInventoryItemByFriendlyId(
                new PlayFab.EconomyModels.EntityKey() {Id = entityKey.Id, Type = entityKey.Type},
                EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Subtract,
                                                           new InventoryItemReference()
                                                           {
                                                               AlternateId =
                                                                   EconomicSystemConstants.GetAlternateId(currencyType)
                                                           }, amount), null);
            return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                                                                           StaticsConstants.GetStatisticName(
                                                                               currencyType), amount);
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
            EGameFabResType currencyType, int amount)
        {
            if (currencyType == EGameFabResType.GameSpiritualPower)
            {
                return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                                                                               StaticsConstants.GetStatisticName(
                                                                                   currencyType), amount);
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