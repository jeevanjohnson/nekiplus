using Xunit;
using NekiPlus.Core.Updates;
using NekiPlus.Runtime.Updates;

namespace NekiPlus.Tests;

public sealed class UpdateTests : IDisposable
{
    private const string ExeUrl = "https://example.test/nekiplus.exe";
    private readonly string folder = Path.Combine(Path.GetTempPath(), "nekiplus-update-" + Guid.NewGuid().ToString("N"));
    private readonly FakeHttp fake = new FakeHttp();

    public UpdateTests()
    {
        Directory.CreateDirectory(folder);
    }

    private string ExePath => Path.Combine(folder, "nekiplus.exe");

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("v1.1", "1.1.0")]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("V2.0", "2.0.0")]
    public void TagsBecomeVersions(string tag, string expected)
    {
        Assert.Equal(new Version(expected), AppVersion.FromTag(tag));
    }

    [Fact]
    public void BadTagIsNotAVersion()
    {
        Assert.Null(AppVersion.FromTag("latest"));
    }

    [Theory]
    [InlineData("v1.1", "1.0.0.0", true)]
    [InlineData("v1.0", "1.0.0.0", false)]
    [InlineData("v1.0", "1.1.0.0", false)]
    public async Task OnlyNewerReleasesAreOffered(string tag, string current, bool offered)
    {
        fake.Json(UpdateChecker.LatestReleaseUrl, ReleaseJson(tag, UpdateChecker.ExeAssetName));
        AvailableUpdate? update = await Checker(current).FindAsync(CancellationToken.None);
        Assert.Equal(offered, update != null);
    }

    [Fact]
    public async Task OfferPointsAtTheExeAsset()
    {
        fake.Json(UpdateChecker.LatestReleaseUrl, ReleaseJson("v1.1", UpdateChecker.ExeAssetName));
        AvailableUpdate? update = await Checker("1.0").FindAsync(CancellationToken.None);
        Assert.Equal(new Uri(ExeUrl), update!.DownloadUrl);
        Assert.Equal("v1.1", update.Label);
    }

    [Fact]
    public async Task ReleaseWithoutExeIsNotOffered()
    {
        fake.Json(UpdateChecker.LatestReleaseUrl, ReleaseJson("v1.1", "source.zip"));
        Assert.Null(await Checker("1.0").FindAsync(CancellationToken.None));
    }

    [Fact]
    public async Task InstallSwapsTheExeAndKeepsTheOldCopy()
    {
        File.WriteAllText(ExePath, "old");
        fake.Bytes(ExeUrl, "new"u8.ToArray());
        UpdateInstaller installer = Installer();
        List<float> reports = new List<float>();

        await installer.InstallAsync(Update(), new SyncProgress(reports.Add), CancellationToken.None);

        Assert.Equal("new", File.ReadAllText(ExePath));
        Assert.Equal("old", File.ReadAllText(installer.OldCopyPath));
        Assert.False(File.Exists(installer.DownloadPath));
        Assert.Equal(1f, reports.Last());
    }

    [Fact]
    public async Task FailedDownloadLeavesTheExeAlone()
    {
        File.WriteAllText(ExePath, "old");
        fake.Fails(ExeUrl);
        UpdateInstaller installer = Installer();

        await Assert.ThrowsAsync<HttpRequestException>(
            () => installer.InstallAsync(Update(), new SyncProgress(_ => { }), CancellationToken.None));

        Assert.Equal("old", File.ReadAllText(ExePath));
        Assert.False(File.Exists(installer.OldCopyPath));
        Assert.False(File.Exists(installer.DownloadPath));
    }

    [Fact]
    public async Task TheGameHearsWhichVersionIsOut()
    {
        fake.Json(UpdateChecker.LatestReleaseUrl, ReleaseJson("v1.1", UpdateChecker.ExeAssetName));
        (int exit, UpdateRun run) = await RunErrand(LauncherLink.FindUpdate, "1.0");
        Assert.Equal(0, exit);
        Assert.Equal("v1.1", run.Version);
        (exit, run) = await RunErrand(LauncherLink.FindUpdate, "1.1");
        Assert.Equal(0, exit);
        Assert.Equal("", run.Version);
    }

    [Fact]
    public async Task TheGameCanHaveTheExeReplaced()
    {
        File.WriteAllText(ExePath, "old");
        fake.Json(UpdateChecker.LatestReleaseUrl, ReleaseJson("v1.1", UpdateChecker.ExeAssetName));
        fake.Bytes(ExeUrl, new byte[300_000]);
        (int exit, UpdateRun run) = await RunErrand(LauncherLink.GetUpdate, "1.0");
        Assert.Equal(0, exit);
        Assert.Equal(1, run.Share);
        Assert.Equal(300_000, new FileInfo(ExePath).Length);
    }

    [Theory]
    [InlineData(LauncherLink.FindUpdate)]
    [InlineData(LauncherLink.GetUpdate)]
    public async Task TheGameHearsWhenItFails(string order)
    {
        File.WriteAllText(ExePath, "old");
        (int exit, _) = await RunErrand(order, "1.0");
        Assert.Equal(1, exit);
        Assert.Equal("old", File.ReadAllText(ExePath));
    }

    [Fact]
    public void OldCopyIsRemovedOnStart()
    {
        File.WriteAllText(ExePath, "new");
        string oldCopy = Installer().OldCopyPath;
        File.WriteAllText(oldCopy, "old");

        UpdateInstaller.RemoveOldCopy(ExePath);

        Assert.False(File.Exists(oldCopy));
        Assert.True(File.Exists(ExePath));
    }

    private async Task<(int Exit, UpdateRun Run)> RunErrand(string order, string current)
    {
        StringWriter answer = new StringWriter();
        UpdateErrand errand = new UpdateErrand(new HttpClient(fake), new Version(current), ExePath, answer);
        int exit = await errand.RunAsync(order, CancellationToken.None);
        UpdateRun run = new UpdateRun();
        answer.ToString().Split(Environment.NewLine).ToList().ForEach(run.Read);
        return (exit, run);
    }

    private UpdateChecker Checker(string current)
    {
        return new UpdateChecker(new HttpClient(fake), new Version(current));
    }

    private UpdateInstaller Installer()
    {
        return new UpdateInstaller(new HttpClient(fake), ExePath);
    }

    private static AvailableUpdate Update()
    {
        return new AvailableUpdate(new Version(1, 1, 0), new Uri(ExeUrl));
    }

    private static string ReleaseJson(string tag, string assetName)
    {
        return $$"""
            {"tag_name":"{{tag}}","assets":[{"name":"{{assetName}}","browser_download_url":"{{ExeUrl}}"}]}
            """;
    }

    private sealed class SyncProgress(Action<float> report) : IProgress<float>
    {
        public void Report(float value) => report(value);
    }
}
