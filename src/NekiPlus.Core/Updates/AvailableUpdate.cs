namespace NekiPlus.Core.Updates;

public sealed record AvailableUpdate(Version Version, Uri DownloadUrl)
{
    public string Label => "v" + Version.ToString(Version.Build == 0 ? 2 : 3);
}
