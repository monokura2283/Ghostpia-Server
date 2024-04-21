using System.Collections.Generic;
using cfg;
using dev.Interface;
using Newtonsoft.Json;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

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

    /// <summary>
    ///  the ability of the pet in its current level
    /// </summary>
    /// <returns></returns>
    public Dictionary<string, CfgPetAbility> GetPetAbilities()
    {
        if(PetData == null) return new Dictionary<string, CfgPetAbility>();
        
        var abilities = new Dictionary<string, CfgPetAbility>();
       
        foreach (var abilityIdPair in PetData.UnlockAbilityIdList)
        {
            var abilityId = abilityIdPair.Value;
            var ability = ConfigHandler.Tables.TbPetAbility.GetOrDefault(abilityId);
            if (ability == null) continue;
            abilities[abilityId] = ability;
        }

        return abilities;
    }
    
    [JsonIgnore] public cfg.CfgPet PetData => ConfigHandler.Tables.TbPet.GetOrDefault(PetTableId);
    [JsonIgnore] public int Rarity => PetData?.Rarity?? -1;
}