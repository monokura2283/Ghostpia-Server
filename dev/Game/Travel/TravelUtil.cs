using System;
using System.Collections.Generic;
using System.Linq;
using cfg;
using dev.Entity.TeamBuff;
using dev.Utils;
using Microsoft.Extensions.Logging;
using Uholumin.Ghostmon.Map;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TravelUtil
{
    private static Random _random;

    static TravelUtil()
    {
        _random = new Random();
    }


    /// <summary>
    ///  https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj
    /// </summary>
    /// <param name="playerFabId"></param>
    /// <param name="map"></param>
    /// <param name="teamData"></param>
    /// <param name="beginTripDateTime"></param>
    /// <param name="userPostcards"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    public static TravelRouteData GenerateTravelRoute(string playerFabId, TravelMapDataModel map,
                                                      TravelTeamEntityObject teamData,
                                                      DateTime beginTripDateTime,
                                                      Dictionary<string, PostcardEntityObject> userPostcards,
                                                      ILogger log)
    {
        if (teamData == null || map == null) return null;
        var routeData = new TravelRouteData();
        var travelTeamData = teamData.GenerateTravelDataInfo(log);
        travelTeamData.SaveToPlayerDataDevLog(playerFabId);
        log?.LogInformation($"finish travel data -> {travelTeamData.SuitcaseItemAmount.Count}");

        /* ----------- start of simulate travel to get waypoints --------------- */

        // 1. get total Stamina 
        var totalStamina = travelTeamData.GetTravelTotalStamina();
        travelTeamData.CurrentStamina = totalStamina;
        travelTeamData.CurrentPassedTime = 0;
        log?.LogInformation(
            $"Team Buffs: {string.Join(",", travelTeamData.PetTeamBuffs.Select(b => b.ElementBuffType))}");

        DefinedSubRoute definedSubRoute = null;
        if (travelTeamData.MapItems.Any())
        {
            var destinationAreaId = travelTeamData.MapItems.GetRandomItem();
            definedSubRoute = MapLoader.GetDefinedSubRoute(destinationAreaId, log);
            log?.LogInformation($"destination area id: {destinationAreaId}");
            log?.LogInformation($"destination paths : {definedSubRoute.PathsList.Count}");
        }

        // 2. simulate travel to get waypoints
        ForwardMoveNextStep(GameConstants.START_AREA_ID, beginTripDateTime, map, definedSubRoute, routeData,
                            travelTeamData, log);
        log?.LogInformation($"Travel waypoints: {string.Join("->", routeData.WayPoints.Select(wp => wp.NodeId))}");

        /* ----------- end of simulate travel to get waypoints --------------- */

        // 3. generate complete rewards
        GenerateCompleteRewardsItems(routeData, travelTeamData, log);

        // 3.1 generate bond
        routeData.CompleteTravelRewardBundle.AddBoundValue += CalculateBond(travelTeamData);

        //4. generate in travel rewards
        GenerateInTravelPostcards(routeData, travelTeamData, userPostcards, log);

        return routeData;
    }


    #region simulation

    /// <summary>
    ///  move to next area
    /// </summary>
    /// <param name="inWhichAreaId"></param>
    /// <param name="beginTripDateTime"></param>
    /// <param name="map"></param>
    /// <param name="definedSubRoute"></param>
    /// <param name="routeData"></param>
    /// <param name="travelTeamData"></param>
    /// <param name="log"></param>
    private static void ForwardMoveNextStep(string inWhichAreaId, DateTime beginTripDateTime, TravelMapDataModel map,
                                            DefinedSubRoute definedSubRoute,
                                            TravelRouteData routeData, TravelDataInfo travelTeamData, ILogger log)
    {
        log?.LogInformation("MoveNextStep -> " + inWhichAreaId + " | " + travelTeamData.CurrentStamina + " | " +
                            travelTeamData.CurrentPassedTime);
        StepIntoArea(inWhichAreaId, beginTripDateTime, map, routeData, travelTeamData, log);
        // find next path node in path dictionary
        var inWhichPath = PickPath(inWhichAreaId, map, definedSubRoute, routeData,
                                   travelTeamData,
                                   log);

        if (inWhichPath.IsNullOrEmpty()) return; // no path to go
        var toWhichId = StepIntoPath(inWhichPath, beginTripDateTime, map, routeData,
                                     travelTeamData, log);

        if (toWhichId.IsNullOrEmpty()) return;
        // start next iteration
        ForwardMoveNextStep(toWhichId, beginTripDateTime, map, definedSubRoute, routeData, travelTeamData,
                            log);
    }

    private static string PickPath(string inWhichAreaId, TravelMapDataModel map, DefinedSubRoute definedSubRoute,
                                   TravelRouteData routeData, TravelDataInfo travelTeamData, ILogger log)
    {
        /* find next path node  in path dictionary */
        map.PathDataDictionary.TryGetValue(inWhichAreaId, out var paths);
        if (paths == null) return null;
        var inWhichPathKey = string.Empty;

        if (definedSubRoute.PathsList.Count > 0)
        {
            inWhichPathKey = ChoosePathWithMapDestination(inWhichAreaId, paths, definedSubRoute, log);
        }
        else
        {
            inWhichPathKey = ChoosePathWithBias(paths, log);
        }

        if (inWhichPathKey.IsNullOrEmpty()) return null; // no path to go
        return inWhichPathKey;
    }


    private static void StepIntoArea(string inWhichAreaId, DateTime beginTripDateTime,
                                     TravelMapDataModel map,
                                     TravelRouteData routeData, TravelDataInfo travelTeamData, ILogger log)
    {
        // add current stand area node to waypoints
        var areaTable = ConfigHandler.Tables.TbNode;
        var rewardTable = ConfigHandler.Tables.TbTravelReward;
        var areaData = areaTable.GetOrDefault(inWhichAreaId);
        if (areaData == null) return; // area id not found
        // add current area node to waypoints
        routeData.WayPoints.Add(TravelWaypoint.Create(EMapNodeType.AreaNode, inWhichAreaId,
                                                      GetTripDateTime(beginTripDateTime,
                                                                      travelTeamData.CurrentPassedTime)));

        // if the area node contains reward, then add to rewardRecords
        if (areaData.RewardIdList is {Count: > 0})
        {
            var claimTime = travelTeamData.CurrentPassedTime;
            var rewardId = areaData.RewardIdList.FirstOrDefault(); // 1st reward id
            var rewardData = rewardTable.GetOrDefault(rewardId);
            if (rewardData == null) return;

            routeData.RewardItemPool.Add(new RewardItemRecord
            {
                PassedTime = claimTime,
                TravelRewardId = rewardId,
                RewardData = rewardData
            });
        }
    }

    private static string StepIntoPath(string inWhichPathKey, DateTime beginTripDateTime,
                                       TravelMapDataModel map,
                                       TravelRouteData routeData, TravelDataInfo travelTeamData, ILogger log)
    {
        var pathTable = ConfigHandler.Tables.TbPath;
        var pathData = pathTable.GetOrDefault(inWhichPathKey);
        if (pathData == null) return null; // path id not found

        log?.LogInformation($"Try path properties: {inWhichPathKey} | {pathData.PathType} : {pathData.Length}");

        // calculate properties
        var pathType = (ETerrainType) pathData.PathType;
        var pathLength = pathData.Length;
        var timeSpentInThePath = GetTimeSpentInThePath(pathLength, pathType);
        // TODO - now stamina is the same as time
        var staminaSpentInThePath = timeSpentInThePath;
        if (timeSpentInThePath > travelTeamData.CurrentStamina)
            return null; // not enough stamina to move to next area -> End

        // update team data
        travelTeamData.CurrentStamina -= staminaSpentInThePath;
        travelTeamData.CurrentPassedTime += timeSpentInThePath;
        routeData.WayPoints.Add(TravelWaypoint.Create(EMapNodeType.PathNode, inWhichPathKey,
                                                      GetTripDateTime(beginTripDateTime,
                                                                      travelTeamData.CurrentPassedTime)));

        // update gold coin and spp 
        var goldCoin = CalculatePathGoldCoin(pathData, travelTeamData);
        routeData.CompleteTravelRewardBundle.GhostCoin += (int) goldCoin;
        routeData.CompleteTravelRewardBundle.GameSpiritualPower += (int) CalculatePathSpp(timeSpentInThePath);
        // update time
        routeData.DurationTime += TimeSpan.FromMinutes(travelTeamData.CurrentPassedTime); // todo use real data 

        return pathData.EndNodeId;
    }

    #endregion

    /// <summary>
    ///  get the trip time
    /// </summary>
    /// <param name="tripStartTime"></param>
    /// <param name="passedTime"></param>
    /// <returns></returns>
    public static DateTime GetTripDateTime(DateTime tripStartTime, float passedTime)
    {
        return tripStartTime.AddMinutes(passedTime);
    }

    #region calculation

    /// <summary>
    /// todo add modifiers
    /// https://hh4d016s6v.larksuite.com/wiki/PpLYwv2LViCSUxkcY1qu4tXNs3e
    /// </summary>
    /// <returns></returns>
    private static float CalculatePathGoldCoin(CfgPath pathData, TravelDataInfo dataInfo)
    {
        // W = Length（Plain）* PlainCoinModifier + Length（Lake）* LakeCoinModifier + ......
        return pathData.Length * (1 + dataInfo.GetTravelTotalCoinModifiers(pathData.PathType)) /
               GameConstants.GHOST_COIN_AFTER_TRAVEL_DIVIDER;
    }

    private static float CalculatePathSpp(float timeSpent)
    {
        return timeSpent / GameConstants.SPP_AFTER_TRAVEL_DIVIDER;
    }

    /// <summary>
    /// 每次旅行 +25 * OutsideBondModifier。
    /// </summary>
    /// <param name="travelTeamData"></param>
    /// <returns></returns>
    private static float CalculateBond(TravelDataInfo travelTeamData)
    {
        return GameConstants.BOND_AFTER_TRAVEL_BASE * (1 + travelTeamData.GetTravelOutsideBondModifier());
    }


    /// <summary>
    /// 经过所消耗的时间：PaidStamina = PathLength/TeamSpeed
    /// </summary>
    /// <param name="pathLength"></param>
    /// <param name="pathType"></param>
    /// <returns></returns>
    public static float GetTimeSpentInThePath(float pathLength, ETerrainType pathType)
    {
        return pathLength / GetTeamSpeed(pathType);
    }

    #endregion

    #region choose bias

    /// <summary>
    /// 一些物品与宠物特性会对权重产生影响，最后决定了往哪个方向走。
    /// 比如：现在有三条路：Plain，Mountain，BusLane。则我去Plain的几率为1.5/(1.5+1+0)=60%。如分母为0，则认为继续的几率为0，直接返回。
    /// </summary>
    /// <returns></returns>
    public static string ChoosePathWithBias(Dictionary<string, PathDataDictionary> pathDatas, ILogger logger)
    {
        if (pathDatas == null || pathDatas.Count == 0) return string.Empty;

        // create a accumulative list of the percentage
        var denominator = 0.0f;
        var accumulativeList = new List<float>();
        var keys = pathDatas.Keys.ToList();

        foreach (var areaData in pathDatas)
        {
            var tableData = areaData.Value.PathData;
            if (tableData == null) continue;
            if (tableData.PathType > (long) ETerrainType.BusLane)
            {
                logger?.LogInformation($"The Path Selection's PathType is out of range: {tableData.PathType}");
                continue;
            }

            var pathType = (ETerrainType) tableData.PathType;
            var choiceBias = GetTeamChoiceBias(pathType);
            denominator += choiceBias * 100;
            accumulativeList.Add(denominator);
        }

        logger?.LogInformation($"The Path Selection's denominator : {denominator}");
        //比如：现在有三条路：Plain，Mountain，BusLane。则我去Plain的几率为1.5/(1.5+1+0)=60%。如分母为0，则认为继续的几率为0，直接返回。

        int index = - 1;
        // get a random number between 0 and denominator
        var random = _random.NextDouble() * denominator;

        logger?.LogInformation($"probability generated is{random} | ranges： {string.Join(",", accumulativeList)}");

        // check which range the random number falls into
        for (int i = 0; i < accumulativeList.Count; i++)
        {
            if (random <= accumulativeList[i])
            {
                index = i;
                break;
            }
        }

        logger?.LogInformation($"The Path Selection's picked index: {index} | {keys[index]}");
        return keys[index];
    }

    private static string ChoosePathWithMapDestination(string inWhichId,
                                                       Dictionary<string, PathDataDictionary> pathDatas,
                                                       DefinedSubRoute definedSubRoute, ILogger logger)
    {
        var paths = definedSubRoute.PathsList;
        var linkedPathNodes = new List<string>();
        for (int i = 0; i < paths.Count; i++)
        {
            var path = paths[i];
            var index = path.FindIndex(p => p.NodeId == inWhichId && p.NodeType == EMapNodeType.AreaNode);
            if (index >= 0 && index < path.Count - 1)
            {
                if (path[index + 1].NodeType == EMapNodeType.PathNode)
                {
                    linkedPathNodes.Add(path[index + 1].NodeId);
                }
            }
        }

        logger?.LogInformation($"ChoosePathWithMapDestination -> {string.Join(",", linkedPathNodes)}");

        if (linkedPathNodes.Count == 0) return ChoosePathWithBias(null, logger);

        // find all linked path nodes from path datas
        var linkedPathDatas = pathDatas.Where(kv => linkedPathNodes.Contains(kv.Key))
                                       .ToDictionary(kv => kv.Key, kv => kv.Value);

        return ChoosePathWithBias(linkedPathDatas, logger);
    }

    #endregion

    #region generate rewards

    /// <summary>
    ///  write the item reward to the TravelRouteData
    /// </summary>
    /// <param name="routeData"></param>
    /// <param name="travelDataInfo"></param>
    /// <param name="log"></param>
    private static void GenerateCompleteRewardsItems(TravelRouteData routeData, TravelDataInfo travelDataInfo,
                                                     ILogger log)
    {
        log?.LogInformation("Generate Reward Cache Pool......");
        List<RewardItemRecord> filteredRewardItemPool = new();
        List<RewardItemRecord> priorityRewardItemPool = new();

        // create reward pools for later random pick
        routeData.RewardItemPool.ForEach(reward =>
        {
            var rewardData = reward.RewardData;
            if (rewardData == null) return;

            // check if the reward has priority
            var priorityRequired = rewardData.TravelItemRequiedId?.Count;
            if (priorityRequired is > 0)
            {
                log?.LogInformation("Try get priority reward  -> " + reward.TravelRewardId);
                // check if the team has enough item to claim the priority reward
                for (int i = 0; i < rewardData.TravelItemRequiedId.Count; i++)
                {
                    // if find a required item in the suitcase, then add to priority reward pool, skip the rest
                    var rId = rewardData.TravelItemRequiedId[i];
                    if (!travelDataInfo.SuitcaseItemAmount.ContainsKey(rId) ||
                        travelDataInfo.SuitcaseItemAmount[rId] <= 0) continue;
                    priorityRewardItemPool.Add(reward);
                    return;
                }
            }

            // add to normal reward item
            {
                log?.LogInformation("get normal reward-->" + reward.TravelRewardId);
                // normal 
                filteredRewardItemPool.Add(reward);
            }
        });

        /* ---------------------------generate complete reward--------------------- */
        log?.LogInformation(
            $"Generate RewardItemRecord from Priority Pool {priorityRewardItemPool.Count} and Filtered Pool {filteredRewardItemPool.Count}");
        RewardItemRecord rewardItemRecord = null;
        // if priority reward pool is not empty, random pick a reward from the pool
        if (priorityRewardItemPool.Count > 0)
        {
            rewardItemRecord = priorityRewardItemPool.GetRandomItem();
        }
        else if (filteredRewardItemPool.Count > 0)
        {
            rewardItemRecord = filteredRewardItemPool.GetRandomItem();
        }

        log?.LogInformation("The RewardItemRecord is " + rewardItemRecord?.TravelRewardId);
        // add the reward to the complete reward bundle
        if (rewardItemRecord != null)
        {
            for (int i = 0; i < rewardItemRecord.RewardData.ResGroupCount; i++)
            {
                var rewardItem = rewardItemRecord.RewardData.ResItemId[i];
                var rewardCount = rewardItemRecord.RewardData.ResCount[i];
                var rewardType = rewardItemRecord.RewardData.ResType[i];
                routeData.CompleteTravelRewardBundle.RewardItems.Add(new RewardResDataObject(
                                                                         (ERewardItemType) rewardType,
                                                                         rewardItem, rewardCount));
            }
        }
    }

    #endregion

    #region postcard reward

    /// <summary>
    ///  generate in travel rewards (postcards)
    /// </summary>
    /// <param name="routeData"></param>
    /// <param name="travelDataInfo"></param>
    /// <param name="userPostcards"></param>
    /// <param name="log"></param>
    private static void GenerateInTravelPostcards(TravelRouteData routeData, TravelDataInfo travelDataInfo,
                                                  Dictionary<string, PostcardEntityObject> userPostcards,
                                                  ILogger log)
    {
        // 获取路径点数
        var pathCount = routeData.WayPoints.Count(wp => wp.NodeType == EMapNodeType.PathNode);

        // 查找需要选择的路径数量
        var pathCountToPathsToSelectMap = GameConstants.PathCountToPathsToSelectMap;
        var numberOfPathsToSelect =
            (from kvp in pathCountToPathsToSelectMap.OrderByDescending(kv => kv.Key)
             where pathCount >= kvp.Key
             select kvp.Value).FirstOrDefault();
        log?.LogInformation($"Start Pick Postcards Count -> {numberOfPathsToSelect}");
        // 根据需要选择的路径数量随机选取路径事件
        var selectedEvents = routeData.WayPoints
                                      .Where(wp => wp.NodeType == EMapNodeType.PathNode)
                                      .Where(wp =>
                                                 wp.PathData is {PostcardRewardIdList: not null} &&
                                                 wp.PathData.PostcardRewardIdList.Any()).ToList();
        log?.LogInformation($"How many Path Events -> {selectedEvents.Count}");

        var travelPostcardTable = ConfigHandler.Tables.TbTravelPostcard;
        List<TravelWaypoint> priorityPostcardWaypoints = new();
        List<TravelWaypoint> restTravelWaypoints = new();
        HashSet<string> sPhotoItemHashSet = new();

        if (travelDataInfo.SpecialPhotoItems.Any())
        {
            sPhotoItemHashSet = new HashSet<string>(travelDataInfo.SpecialPhotoItems);
        }

        // 优先选择有特殊照片的路径事件
        foreach (var waypoint in selectedEvents)
        {
            // 添加对应的奖励
            if (waypoint.PathData == null) continue;

            var rewardId = waypoint.PathData.PostcardRewardIdList.First();
            var postcardData = travelPostcardTable.GetOrDefault(rewardId);
            if (postcardData == null) continue;

            for (int i = 0; i < postcardData.PostcardId.Count; i++)
            {
                var cardId = postcardData.PostcardId[i];
                if (sPhotoItemHashSet.Contains(cardId))
                {
                    priorityPostcardWaypoints.Add((waypoint));
                    break;
                }
            }

            if (priorityPostcardWaypoints.Count >= numberOfPathsToSelect) break;
        }


        // if priority postcard is not enough, then add the rest 
        if (priorityPostcardWaypoints.Count < numberOfPathsToSelect)
        {
            var rest = selectedEvents.Except(priorityPostcardWaypoints).ToList();
            // add rest to the rest list, make the total number to be the same as the number of paths to select
            restTravelWaypoints = rest.Take(numberOfPathsToSelect - priorityPostcardWaypoints.Count).ToList();
        }

        log?.LogInformation(
            $"Priority Postcard Waypoints -> {priorityPostcardWaypoints.Count} | Rest Travel Waypoints -> {restTravelWaypoints.Count}");

        // combine the two lists
        var travelWaypoints = priorityPostcardWaypoints.Concat(restTravelWaypoints).ToList();

        // 将选取的路径事件添加到奖励中
        foreach (var waypoint in travelWaypoints)
        {
            // 添加对应的奖励
            if (waypoint.PathData == null) continue;

            var rewardId = waypoint.PathData.PostcardRewardIdList.First();
            var selectedId = PostcardHandler.SelectPostcardByWeight(rewardId, userPostcards, log);
            // if has a postcard reward, then add to the in travel reward bundle
            if (selectedId.IsNullOrEmpty()) continue;
            var pair = new PostcardRewardRecord(waypoint.ArriveTime, selectedId);
            routeData.InTravelRewardBundle.PostcardRewardTimePairs.Add(pair);
        }

        log?.LogInformation(
            $"Complete InTravelRewardBundle -> {routeData.InTravelRewardBundle.PostcardRewardTimePairs.Count}");
    }

    #endregion

    #region helper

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

    /// <summary>
    /// https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj#Enfpdwbc9ot6z1xv3HFu5XCXsTN
    /// </summary>
    /// <param name="eTerrain"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static float GetTeamChoiceBias(ETerrainType eTerrain)
    {
        switch (eTerrain)
        {
            case ETerrainType.Plain:
                return 1.5f;
            case ETerrainType.Lake:
            case ETerrainType.Mountain:
            case ETerrainType.City:
                return 1.0f;
            case ETerrainType.Cave:
            case ETerrainType.Forest:
            case ETerrainType.Desert:
            case ETerrainType.Ruin:
            case ETerrainType.Snowfield:
                return 0.5f;
            case ETerrainType.BusLane:
                return 0.0f;
            default:
                throw new ArgumentException("Unknown terrain type");
        }
    }

    #endregion
}

public enum ESuitcaseLookupType
{
    SpeedModifier
}