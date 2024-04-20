using Newtonsoft.Json;
using Uholumin.Ghostmon;

namespace Uholumin.Models;

public partial class TravelPlayerEntityObject
{
    [JsonIgnore] public cfg.CfgPet PetData => ConfigHandler.Tables.TbPet.GetOrDefault(PetDataTableId);
}