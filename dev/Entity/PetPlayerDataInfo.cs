using System.Collections.Generic;
using dev.Entity;
using dev.Interface;
using Newtonsoft.Json;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public class PetPlayerDataInfo
{
    public List<PetServerEntity> Pets = new();

    /// <summary>
    ///  get pet by pet game id dictionary
    /// </summary>
    /// <returns></returns>
    public Dictionary<string, PetServerEntity> GetDictionary()
    {
        var dict = new Dictionary<string, PetServerEntity>();
        foreach (var pet in Pets)
        {
            dict[pet.PetGameId] = pet;
        }

        return dict;
    }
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

    public bool IsInTeam; // is in travel
    public float Bound;
    public int CurrentLevel;

    //-- used in server
    public string WalletAddress;

    public PetEntityObject ToClientObject()
    {
        return new PetEntityObject
        {
            PetGameId = PetGameId,
            PetTableId = PetTableId,
            IsInTeam = IsInTeam,
            PetBond = Bound,
            BondLevel = CurrentLevel
        };
    }
    
    [JsonIgnore] public cfg.CfgPet PetData => ConfigHandler.Tables.TbPet.GetOrDefault(PetTableId);

}