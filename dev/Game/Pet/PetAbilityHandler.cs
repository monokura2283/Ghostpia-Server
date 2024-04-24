using System.Collections.Generic;
using System.Linq;
using cfg;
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
        if (currentBoundLevel < 1) return null;

        var abilities = petData.UnlockAbilityIdList
            .Where(ability => ability.Key <= currentBoundLevel).ToList();
        logger?.LogInformation(
            $"GetPetCurrentAbilities: petData: {petData.PetId}, currentBoundLevel: {currentBoundLevel}, abilities count: {abilities.Count}");

        var dict = new Dictionary<string, CfgPetAbility>();
        foreach (var ability in abilities)
        {
            logger?.LogInformation(
                $"GetPetCurrentAbilities: petData: {petData.PetId} | ability: {ability.Key} - {ability.Value}");
            var ab = ConfigHandler.Tables.TbPetAbility.GetOrDefault(ability.Value);
            if (ab == null)
            {
                logger?.LogInformation(
                    $"GetPetCurrentAbilities: petData: {petData.PetId} | ability: {ability.Key} - {ability.Value} not found");
                continue;
            }

            dict[ability.Value] = ab;
        }

        logger?.LogInformation($"Finish GetPetCurrentAbilities: petData: {petData.PetId} | dict count: {dict.Count}");

        return dict;
    }
}