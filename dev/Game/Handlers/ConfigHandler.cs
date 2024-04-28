using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using cfg;
using Newtonsoft.Json;

namespace Uholumin.Ghostmon;

public class ConfigHandler
{
    private static string RootDirectory => GameCommon.GetRootDirectory();

    private static Tables _tables;

    public static Tables Tables
    {
        get
        {
            if (_tables == null)
            {
                _tables = new cfg.Tables(ConfigHandler.LoadJson);
            }

            return _tables;
        }
    }


    private static Dictionary<string, string> _itemLookupDatabase;

    public static Dictionary<string, string> ItemLookupDatabase
    {
        get
        {
            if (_itemLookupDatabase == null)
            {
                LoadConfigs();
            }

            return _itemLookupDatabase;
        }
    }


    public ConfigHandler()
    {
        _tables ??= new cfg.Tables(ConfigHandler.LoadJson);
        _itemLookupDatabase ??= LoadConfigs();
    }

    private static Dictionary<string, string> LoadConfigs()
    {
        var configTableDirectory = Path.Combine(RootDirectory, "Configs");
        var data = File.ReadAllText(Path.Combine(configTableDirectory, "EcoDatabase.json"));
        _itemLookupDatabase = JsonConvert.DeserializeObject<Dictionary<string, string>>(data);
        return _itemLookupDatabase;
    }

    public static async Task<string> LoadConfigAsync(string file, string fileExt = ".json")
    {
        var configTableDirectory = Path.Combine(RootDirectory, "ConfigTable");
        var data = await File.ReadAllTextAsync(Path.Combine(configTableDirectory, file));
        return data;
    }


    /// <summary>
    ///  luban loader
    /// </summary>
    /// <param name="file"></param>
    /// <returns></returns>
    public static JsonElement LoadJson(string file)
    {
        var jsonDirectory = Path.Combine(RootDirectory, "json");
        return JsonDocument.Parse(System.IO.File.ReadAllBytes(Path.Combine(jsonDirectory, file + ".json")))
            .RootElement;
    }

    
    

    /// <summary>
    ///  get travel item data row   
    /// </summary>
    /// <param name="itemId"></param>
    /// <returns></returns>
    public static CfgTravelItem GetTravelItem(string itemTableId)
    {
        return Tables.TbTravelItem.GetOrDefault(itemTableId);
    }

    // get furniture data row
    public static CfgFurniture GetFurniture(string furnitureTableId)
    {
        return Tables.TbFurniture.GetOrDefault(furnitureTableId);
    }

    // get pet item data row
    public static CfgPetItem GetPetItem(string petItemTableId)
    {
        return Tables.TbPetItem.GetOrDefault(petItemTableId);
    }
}