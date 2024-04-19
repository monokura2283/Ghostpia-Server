using System.Collections.Generic;
using dev.Entity;
using dev.Interface;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PetPlayerDataInfo
{
    public List<PetServerEntity> Pets = new();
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
    /// <summary>
    ///  read from wallet request
    /// </summary>
    public string BoundWalletPetId;

    public int Exp;             // experience
    public bool IsInTeam;       // is in travel
    public float Bound;
    public List<string> Abilities = new();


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