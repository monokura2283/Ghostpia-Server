using System.Collections.Generic;
using Uholumin.Ghostmon.Travel;

namespace Uholumin.Ghostmon.Map;

public class DefinedSubRoute
{
    public string DestinationNodeId { get; set; }
    public List<TravelWaypoint> WayPoints { get; set; } = new();
}