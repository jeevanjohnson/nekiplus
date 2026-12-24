namespace NekiPlus.Core.Updates;

public static class AppVersion
{
    public static Version? FromTag(string tag)
    {
        string number = tag.TrimStart('v', 'V');
        return Version.TryParse(number, out Version? version) ? Normalize(version) : null;
    }

    // The tag of the version's release.
    public static string Label(Version version)
    {
        Version plain = Normalize(version);
        return "v" + plain.ToString(plain.Build == 0 ? 2 : 3);
    }

    public static Version Normalize(Version version)
    {
        return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
    }
}
