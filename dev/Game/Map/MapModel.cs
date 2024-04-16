using System;
using System.Collections.Generic;

namespace Uholumin.Ghostmon.Map;

// this class file should sync with the map design editor classes


[Serializable]
public class TravelMapDataModel
{
    /// <summary>
    ///  key: path Table Id
    /// </summary>
    public Dictionary<string, Dictionary<string, MapPathData>> PathDataDictionary;

    /// <summary>
    ///  key: area Table Id
    /// </summary>
    public Dictionary<string, Dictionary<string, MapAreaData>> AreaDataDictionary;
}

[Serializable]
public class MapPathData
{
    public string pathId;
    public cfg.CfgPath PathData;
}

[Serializable]
public class MapAreaData
{
    public string areaId;
    public cfg.CfgNode AreaData;
}