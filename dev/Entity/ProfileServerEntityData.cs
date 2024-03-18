using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Entity
{
    public class ProfileServerEntityData : SeverEntityData
    {
        public TravelTeamEntity Team { get; set; }
        public HouseServerEntity House { get; set; }
    }

    public class HouseServerEntity
    {
        public List<HouseFloorEntity> Floors;
    }
}