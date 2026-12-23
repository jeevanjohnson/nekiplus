using NekiPlus.Core;
using NekiPlus.Core.Launching;
using Xunit;

namespace NekiPlus.Tests.Launching;

public sealed class LaunchProgressTests
{
    private static readonly TimeSpan OpenTime = TimeSpan.FromSeconds(10);
    private readonly HandClock clock = new HandClock();
    private readonly LaunchProgress progress;

    public LaunchProgressTests()
    {
        progress = new LaunchProgress(OpenTime, clock);
    }

    [Fact]
    public void StartsAtZero()
    {
        Assert.Equal(new LaunchMoment(LaunchStep.Starting, 0f), progress.Read());
    }

    [Fact]
    public void AnOpeningOnlyLaunchUsesTheWholeBar()
    {
        progress.Plan(copiesFiles: false, patchesNeki: false);
        progress.Start(LaunchStep.OpeningNeki);
        Assert.Equal(0f, progress.Read().Amount);

        clock.Move(seconds: 5);

        Assert.Equal(0.5f, progress.Read().Amount, tolerance: 0.001f);
    }

    [Fact]
    public void ASlowOpeningWaitsAtNinetyNineUntilNekiIsOpen()
    {
        progress.Plan(copiesFiles: false, patchesNeki: false);
        progress.Start(LaunchStep.OpeningNeki);
        clock.Move(seconds: 500);
        Assert.Equal(0.99f, progress.Read().Amount);

        progress.ReportOpen();

        Assert.Equal(1f, progress.Read().Amount);
    }

    [Fact]
    public void AFirstLaunchSharesTheBarByExpectedTime()
    {
        double total = (LaunchProgress.CopyTime + LaunchProgress.PatchTime + OpenTime).TotalSeconds;
        double copy = LaunchProgress.CopyTime.TotalSeconds;
        double patch = LaunchProgress.PatchTime.TotalSeconds;
        progress.Plan(copiesFiles: true, patchesNeki: true);

        progress.Start(LaunchStep.CopyingFiles);
        clock.Move(seconds: 100);
        Assert.Equal(0f, progress.Read().Amount);
        progress.ReportCopied(0.5f);
        AssertAmount(copy / 2 / total);

        progress.Start(LaunchStep.PatchingNeki);
        AssertAmount(copy / total);
        clock.Move(seconds: 100);
        AssertAmount((copy + patch) / total);

        progress.Start(LaunchStep.OpeningNeki);
        AssertAmount((copy + patch) / total);
    }

    [Fact]
    public void PrepareReportsTheStepsItRuns()
    {
        using FakeInstall install = new FakeInstall();
        PatchedGame game = new PatchedGame(install.GameFolder);

        game.Prepare(install.OriginalExe, progress);
        Assert.Equal(LaunchStep.PatchingNeki, progress.Read().Step);
        Assert.True(progress.Read().Amount > 0.5f);

        LaunchProgress second = new LaunchProgress(OpenTime, clock);
        game.Prepare(install.OriginalExe, second);
        Assert.Equal(new LaunchMoment(LaunchStep.Starting, 0f), second.Read());
    }

    private void AssertAmount(double expected)
    {
        Assert.Equal((float)expected, progress.Read().Amount, tolerance: 0.001f);
    }
}
