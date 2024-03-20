using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using cfg;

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


    public ConfigHandler()
    {
        _tables ??= new cfg.Tables(ConfigHandler.LoadJson);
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