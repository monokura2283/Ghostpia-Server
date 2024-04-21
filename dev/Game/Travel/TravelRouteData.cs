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
        return
            $"WayPoints: {WayPoints.Count} | RewardItemPool: {RewardItemPool.Count} | " +
            $"Reward Coin: {CompleteTravelRewardBundle.GhostCoin} | duration : {DurationTime} ";
    }
}

public class TravelWaypoint
{
    public EMapNodeType NodeType { get; set; }
    public string NodeId { get; set; }

    public static TravelWaypoint Create(EMapNodeType nodeType, string nodeId)
    {
        return new TravelWaypoint()
        {
            NodeType = nodeType,
            NodeId = nodeId
        };
    }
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
    public List<PostcardInfo> Postcards { get; set; }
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
    /// 1. https://hh4d016s6v.larksuite.com/wiki/MrB6wHxDAimpRek4mZWu49pbsuX
    /// 2. https://hh4d016s6v.larksuite.com/wiki/O50CwU9oiiJEQ3khgYFupA8Ts0g
    /// </summary>
    public List<RewardResDataObject> RewardItems = new();

    public override string ToString()
    {
        return $"GhostCoin: {GhostCoin} | GameSpiritualPower: {GameSpiritualPower} | RewardItems: {RewardItems.Count}";
    }
}