using System;
using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Entity;

public class TeamServerEntity
{
    public int TeamActionPoint { get; set; } = 0;
    public ETeamTravelStatus ETeamTravelStatus { get; set; } = ETeamTravelStatus.None;
    public List<TeamPlayerServerEntity> TeamPlayers { get; set; }
    public DateTime LastBeginTravelTime { get; set; } = DateTime.MinValue;
}

public class TeamPlayerServerEntity
{
    public string PetSeverKey { get; set; }
    public string PetDataTableId { get; set; }
}