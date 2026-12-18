using System.Text.Json;

namespace NekiTailored.Core;

public sealed record LauncherSettings(string? NekiExePath)
{
    private const string FileName = "settings.json";

    public static LauncherSettings Load(string launcherFolder)
    {
        string path = Path.Combine(launcherFolder, FileName);
        if (!File.Exists(path))
        {
            return new LauncherSettings(NekiExePath: null);
        }
        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<LauncherSettings>(json)
            ?? new LauncherSettings(NekiExePath: null);
    }

    public void Save(string launcherFolder)
    {
        JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = true };
        string json = JsonSerializer.Serialize(this, options);
        File.WriteAllText(Path.Combine(launcherFolder, FileName), json);
    }
}
