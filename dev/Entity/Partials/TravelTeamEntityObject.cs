using System.Collections.Generic;
using System.Linq;
using dev.Entity.TeamBuff;
using dev.Utils;
using Uholumin.Ghostmon;
using Uholumin.Ghostmon.Map;
using Uholumin.Ghostmon.Travel;

namespace Uholumin.Models
{
    public partial class TravelTeamEntityObject
    {
        /// <summary>
        /// https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj#QhjedGSrVohbuoxx0h2umhC9sih
        /// </summary>
        /// <returns></returns>
      

        public TravelDataInfo GenerateTravelDataInfo()
        {
            return new TravelDataInfo().Build(TravelItems).Build(TeamPlayers);
        }
    }
}