using System.Collections.Generic;

namespace Uholumin.Ghostmon;

public class PetPlayerDataInfo
{
    public List<PetServerEntity> Pets = new();

    /// <summary>
    ///  get pet by pet game id dictionary
    /// </summary>
    /// <returns></returns>
    public Dictionary<string, PetServerEntity> GetPetDictionary()
    {
        var dict = new Dictionary<string, PetServerEntity>();
        foreach (var pet in Pets)
        {
            dict[pet.PetGameId] = pet;
        }

        return dict;
    }
}