using Uholumin.Ghostmon;

namespace Uholumin.Models;

public partial class TravelPlayerEntityObject
{
    public cfg.CfgPet PetData => ConfigHandler.Tables.TbPet.GetOrDefault(PetDataTableId);
}