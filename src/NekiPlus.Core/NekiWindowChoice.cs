namespace NekiPlus.Core;

public sealed class NekiWindowChoice
{
    private const string IniName = "neki.ini";
    private readonly string gameIni;

    public NekiWindowChoice(string gameIni)
    {
        this.gameIni = gameIni;
    }

    public bool ShowsNekiWindow { get; private set; } = true;

    public void Load(string? originalExe)
    {
        bool? skip = NekiIni.ReadSkipLauncher(gameIni) ?? ReadOriginal(originalExe);
        ShowsNekiWindow = skip != true;
    }

    public void Pick(bool showsNekiWindow)
    {
        ShowsNekiWindow = showsNekiWindow;
        if (File.Exists(gameIni))
        {
            Apply();
        }
    }

    public void Apply()
    {
        NekiIni.WriteSkipLauncher(gameIni, skip: !ShowsNekiWindow);
    }

    private static bool? ReadOriginal(string? originalExe)
    {
        if (originalExe == null)
        {
            return null;
        }
        string originalIni = Path.Combine(Path.GetDirectoryName(originalExe)!, IniName);
        return NekiIni.ReadSkipLauncher(originalIni);
    }
}
