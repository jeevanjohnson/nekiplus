using NekiTailored.Core;
using Xunit;

namespace NekiTailored.Tests;

public sealed class NekiLocatorTests
{
    [Fact]
    public void SavedPathWinsOverDefault()
    {
        using FakeInstall saved = new FakeInstall();
        using FakeInstall fallback = new FakeInstall();

        Assert.Equal(saved.OriginalExe, NekiLocator.Find(saved.OriginalExe, fallback.OriginalExe));
    }

    [Fact]
    public void MissingSavedPathFallsBackToDefault()
    {
        using FakeInstall fallback = new FakeInstall();

        Assert.Equal(fallback.OriginalExe, NekiLocator.Find(@"C:\nowhere\neki.exe", fallback.OriginalExe));
    }

    [Fact]
    public void ExeWithoutDataFolderIsNotNeki()
    {
        using FakeInstall install = new FakeInstall();
        Directory.Delete(Path.Combine(install.InstallFolder, "data"), recursive: true);

        Assert.Null(NekiLocator.Find(install.OriginalExe, install.OriginalExe));
    }

    [Fact]
    public void SettingsRoundTrip()
    {
        using FakeInstall install = new FakeInstall();

        new LauncherSettings(install.OriginalExe).Save(install.Root);

        Assert.Equal(install.OriginalExe, LauncherSettings.Load(install.Root).NekiExePath);
    }
}
