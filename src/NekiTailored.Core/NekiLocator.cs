namespace NekiTailored.Core;

public static class NekiLocator
{
    public static string DefaultInstallPath()
    {
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(programs, "Programs", "neki", "neki.exe");
    }

    public static string? Find(string? savedPath, string defaultPath)
    {
        if (IsNekiExe(savedPath))
        {
            return savedPath;
        }
        return IsNekiExe(defaultPath) ? defaultPath : null;
    }

    public static bool IsNekiExe(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }
        string folder = Path.GetDirectoryName(path)!;
        return Directory.Exists(Path.Combine(folder, "data"));
    }
}
