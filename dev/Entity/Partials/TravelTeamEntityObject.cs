using dev.Entity.TeamBuff;
using Microsoft.Extensions.Logging;

namespace Uholumin.Models
{
    public partial class TravelTeamEntityObject
    {
        /// <summary>
        /// https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj#QhjedGSrVohbuoxx0h2umhC9sih
        /// </summary>
        /// <returns></returns>
        public TravelDataInfo GenerateTravelDataInfo(ILogger logger)
        {
            return new TravelDataInfo().Build(TravelItems, logger).Build(TeamPlayers, logger);
        }
    }
}