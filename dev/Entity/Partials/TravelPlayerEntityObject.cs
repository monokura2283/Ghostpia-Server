using Newtonsoft.Json;
using Uholumin.Ghostmon;

namespace Uholumin.Models;

public partial class TravelPlayerEntityObject
{
    /// <summary>
    ///  can be null
    /// </summary>
    [JsonIgnore] public cfg.CfgPet NullablePetData => ConfigHandler.Tables.TbPet.GetOrDefault(PetDataTableId);
}