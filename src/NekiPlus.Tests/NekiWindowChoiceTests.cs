using System.Text;
using NekiPlus.Core;
using Xunit;

namespace NekiPlus.Tests;

public sealed class NekiWindowChoiceTests : IDisposable
{
    private const string NekiStyleIni =
        "\uFEFFOsuFolder = C:\\osu!\r\nFullyOffline = false\r\nSkipLauncher = false\r\n";

    private readonly string root =
        Path.Combine(Path.GetTempPath(), "nekiplus-choice-" + Guid.NewGuid().ToString("N"));

    public NekiWindowChoiceTests()
    {
        Directory.CreateDirectory(Path.Combine(root, "install"));
        Directory.CreateDirectory(Path.Combine(root, "game"));
    }

    private string GameIni => Path.Combine(root, "game", "neki.ini");
    private string OriginalIni => Path.Combine(root, "install", "neki.ini");
    private string OriginalExe => Path.Combine(root, "install", "neki.exe");

    public void Dispose()
    {
        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void WriteChangesOnlyTheSkipLauncherLine()
    {
        WriteRaw(GameIni, NekiStyleIni);

        NekiIni.WriteSkipLauncher(GameIni, skip: true);

        string expected = NekiStyleIni.Replace("SkipLauncher = false", "SkipLauncher = true");
        Assert.Equal(expected, ReadRaw(GameIni));
    }

    [Fact]
    public void WriteAddsAMissingLine()
    {
        WriteRaw(GameIni, "\uFEFFOsuFolder = C:\\osu!");

        NekiIni.WriteSkipLauncher(GameIni, skip: false);

        Assert.Equal("\uFEFFOsuFolder = C:\\osu!\r\nSkipLauncher = false\r\n", ReadRaw(GameIni));
    }

    [Fact]
    public void WriteKeepsAFileWithoutBomWithoutBom()
    {
        WriteRaw(GameIni, "SkipLauncher = false\n");

        NekiIni.WriteSkipLauncher(GameIni, skip: true);

        Assert.Equal("SkipLauncher = true\n", ReadRaw(GameIni));
    }

    [Fact]
    public void ReadFindsTheValueAndIgnoresJunk()
    {
        WriteRaw(GameIni, "\uFEFFskiplauncher=TRUE\r\n");
        Assert.True(NekiIni.ReadSkipLauncher(GameIni));

        WriteRaw(GameIni, "SkipLauncher = maybe\r\n");
        Assert.Null(NekiIni.ReadSkipLauncher(GameIni));

        Assert.Null(NekiIni.ReadSkipLauncher(Path.Combine(root, "missing.ini")));
    }

    [Fact]
    public void LoadPrefersGameIniOverOriginal()
    {
        WriteRaw(OriginalIni, "SkipLauncher = false\r\n");
        WriteRaw(GameIni, "SkipLauncher = true\r\n");
        NekiWindowChoice choice = new NekiWindowChoice(GameIni);

        choice.Load(OriginalExe);

        Assert.False(choice.ShowsNekiWindow);
    }

    [Fact]
    public void LoadFallsBackToOriginalThenToShowing()
    {
        NekiWindowChoice choice = new NekiWindowChoice(GameIni);

        choice.Load(OriginalExe);
        Assert.True(choice.ShowsNekiWindow);

        WriteRaw(OriginalIni, "SkipLauncher = true\r\n");
        choice.Load(OriginalExe);
        Assert.False(choice.ShowsNekiWindow);

        choice.Load(originalExe: null);
        Assert.True(choice.ShowsNekiWindow);
    }

    [Fact]
    public void PickSavesRightAwayWhenGameIniExists()
    {
        WriteRaw(GameIni, NekiStyleIni);
        NekiWindowChoice choice = new NekiWindowChoice(GameIni);

        choice.Pick(showsNekiWindow: false);

        Assert.True(NekiIni.ReadSkipLauncher(GameIni));
    }

    [Fact]
    public void PickBeforeFirstLaunchIsHeldUntilApply()
    {
        WriteRaw(OriginalIni, NekiStyleIni);
        NekiWindowChoice choice = new NekiWindowChoice(GameIni);

        choice.Pick(showsNekiWindow: false);
        Assert.False(File.Exists(GameIni));

        File.Copy(OriginalIni, GameIni);
        choice.Apply();

        Assert.True(NekiIni.ReadSkipLauncher(GameIni));
        Assert.Equal(NekiStyleIni, ReadRaw(OriginalIni));
    }

    private static void WriteRaw(string path, string text)
    {
        File.WriteAllBytes(path, Encoding.UTF8.GetBytes(text));
    }

    private static string ReadRaw(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        return new UTF8Encoding(false).GetString(bytes);
    }
}
