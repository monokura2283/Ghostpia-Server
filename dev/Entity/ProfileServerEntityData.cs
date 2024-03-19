using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Entity
{
    public class ProfileServerEntityData : SeverEntityData
    {
        public int TeamActionPoint = 0;
        public TravelTeamEntityObject Team { get; set; }
        public HouseServerEntity House { get; set; }
    }

    public class HouseServerEntity
    {
        public List<HouseFloorEntity> Floors;
    }
}