using System;
using System.Collections.Generic;
using System.Linq;
using cfg;
using dev.Interface;
using dev.Utils;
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

    /// <summary>
    ///  whether the pet is in the team
    /// </summary>
    public bool IsInTeam; // is in travel

    /// <summary>
    ///  the bond value of the pet ( as exp )
    /// </summary>
    public float Bound;

    /// <summary>
    ///  current level
    /// </summary>
    public int CurrentBoundLevel;

    /// <summary>
    ///  last used pet time in UTC
    /// </summary>
    public DateTime LastUsedItemTime;

    public static PetServerEntity CreateDefault(string petTableId, string boundWalletPetId)
    {
        return new PetServerEntity
        {
            PetTableId = petTableId,
            BoundWalletPetId = boundWalletPetId,
            Bound = 0,
            CurrentBoundLevel = 1,
            IsInTeam = false,
            PetGameId = ProfileNameHelper.GenerateNewGuid(),
            LastUsedItemTime = DateTime.MinValue
        };
    }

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
            BondLevel = CurrentBoundLevel,
            LastUsedItemTime = LastUsedItemTime
        };
    }

    /// <summary>
    ///  the ability of the pet in its current level
    /// </summary>
    /// <returns></returns>
    public Dictionary<string, CfgPetAbility> GetPetAbilities()
    {
        if (PetData == null) return new Dictionary<string, CfgPetAbility>();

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
    [JsonIgnore] public int Rarity => PetData?.Rarity ?? -1;
}