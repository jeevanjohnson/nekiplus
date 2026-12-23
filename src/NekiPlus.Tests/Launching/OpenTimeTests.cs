using NekiPlus.Core.Launching;
using Xunit;

namespace NekiPlus.Tests.Launching;

public sealed class OpenTimeTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("nekiplus-test-");
    private readonly OpenTime openTime;

    public OpenTimeTests()
    {
        openTime = new OpenTime(folder.FullName, OpenGoal.MainMenu);
    }

    [Fact]
    public void StartsWithTheGuess()
    {
        Assert.Equal(OpenTime.MenuGuess, openTime.Load());
    }

    [Fact]
    public void RemembersTheLastTimeOfEachGoalApart()
    {
        OpenTime window = new OpenTime(folder.FullName, OpenGoal.NekiWindow);
        openTime.Save(TimeSpan.FromSeconds(7.25));

        Assert.Equal(TimeSpan.FromSeconds(7.25), openTime.Load());
        Assert.Equal(OpenTime.WindowGuess, window.Load());
    }

    [Theory]
    [InlineData("nonsense", 5)]
    [InlineData("NaN", 5)]
    [InlineData("0", 0.5)]
    [InlineData("-3", 0.5)]
    [InlineData("9999", 60)]
    public void NeverLoadsATimeThatBreaksTheBar(string saved, double expectedSeconds)
    {
        File.WriteAllText(Path.Combine(folder.FullName, "menu-open-seconds.txt"), saved);

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), openTime.Load());
    }

    public void Dispose()
    {
        folder.Delete(recursive: true);
    }
}
