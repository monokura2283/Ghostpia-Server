using System;
using System.Collections.Generic;
using System.Linq;
using cfg;
using Microsoft.Extensions.Logging;
using Uholumin.Ghostmon.Map;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TravelUtil
{
    private const string StartAreaId = "100001";

    /// <summary>
    ///  https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj
    /// </summary>
    /// <param name="map"></param>
    /// <param name="teamData"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static TravelRouteData GenerateTravelRoute(TravelMapDataModel map, TravelTeamEntityObject teamData,
        ILogger log)
    {
        if (teamData == null || map == null) return null;
        var routeData = new TravelRouteData();
        /* ----------- start of simulate travel to get waypoints --------------- */

        // 1. get total Stamina (to consume stamina)
        var totalStamina = teamData.GetTotalStamina();
        // 2. simulate travel to get waypoints
        MoveNextStep(StartAreaId, totalStamina, 0, map, routeData);
        log?.LogInformation($"Travel waypoints: {string.Join("->", routeData.WayPoints.Select(wp => wp.NodeId))}");
        /* ----------- end of simulate travel to get waypoints --------------- */


        return routeData;
    }

    /// <summary>
    ///  move to next area
    /// </summary>
    /// <param name="inWhichAreaId"></param>
    /// <param name="stamina"></param>
    /// <param name="passedTime"></param>
    /// <param name="map"></param>
    /// <param name="routeData"></param>
    private static void MoveNextStep(string inWhichAreaId, float stamina, float passedTime, TravelMapDataModel map,
        TravelRouteData routeData)
    {
        // add current stand area node to waypoints
        var areaTable = ConfigHandler.Tables.TbNode;
        var areaData = areaTable.GetOrDefault(inWhichAreaId);
        if (areaData == null) return; // area id not found
        routeData.WayPoints.Add(TravelWaypoint.Create(EMapNodeType.AreaNode, inWhichAreaId));

        // if the area node contains reward, then add to rewardRecords
        if (areaData.RewardIdList is { Count: > 0 })
        {
            routeData.TravelRewardRecord.Add(new TravelRewardRecord()
            {
                PassedTime = passedTime,
                TravelRewardId = areaData.RewardIdList.FirstOrDefault(),
            });
        }

        /* find path node */
        map.AreaDataDictionary.TryGetValue(inWhichAreaId, out var standArea);
        if (standArea == null) return;
        var inWhichPath = standArea.FirstOrDefault();

        // if inWhichPath is null, then it means the team is in the last area
        if (inWhichPath.Value == null) return;
        var pathTable = ConfigHandler.Tables.TbPath;
        var pathData = pathTable.GetOrDefault(inWhichPath.Key);
        if (pathData == null) return; // path id not found
        var toConsumeStamina = GetConsumedTeamStamina(pathData.Length, pathData.PathType);
        if (toConsumeStamina > stamina) return; // not enough stamina to move to next area -> End
        // update team data
        stamina -= toConsumeStamina;
        passedTime += toConsumeStamina; // TODO - now stamina is the same as time
        routeData.WayPoints.Add(TravelWaypoint.Create(EMapNodeType.PathNode, inWhichPath.Key));
        var pathGain = CalculatePathGoldCoin(pathData);
        routeData.CompleteTravelRewardBundle.GhostCoin += (int)pathGain;
        routeData.CompleteTravelRewardBundle.GameSpiritualPower += (int)toConsumeStamina;
        // start next iteration
        MoveNextStep(pathData.EndNodeId, stamina, passedTime, map, routeData);
    }

    /// <summary>
    /// todo add modifiers
    /// https://hh4d016s6v.larksuite.com/wiki/PpLYwv2LViCSUxkcY1qu4tXNs3e
    /// </summary>
    /// <returns></returns>
    private static float CalculatePathGoldCoin(CfgPath pathData)
    {
        return pathData.Length * 1 / 5.0f;
    }

    


    /// <summary>
    /// 经过所消耗的时间：PaidStamina = PathLength/TeamSpeed
    /// </summary>
    /// <param name="pathLength"></param>
    /// <param name="pathType"></param>
    /// <returns></returns>
    public static float GetConsumedTeamStamina(float pathLength, int pathType)
    {
        return pathLength / GetTeamSpeed((ETerrainType)pathType);
    }


    /// <summary>
    ///  get the speed of the team on the terrain
    ///  https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj#HClIdq1qCoQxMjxLjCcuof3HsGg
    /// </summary>
    /// <param name="eTerrain"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static float GetTeamSpeed(ETerrainType eTerrain)
    {
        switch (eTerrain)
        {
            case ETerrainType.Plain:
            case ETerrainType.City:
            case ETerrainType.Ruin:
                return 1.0f;
            case ETerrainType.Lake:
            case ETerrainType.Mountain:
            case ETerrainType.Cave:
            case ETerrainType.Forest:
            case ETerrainType.Desert:
            case ETerrainType.Snowfield:
                return 0.5f;
            case ETerrainType.BusLane:
                return 5.0f;
            default:
                throw new ArgumentException("Unknown terrain type");
        }
    }
}