using System.Collections.Generic;
using System.Linq;
using cfg;
using dev.Utils;
using Microsoft.Extensions.Logging;
using Uholumin.Ghostmon;

namespace dev.Game.Pet;

public class PetAbilityHandler
{
    public static Dictionary<string, CfgPetAbility> GetPetCurrentAbilities(string petTableId, int currentBoundLevel)
    {
        var petData = ConfigHandler.Tables.TbPet.GetOrDefault(petTableId);
        return GetPetCurrentAbilities(petData, currentBoundLevel);
    }

    public static Dictionary<string, CfgPetAbility> GetPetCurrentAbilities(cfg.CfgPet petData, int currentBoundLevel,
        ILogger logger = null)
    {
        if (petData == null) return null;
        var unlockAbId = petData?.UnlockAbilityIdList.GetValueOrDefault(currentBoundLevel);
        if (unlockAbId.IsNullOrEmpty()) return null;
        var unlockData = ConfigHandler.Tables.TbPetUnlockAbility.GetOrDefault(unlockAbId);
        if (unlockData == null) return null;


        logger?.LogDebug(
            $"GetPetCurrentAbilities: petData: {petData.PetId}, Level: {currentBoundLevel}, ab: {unlockAbId}");
        var dict = new Dictionary<string, CfgPetAbility>();

        unlockData.AbilityIdList.ForEach(id =>
        {
            var abilityData = ConfigHandler.Tables.TbPetAbility.GetOrDefault(id);
            if (abilityData == null)
            {
                logger?.LogWarning(
                    $"GetPetCurrentAbilities: petData: {petData.PetId} | ability: {id} not found");
                return;
            }

            // logger?.LogDebug(
            //     $"GetPetCurrentAbilities: petData: {petData.PetId} | ability: {id} - {abilityData}");

            dict[abilityData.AbilityId] = abilityData;
        });
        return dict;
    }
}