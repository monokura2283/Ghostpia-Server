using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Uholumin.Ghostmon.Map;

public class MapLoader
{
    private static string RootDirectory => GameCommon.GetRootDirectory();
    private static bool IsInitialized = false;
    private static readonly Dictionary<string, TravelMapDataModel> GameMapDataDictionary = new();

    /// <summary>
    ///  get travel map data by map id
    ///  ( now the map database only has one map data - "Area_001" )
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public static TravelMapDataModel GetTravelMap(string id = "Area_001", ILogger log = null)
    {
        if (!IsInitialized)
        {
            LoadGameMaps(log);
            IsInitialized = true;
        }

        return GameMapDataDictionary.TryGetValue(id, out var mapData) ? mapData : null;
    }

    private static void Initialize()
    {
    }

    /// <summary>
    ///  load game maps, for now it only has one file 
    /// </summary>
    private static void LoadGameMaps(ILogger log)
    {
        var configTableDirectory = Path.Combine(RootDirectory, "MapData");
        var data = File.ReadAllText(Path.Combine(configTableDirectory, "TravelMapData.json"));
        log.LogInformation("LoadGameMaps - TravelMapData.json loaded. - data: " + data);
        GameMapDataDictionary["Area_001"] = JsonConvert.DeserializeObject<TravelMapDataModel>(data);
    }
}