using System.Collections.Generic;
using Uholumin.Ghostmon.Travel;

namespace Uholumin.Ghostmon.Map;

public class DefinedSubRoute
{
    public string DestinationNodeId { get; set; }
    public  List< List<SearchWaypointData>> PathsList { get; set; } = new();

    public DefinedSubRoute(string destinationNodeId)
    {
        DestinationNodeId = destinationNodeId;
    }
}