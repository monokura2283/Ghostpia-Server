using System;
using System.Collections.Generic;
using cfg;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TravelRouteData
{
    public List<TravelWaypoint> WayPoints { get; set; } = new();
    public CompleteTravelRewardBundle CompleteTravelRewardBundle { get; set; } = new();
    public InTravelRewardBundle InTravelRewardBundle { get; set; } = new();
    public TimeSpan DurationTime { get; set; }

    /// <summary>
    ///  cached data during moving in map area
    /// </summary>
    public List<RewardItemRecord> RewardItemPool { get; set; } = new();

    public string Info()
    {
        return $"WayPoints: {WayPoints.Count} | DurationTime: {DurationTime.TotalMinutes} | " +
               $"CompleteTravelRewardBundle: {CompleteTravelRewardBundle} | InTravelRewardBundle: {InTravelRewardBundle}";
    }

    public async void SaveToPlayerDataDevLog(string playerFabId)
    {
        await PlayerDataHandler.UpdateUserInternalDataAsync(playerFabId, new Dictionary<string, object>()
        {
            { PlayerDataConstants.DevLogTravelRouteDataKey, this }
        });
    }
}

public class TravelWaypoint
{
    public EMapNodeType NodeType { get; set; }
    public string NodeId { get; set; }

    public DateTime ArriveTime { get; set; }

    public static TravelWaypoint Create(EMapNodeType nodeType, string nodeId, DateTime arriveTime)
    {
        return new TravelWaypoint()
        {
            NodeType = nodeType,
            NodeId = nodeId,
            ArriveTime = arriveTime
        };
    }

    public static TravelWaypoint Create(EMapNodeType nodeType, string nodeId)
    {
        return new TravelWaypoint()
        {
            NodeType = nodeType,
            NodeId = nodeId,
        };
    }
    
    public CfgPath PathData => ConfigHandler.Tables.TbPath.GetOrDefault(NodeId);

    public CfgNode NodeData => ConfigHandler.Tables.TbNode.GetOrDefault(NodeId);
}


public class SearchWaypointData
{
    public EMapNodeType NodeType { get; set; }
    public string NodeId { get; set; }
    
    
    public CfgPath PathData => ConfigHandler.Tables.TbPath.GetOrDefault(NodeId);

    public CfgNode NodeData => ConfigHandler.Tables.TbNode.GetOrDefault(NodeId);
    public SearchWaypointData Parent { get; set; }
}


public class RewardItemRecord
{
    /// <summary>
    ///  in minutes
    /// </summary>
    public float PassedTime { get; set; }

    public string TravelRewardId { get; set; }
    public CfgTravelReward RewardData { get; set; }
}

/// <summary>
///  InTravelReward目前只考虑明信片。
/// 当时间到达对于节点的时候寄送明信片回到家。
///  https://hh4d016s6v.larksuite.com/wiki/NLlCwrRbGi0xJ5kq3WTu9juqsZc
/// </summary>
public class InTravelRewardBundle
{
    public List<PostcardRewardRecord> PostcardRewardTimePairs { get; set; } = new();
}

public class PostcardRewardRecord
{
    public DateTime CreateTime { get; set; }
    public string PostcardTableId { get; set; }

    public PostcardRewardRecord(DateTime createTime, string postcardTableId)
    {
        CreateTime = createTime;
        PostcardTableId = postcardTableId;
    }
}

public class CompleteTravelRewardBundle
{
    /// <summary>
    /// https://hh4d016s6v.larksuite.com/wiki/PpLYwv2LViCSUxkcY1qu4tXNs3e
    /// </summary>
    public int GhostCoin;

    /// <summary>
    ///  https://hh4d016s6v.larksuite.com/wiki/IEz6wfwmYi0HpZk26AmuQoIosfg
    /// </summary>
    public int GameSpiritualPower;

    /// <summary>
    ///  https://hh4d016s6v.larksuite.com/wiki/BCgjwV3gWigX7HkTbxzuOXLrsKe
    /// </summary>
    public float AddBoundValue;

    /// <summary>
    /// 1. https://hh4d016s6v.larksuite.com/wiki/MrB6wHxDAimpRek4mZWu49pbsuX
    /// 2. https://hh4d016s6v.larksuite.com/wiki/O50CwU9oiiJEQ3khgYFupA8Ts0g
    /// </summary>
    public List<RewardResDataObject> RewardItems = new();

    /// <summary>
    ///  bond reward data
    /// </summary>
    public List<BondRewardDataObject> BondRewardData;

    public override string ToString()
    {
        return
            $"GhostCoin: {GhostCoin} | SSPower: {GameSpiritualPower} | BondValue:{AddBoundValue} | RewardItems: {RewardItems.Count}";
    }


    public void UpdateBoundRewardData(List<string> teamPetGameIds)
    {
        if (AddBoundValue <= 0) return;

        if (BondRewardData == null)
        {
            BondRewardData = new List<BondRewardDataObject>();
        }

      
        
        foreach (var petGameId in teamPetGameIds)
        {
            var bondRewardData = BondRewardData.Find(x => x.PetGameId == petGameId);
            if (bondRewardData == null)
            {
                BondRewardData.Add(new BondRewardDataObject()
                {
                    PetGameId = petGameId,
                    BondValue = (int)AddBoundValue
                });
            }
        }
        
    }
}