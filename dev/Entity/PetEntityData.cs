using System.Collections.Generic;
using dev.Entity;

namespace Uholumin.Ghostmon;

public class PetEntityData : SeverEntityData
{
    public List<PetServerEntity> Pets;
}


public class PetServerEntity
{
    public string PetGameId; // unique in game 
    public string PetTableId; // lookup in table
    public List<string> Abilities;
    //-- used in server
    public string WalletAddress;
}