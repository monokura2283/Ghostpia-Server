using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace Uholumin.Ghostmon;

public class ConfigHandler
{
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
}