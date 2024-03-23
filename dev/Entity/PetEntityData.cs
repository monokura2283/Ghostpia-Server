using System.Collections.Generic;
using dev.Entity;
using dev.Interface;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PetEntityData : SeverEntityData
{
    public List<PetServerEntity> Pets;
}

public class PetServerEntity : IToClientObject<PetEntityObject>
{
    public string PetGameId; // unique in game 
    public string PetTableId; // lookup in table
    public int Exp; // experience
    public List<string> Abilities = new();
    //-- used in server
    public string WalletAddress;
    public PetEntityObject ToClientObject()
    {
        return new PetEntityObject
        {
            PetGameId = PetGameId,
            PetTableId = PetTableId,
            PetExp = Exp
        };
    }
}