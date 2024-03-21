using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Entity
{
    public class ProfileServerEntityData : SeverEntityData
    {
        public TravelTeamEntityObject Team { get; set; }

        public static ProfileServerEntityData CreateDefault()
        {
            return new ProfileServerEntityData
            {
                Team = new TravelTeamEntityObject(),
            };
        }
    }

    public class HouseServerEntity
    {
        public List<HouseFloorEntity> Floors;

        public static HouseServerEntity CreateDefault()
        {
            return new HouseServerEntity()
            {
                Floors = new List<HouseFloorEntity>()
                {
                    new HouseFloorEntity(), new HouseFloorEntity()
                }
            };
        }
    }
}