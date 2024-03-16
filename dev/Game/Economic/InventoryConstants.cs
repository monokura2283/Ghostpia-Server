namespace Uholumin.Ghostmon.Economic
{
    public class InventoryConstants
    {
        public const string CURRENCY_TYPE_GOLD = "939b0dfd-9516-44a7-b9a1-743f688ececa";
        public const string CURRENCY_TYPE_SPOWER = "28acf455-7139-411c-890b-7c81b2a75e2c";

        public static string GetCurrencyItemId(CurrencyHandler.ECurrencyType currencyType)
        {
            switch (currencyType)
            {
                case CurrencyHandler.ECurrencyType.GoldCoin:
                    return CURRENCY_TYPE_GOLD;
                case CurrencyHandler.ECurrencyType.SpiritualPower:
                    return CURRENCY_TYPE_SPOWER;
                default:
                    return null;
            }
        }
    }
}