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
            ActionPoint,
        }

        public static async Task<AzFExecuteResult<Dictionary<string, CurrencyPack>>> GetCurrencyAsync(
            EntityKey entityKey)
        {
            // initialize the result
            var result = new Dictionary<string, CurrencyPack>();
            result[InventoryConstants.CURRENCY_TYPE_GOLD] = new CurrencyPack()
            {
                CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_GOLD),
                Amount = 0
            };
            result[InventoryConstants.CURRENCY_TYPE_SPOWER] = new CurrencyPack()
            {
                CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_SPOWER),
                Amount = 0
            };

            // get the inventory items
            var inventoryItemsResponse =
                await EconomicHandler.GetInventoryItemAsync(new PlayFab.EconomyModels.EntityKey()
                {
                    Id = entityKey.Id, Type = entityKey.Type
                });

            foreach (var item in inventoryItemsResponse.Result.Items)
            {
                switch (item.Id)
                {
                    case InventoryConstants.CURRENCY_TYPE_GOLD:
                        result[InventoryConstants.CURRENCY_TYPE_GOLD] = new CurrencyPack()
                        {
                            CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_GOLD),
                            Amount = item.Amount ?? 0
                        };
                        break;
                    case InventoryConstants.CURRENCY_TYPE_SPOWER:
                        result[InventoryConstants.CURRENCY_TYPE_SPOWER] = new CurrencyPack()
                        {
                            CurrencyType = nameof(InventoryConstants.CURRENCY_TYPE_SPOWER),
                            Amount = item.Amount ?? 0
                        };
                        break;
                }
            }

            return new AzFExecuteResult<Dictionary<string, CurrencyPack>>()
            {
                Result = result
            };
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
                ProfileConstants.GetStatisticName(currencyType),
                -amount);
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