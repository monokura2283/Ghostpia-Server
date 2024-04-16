using dev.Interface;
using Uholumin.Ghostmon;

namespace Uholumin.Models;

/// <summary>
///   Partial class for PetEntityObject - convert logic 
/// </summary>
public partial class PetEntityObject : IToServerEntity<PetServerEntity>
{
    public PetServerEntity ToServerEntity()
    {
        return new PetServerEntity
        {
            PetGameId = PetGameId,
            PetTableId = PetTableId,
            WalletAddress = string.Empty,
            IsInTeam = false
        };
    }
}