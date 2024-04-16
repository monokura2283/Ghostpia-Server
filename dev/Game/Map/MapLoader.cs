using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace Uholumin.Ghostmon.Map;

public class MapLoader
{
    private static string RootDirectory => GameCommon.GetRootDirectory();
    private static readonly bool IsInitialized = false;
    private static readonly Dictionary<string, TravelMapDataModel> GameMapDataDictionary = new();

    /// <summary>
    ///  get travel map data by map id
    ///  ( now the map database only has one map data - "Area_001" )
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public static TravelMapDataModel GetTravelMap(string id = "Area_001")
    {
        Initialize();
        return GameMapDataDictionary.TryGetValue(id, out var mapData) ? mapData : null;
    }

    private static void Initialize()
    {
        if (IsInitialized) return;
        LoadGameMaps();
    }

    /// <summary>
    ///  load game maps, for now it only has one file 
    /// </summary>
    private static void LoadGameMaps()
    {
        var configTableDirectory = Path.Combine(RootDirectory, "MapData");
        var data = File.ReadAllText(Path.Combine(configTableDirectory, "TravelMapData.json"));
        GameMapDataDictionary["Area_001"] = JsonConvert.DeserializeObject<TravelMapDataModel>(data);
    }
}