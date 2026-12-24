namespace NekiPlus.Core.Updates;

public sealed record AvailableUpdate(Version Version, Uri DownloadUrl)
{
    public string Label => AppVersion.Label(Version);
}
