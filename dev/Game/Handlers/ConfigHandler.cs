using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using cfg;
using Newtonsoft.Json;

namespace Uholumin.Ghostmon;

public class ConfigHandler
{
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
        var rootDirectory = GetRootDirectory();
        var configTableDirectory = Path.Combine(rootDirectory, "Configs");
        var data = File.ReadAllText(Path.Combine(configTableDirectory, "EcoDatabase.json"));
        _itemLookupDatabase = JsonConvert.DeserializeObject<Dictionary<string, string>>(data);
        return _itemLookupDatabase;
    }

    public static async Task<string> LoadConfigAsync(string file, string fileExt = ".json")
    {
        var rootDirectory = GetRootDirectory();
        var configTableDirectory = Path.Combine(rootDirectory, "ConfigTable");
        var data = await File.ReadAllTextAsync(Path.Combine(configTableDirectory, file));
        return data;
    }

    public static string GetRootDirectory()
    {
        var binDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        var rootDirectory = Path.GetFullPath(Path.Combine(binDirectory, ".."));
        // log.LogInformation($"Path - {path}");
        return rootDirectory;
    }


    /// <summary>
    ///  luban loader
    /// </summary>
    /// <param name="file"></param>
    /// <returns></returns>
    public static JsonElement LoadJson(string file)
    {
        var rootDirectory = GetRootDirectory();
        var jsonDirectory = Path.Combine(rootDirectory, "json");
        return JsonDocument.Parse(System.IO.File.ReadAllBytes(Path.Combine(jsonDirectory, file + ".json")))
            .RootElement;
    }
}