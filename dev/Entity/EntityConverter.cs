using Uholumin.Ghostmon;
using Uholumin.Models;

namespace dev.Entity
{
    public static class EntityConverter
    {
        public static PetServerEntity ToServerEntity(this PetEntityObject petEntityObject)
        {
            return new PetServerEntity
            {
                PetGameId = petEntityObject.PetGameId,
                PetTableId = petEntityObject.PetTableId,
                WalletAddress = string.Empty
            };
        }

        public static PetEntityObject ToPetEntityObject(this PetServerEntity petServerEntity)
        {
            return new PetEntityObject
            {
                PetGameId = petServerEntity.PetGameId,
                PetTableId = petServerEntity.PetTableId,
            };
        }
    }
}