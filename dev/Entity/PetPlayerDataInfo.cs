using System.Collections.Generic;
using dev.Entity;
using dev.Interface;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PetPlayerDataInfo
{
    public List<PetServerEntity> Pets;
}

public class PetServerEntity : IToClientObject<PetEntityObject>
{
    /// <summary>
    ///  game fab id
    /// </summary>
    public string PetGameId; // unique in game 

    /// <summary>
    /// data table id
    /// </summary>
    public string PetTableId;

    public int Exp; // experience
    public bool IsInTeam; // is in travel
    public List<string> Abilities = new();
    public float Bound;


    //-- used in server
    public string WalletAddress;

    public PetEntityObject ToClientObject()
    {
        return new PetEntityObject
        {
            PetGameId = PetGameId,
            PetTableId = PetTableId,
            PetExp = Exp,
            IsInTeam = IsInTeam,
            PetBond = Bound,
        };
    }
}