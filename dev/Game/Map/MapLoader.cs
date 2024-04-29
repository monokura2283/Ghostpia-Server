using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices.ComTypes;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Travel;

namespace Uholumin.Ghostmon.Map;

public class MapLoader
{
    private static string RootDirectory => GameCommon.GetRootDirectory();
    private static bool IsInitialized = false;
    private static readonly Dictionary<string, TravelMapDataModel> GameMapDataDictionary = new();
    public static readonly Dictionary<string, DefinedSubRoute> DefinedSubRoutesDictionary = new();

    /// <summary>
    ///  get travel map data by map id
    ///  ( now the map database only has one map data - "Area_001" )
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public static TravelMapDataModel GetTravelMap(string id = GameConstants.MAP_AREA_ID, ILogger log = null)
    {
        if (!IsInitialized)
        {
            LoadGameMaps(log);
            IsInitialized = true;
        }

        return GameMapDataDictionary.TryGetValue(id, out var mapData) ? mapData : null;
    }

    /// <summary>
    ///  load game maps, for now it only has one file 
    /// </summary>
    private static void LoadGameMaps(ILogger log)
    {
        var configTableDirectory = Path.Combine(RootDirectory, "MapData");
        var data = File.ReadAllText(Path.Combine(configTableDirectory, "TravelMapData.json"));
        log?.LogInformation("LoadGameMaps - TravelMapData.json loaded. - data: " + data);
        var mapData = JsonConvert.DeserializeObject<TravelMapDataModel>(data);
        GameMapDataDictionary[GameConstants.MAP_AREA_ID] = mapData;
    }

    /// <summary>
    ///  key - {areaId}|{subRouteId}, value - DefinedSubRoute
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public static DefinedSubRoute GetDefinedSubRoute(string destinationId)
    {
        var subKey = $"{GameConstants.MAP_AREA_ID}|{destinationId}";
        if (DefinedSubRoutesDictionary.TryGetValue($"{subKey}", out var subRoute))
        {
            return subRoute;
        }

        var map = GetTravelMap();
        var definedSubRoute = new DefinedSubRoute(subKey);
        definedSubRoute.PathsList = new List<List<SearchWaypointData>>();
        // try use BFS to find all paths to the area node with destinationId
        var queue = new Queue<SearchWaypointData>();
        var visited = new HashSet<string>();

        // start from the start node
        queue.Enqueue(new SearchWaypointData()
        {
            NodeId = GameConstants.START_AREA_ID,
            NodeType = EMapNodeType.AreaNode
        });

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current.NodeId == destinationId && current.NodeType == EMapNodeType.AreaNode)
            {
                // find a path
                var path = new List<SearchWaypointData>();
                var temp = current;
                while (temp != null)
                {
                    path.Add(temp);
                    temp = temp.Parent;
                }

                path.Reverse();
                definedSubRoute.PathsList.Add(path);
            }
            else
            {
                var visitedKey = $"{current.NodeId}|{current.NodeType}";
                if (visited.Contains(visitedKey))
                {
                    continue;
                }

                visited.Add(visitedKey);

                switch (current.NodeType)
                {
                    // if it is an area node, then the next linked node is a path node
                    case EMapNodeType.AreaNode:
                        var node = map.PathDataDictionary[current.NodeId];
                        foreach (var path in node.Values)
                        {
                            var pathData = new SearchWaypointData()
                            {
                                NodeId = path.PathData.PathId,
                                NodeType = EMapNodeType.PathNode,
                                Parent = current
                            };
                            queue.Enqueue(pathData);
                        }

                        break;
                    // if it is a path node, then the next linked node is an area node
                    case EMapNodeType.PathNode:
                        var areaNode = map.AreaDataDictionary[current.NodeId];
                        foreach (var area in areaNode.Values)
                        {
                            var areaData = new SearchWaypointData()
                            {
                                NodeId = area.AreaData.NodeId,
                                NodeType = EMapNodeType.AreaNode,
                                Parent = current
                            };
                            queue.Enqueue(areaData);
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }

        return definedSubRoute;
    }
}