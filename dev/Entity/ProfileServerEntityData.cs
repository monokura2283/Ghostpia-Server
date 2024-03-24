using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Entity
{
    /// <summary>
    ///  Profile Team Data
    /// </summary>
    public class ProfileServerEntityData : SeverEntityData
    {
        public TravelTeamEntityObject Team { get; set; }

        /// <summary>
        ///  Build ProfileServerEntityData
        /// </summary>
        /// <returns></returns>
        public static ProfileServerEntityData Build()
        {
            return new ProfileServerEntityData
            {
                Team = new TravelTeamEntityObject(),
            };
        }

        /// <summary>
        ///  Build ProfileServerEntityData with TravelTeamEntityObject
        /// </summary>
        /// <param name="team"></param>
        /// <returns></returns>
        public static ProfileServerEntityData Build(TravelTeamEntityObject team)
        {
            return new ProfileServerEntityData
            {
                Team = team,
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