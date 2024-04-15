using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Entity
{
    /// <summary>
    ///  Profile Team Data
    /// </summary>
    public class ProfileTeamDataInfo
    {
        public TravelTeamEntityObject Team { get; set; }

        /// <summary>
        ///  Build ProfileServerEntityData
        /// </summary>
        /// <returns></returns>
        public static ProfileTeamDataInfo Build()
        {
            return new ProfileTeamDataInfo
            {
                Team = new TravelTeamEntityObject(),
            };
        }

        /// <summary>
        ///  Build ProfileServerEntityData with TravelTeamEntityObject
        /// </summary>
        /// <param name="team"></param>
        /// <returns></returns>
        public static ProfileTeamDataInfo Build(TravelTeamEntityObject team)
        {
            return new ProfileTeamDataInfo
            {
                Team = team,
            };
        }
    }

    /// <summary>
    ///  server house server data
    /// </summary>
    public class HouseServerDataInfo
    {
        public List<HouseFloorEntityObject> Floors;

        public static HouseServerDataInfo CreateDefault()
        {
            return new HouseServerDataInfo()
            {
                Floors = new List<HouseFloorEntityObject>()
                {
                    new(), new()
                }
            };
        }
    }
}