using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Uholumin.Ghostmon.Map;

// this class file should sync with the map design editor classes

public class TravelMapDataModel
{
    /// <summary>
    ///  key: path Table Id
    /// </summary>
    [JsonProperty("PathDataDictionary")]
    public Dictionary<string, Dictionary<string, PathDataDictionary>> PathDataDictionary;

    /// <summary>
    ///  key: area Table Id
    /// </summary>
    [JsonProperty("AreaDataDictionary")]
    public Dictionary<string, Dictionary<string, AreaDataDictionary>> AreaDataDictionary;
}

public partial class PathDataDictionary
{
    [JsonProperty("pathId")] public long PathId { get; set; }

    [JsonProperty("PathData")] public PathData PathData { get; set; }
}

public partial class AreaDataDictionary
{
    [JsonProperty("areaId")] public string AreaId { get; set; }

    [JsonProperty("AreaData")] public AreaData AreaData { get; set; }
}

public partial class AreaData
{
    [JsonProperty("NodeId")] public string NodeId { get; set; }
    [JsonProperty("NodeType")] public long NodeType { get; set; }
    [JsonProperty("RewardIdList")] public List<string> RewardIdList { get; set; }
}

public partial class PathData
{
    [JsonProperty("PathId")] public string PathId { get; set; }

    [JsonProperty("StartNodeId")] public string StartNodeId { get; set; }

    [JsonProperty("EndNodeId")] public string EndNodeId { get; set; }

    [JsonProperty("PathType")] public long PathType { get; set; }

    [JsonProperty("Length")] public long Length { get; set; }

    [JsonProperty("PostcardRewardIdList")] public List<string> PostcardRewardIdList { get; set; }
}