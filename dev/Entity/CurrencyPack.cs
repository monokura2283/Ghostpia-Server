using dev.Interface;

namespace Uholumin.Models
{
    public partial class CurrencyPackObject : IToClientObject<CurrencyPackObject>
    {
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