using NekiPlus.Core;
using Xunit;

namespace NekiPlus.Tests;

public sealed class PatchedGameTests
{
    [Fact]
    public void FirstPrepareCopiesDataAndIniAndWritesPatchedExe()
    {
        using FakeInstall install = new FakeInstall();
        PatchedGame game = new PatchedGame(install.GameFolder);

        PrepareResult result = game.Prepare(install.OriginalExe);

        Assert.True(result.CopiedData);
        Assert.True(result.Patched);
        Assert.Equal("original", ReadGameFile(install, "data", "profiles", "profile.txt"));
        Assert.Equal("ini=original", ReadGameFile(install, "neki.ini"));
        Assert.NotEqual(File.ReadAllBytes(install.OriginalExe), File.ReadAllBytes(game.ExePath));
        Assert.False(File.Exists(game.ExePath + ".new"));
    }

    [Fact]
    public void PrepareWritesTheRuntimeLibraryNextToThePatchedExe()
    {
        using FakeInstall install = new FakeInstall();
        PatchedGame game = new PatchedGame(install.GameFolder);
        game.Prepare(install.OriginalExe);
        File.WriteAllText(game.RuntimePath, "stale");

        game.Prepare(install.OriginalExe);

        Assert.Equal(NekiAvatarPatch.GameRuntime.Bytes(), File.ReadAllBytes(game.RuntimePath));
    }

    [Fact]
    public void SecondPrepareChangesNothing()
    {
        using FakeInstall install = new FakeInstall();
        PatchedGame game = new PatchedGame(install.GameFolder);
        game.Prepare(install.OriginalExe);
        DateTime firstWrite = File.GetLastWriteTimeUtc(game.ExePath);

        PrepareResult result = game.Prepare(install.OriginalExe);

        Assert.False(result.CopiedData);
        Assert.False(result.Patched);
        Assert.Equal(firstWrite, File.GetLastWriteTimeUtc(game.ExePath));
    }

    [Fact]
    public void PrepareKeepsGameProgressButRepatchesWhenNekiChanges()
    {
        using FakeInstall install = new FakeInstall();
        PatchedGame game = new PatchedGame(install.GameFolder);
        game.Prepare(install.OriginalExe);
        WriteGameFile(install, "played", "data", "profiles", "profile.txt");
        WriteGameFile(install, "ini=played", "neki.ini");
        File.AppendAllText(install.OriginalExe, "\0");

        PrepareResult result = game.Prepare(install.OriginalExe);

        Assert.True(result.Patched);
        Assert.False(result.CopiedData);
        Assert.Equal("played", ReadGameFile(install, "data", "profiles", "profile.txt"));
        Assert.Equal("ini=played", ReadGameFile(install, "neki.ini"));
    }

    [Fact]
    public void PrepareRepatchesWhenPatchedExeIsMissing()
    {
        using FakeInstall install = new FakeInstall();
        PatchedGame game = new PatchedGame(install.GameFolder);
        game.Prepare(install.OriginalExe);
        File.Delete(game.ExePath);

        PrepareResult result = game.Prepare(install.OriginalExe);

        Assert.True(result.Patched);
        Assert.True(File.Exists(game.ExePath));
    }

    [Fact]
    public void PrepareLeavesTheOriginalInstallUntouched()
    {
        using FakeInstall install = new FakeInstall();
        byte[] before = File.ReadAllBytes(install.OriginalExe);

        new PatchedGame(install.GameFolder).Prepare(install.OriginalExe);

        Assert.Equal(before, File.ReadAllBytes(install.OriginalExe));
        Assert.Equal(new[] { "data", "neki.exe", "neki.ini" }, ListNames(install.InstallFolder));
    }

    private static string ReadGameFile(FakeInstall install, params string[] parts)
    {
        return File.ReadAllText(Path.Combine(install.GameFolder, Path.Combine(parts)));
    }

    private static void WriteGameFile(FakeInstall install, string text, params string[] parts)
    {
        File.WriteAllText(Path.Combine(install.GameFolder, Path.Combine(parts)), text);
    }

    private static string[] ListNames(string folder)
    {
        return Directory.GetFileSystemEntries(folder)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order()
            .ToArray();
    }
}
