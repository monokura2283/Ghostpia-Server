using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity;
using PlayFab.EconomyModels;
using Uholumin.Ghostmon.Economic;
using Uholumin.Models;
using EntityKey = PlayFab.ProfilesModels.EntityKey;

namespace Uholumin.Ghostmon
{
    public class CurrencyHandler : BaseFunctionModule
    {
        public enum ECurrencyType
        {
            GoldCoin,
            SpiritualPower,
        }

        // ADD CURRENCY
        public static async Task<AzFExecuteResult<AzfUpdateStatisticResult>> AddCurrencyAsync(string profileId,
            EntityKey entityKey,
            ECurrencyType currencyType, int amount)
        {
            await EconomicHandler.OperateInventoryItem(
                new PlayFab.EconomyModels.EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
                EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Add,
                    new InventoryItemReference()
                        { Id = InventoryConstants.GetCurrencyItemId(currencyType) }, amount));
            return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                ProfileConstants.GetStatisticName(currencyType),
                amount);
        }

        // SUBTRACT CURRENCY
        public static async Task<AzFExecuteResult<AzfUpdateStatisticResult>> SubtractCurrencyAsync(string profileId,
            EntityKey entityKey,
            ECurrencyType currencyType, int amount)
        {
            await EconomicHandler.OperateInventoryItem(
                new PlayFab.EconomyModels.EntityKey() { Id = entityKey.Id, Type = entityKey.Type },
                EconomicHandler.GenerateInventoryOperation(EconomicHandler.OperationType.Subtract,
                    new InventoryItemReference()
                        { Id = InventoryConstants.GetCurrencyItemId(currencyType) }, amount));
            return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                ProfileConstants.GetStatisticName(currencyType), amount);
        }


        /// <summary>
        ///   Update the currency statistics of the profile
        /// </summary>
        /// <param name="profileId"></param>
        /// <param name="currencyType"></param>
        /// <param name="amount"></param>
        /// <returns></returns>
        public static async Task<AzFExecuteResult<AzfUpdateStatisticResult>> UpdateProfileCurrencyStatistics(
            string profileId,
            ECurrencyType currencyType, int amount)
        {
            if (currencyType == ECurrencyType.SpiritualPower)
            {
                return await StatisticHandler.UpdateProfileStatisticValueAsync(profileId,
                    ProfileConstants.GetStatisticName(currencyType),
                    amount);
            }

            // other types do not need to be updated
            return new AzFExecuteResult<AzfUpdateStatisticResult>
            {
                Error = null,
                Result = new AzfUpdateStatisticResult()
            };
        }
    }
}