using NekiPlus.Runtime.Rendering.Remote;
using Xunit;

namespace NekiPlus.Tests.Rendering.Remote;

public sealed class RemoteModeTests : IDisposable
{
    private readonly string file = Path.GetTempFileName();

    public void Dispose()
    {
        File.Delete(file);
    }

    [Theory]
    [InlineData("SkipLauncher = true\nFullyOffline = true\n", true)]
    [InlineData("FullyOffline=true", true)]
    [InlineData("FullyOffline = false\n", false)]
    [InlineData("# FullyOffline = true\n", false)]
    [InlineData("", false)]
    public void Only_an_offline_neki_can_be_steered(string text, bool expected)
    {
        File.WriteAllText(file, text);

        Assert.Equal(expected, RemoteMode.StartsOffline(file));
    }

    [Fact]
    public void A_neki_without_the_file_cannot_be_steered()
    {
        Assert.False(RemoteMode.StartsOffline(file + ".missing"));
    }

    [Fact]
    public void Nothing_changes_for_a_player()
    {
        Assert.False(RemoteMode.IsOn);
        Assert.True(RemoteMode.IsActive(true));
        Assert.False(RemoteMode.IsActive(false));
    }
}
