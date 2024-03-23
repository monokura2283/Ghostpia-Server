using dev.Interface;
using Uholumin.Models;

namespace dev.Entity
{
    public class CurrencyPack : IToClientObject<CurrencyPackObject>
    {
        public string CurrencyType;
        public int Amount;

        public CurrencyPackObject ToClientObject()
        {
            return new CurrencyPackObject
            {
                CurrencyType = CurrencyType,
                Amount = Amount
            };
        }
    }
}