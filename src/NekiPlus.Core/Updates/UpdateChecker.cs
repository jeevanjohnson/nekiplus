using System.Net.Http.Json;

namespace NekiPlus.Core.Updates;

public sealed class UpdateChecker
{
    public const string LatestReleaseUrl =
        "https://api.github.com/repos/jeevanjohnson/nekiplus/releases/latest";
    public const string ExeAssetName = "nekiplus.exe";

    private readonly HttpClient http;
    private readonly Version currentVersion;

    public UpdateChecker(HttpClient http, Version currentVersion)
    {
        this.http = http;
        this.currentVersion = AppVersion.Normalize(currentVersion);
    }

    public async Task<AvailableUpdate?> FindAsync(CancellationToken cancel)
    {
        GitHubRelease? release = await http.GetFromJsonAsync<GitHubRelease>(LatestReleaseUrl, cancel);
        return release == null ? null : NewerThanCurrent(release);
    }

    private AvailableUpdate? NewerThanCurrent(GitHubRelease release)
    {
        Version? latest = AppVersion.FromTag(release.TagName);
        if (latest == null || latest <= currentVersion)
        {
            return null;
        }
        GitHubAsset? exe = release.Assets.FirstOrDefault(asset => asset.Name == ExeAssetName);
        return exe == null ? null : new AvailableUpdate(latest, exe.DownloadUrl);
    }
}
