using NekiTailored.Core;

namespace NekiTailored.Tests;

public sealed class FakeInstall : IDisposable
{
    public FakeInstall()
    {
        Root = Path.Combine(Path.GetTempPath(), "neki-tailored-test-" + Guid.NewGuid().ToString("N"));
        InstallFolder = Path.Combine(Root, "install");
        GameFolder = Path.Combine(Root, "game");
        Directory.CreateDirectory(Path.Combine(InstallFolder, "data", "profiles"));
        File.WriteAllText(Path.Combine(InstallFolder, "data", "profiles", "profile.txt"), "original");
        File.WriteAllText(Path.Combine(InstallFolder, "neki.ini"), "ini=original");
        File.Copy(RealNekiExe(), OriginalExe);
    }

    public string Root { get; }
    public string InstallFolder { get; }
    public string GameFolder { get; }
    public string OriginalExe => Path.Combine(InstallFolder, "neki.exe");

    private static string RealNekiExe()
    {
        string path = Environment.GetEnvironmentVariable("ORIGINAL_EXE")
            ?? NekiLocator.DefaultInstallPath();
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Set ORIGINAL_EXE to a real neki.exe", path);
        }
        return path;
    }

    public void Dispose()
    {
        Directory.Delete(Root, recursive: true);
    }
}
