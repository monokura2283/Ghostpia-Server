using System.IO;
using System.Reflection;

namespace Uholumin.Ghostmon;

public class GameCommon
{
    public static string GetRootDirectory()
    {
        var binDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        var rootDirectory = Path.GetFullPath(Path.Combine(binDirectory, ".."));
        // log.LogInformation($"Path - {path}");
        return rootDirectory;
    }
}