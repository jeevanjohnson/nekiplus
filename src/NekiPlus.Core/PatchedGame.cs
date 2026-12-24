using System.Security.Cryptography;
using NekiAvatarPatch;
using NekiPlus.Core.Launching;

namespace NekiPlus.Core;

public sealed class PatchedGame
{
    private const string ExeName = "neki.exe";
    private const string IniName = "neki.ini";
    private const string DataName = "data";
    private const string StampName = "patched-from.txt";

    private readonly string gameFolder;
    private readonly Action<string, string> patch;

    public PatchedGame(string gameFolder)
        : this(gameFolder, NekiPatcher.Patch)
    {
    }

    public PatchedGame(string gameFolder, Action<string, string> patch)
    {
        this.gameFolder = gameFolder;
        this.patch = patch;
    }

    public string ExePath => Path.Combine(gameFolder, ExeName);

    public string IniPath => Path.Combine(gameFolder, IniName);

    public string RuntimePath => Path.Combine(gameFolder, GameRuntime.FileName);

    public PrepareResult Prepare(string originalExe, LaunchProgress? progress = null)
    {
        string originalFolder = Path.GetDirectoryName(originalExe)!;
        Directory.CreateDirectory(gameFolder);

        bool needsData = !Directory.Exists(DataPath);
        string wantedStamp = Stamp(originalExe);
        bool needsPatch = IsStale(wantedStamp);
        progress?.Plan(copiesFiles: needsData, patchesNeki: needsPatch);

        if (needsData)
        {
            progress?.Start(LaunchStep.CopyingFiles);
            CopyData(originalFolder, progress);
        }
        CopyIniOnce(originalFolder);
        if (needsPatch)
        {
            progress?.Start(LaunchStep.PatchingNeki);
            Patch(originalExe, wantedStamp);
        }
        WriteRuntimeIfChanged();

        return new PrepareResult(needsData, needsPatch);
    }

    private string DataPath => Path.Combine(gameFolder, DataName);

    private string StampPath => Path.Combine(gameFolder, StampName);

    private void CopyData(string originalFolder, LaunchProgress? progress)
    {
        string partial = DataPath + ".partial";
        if (Directory.Exists(partial))
        {
            Directory.Delete(partial, recursive: true);
        }
        FolderCopy.Copy(
            Path.Combine(originalFolder, DataName),
            partial,
            part => progress?.ReportCopied(part));
        Directory.Move(partial, DataPath);
    }

    private void CopyIniOnce(string originalFolder)
    {
        string source = Path.Combine(originalFolder, IniName);
        string target = Path.Combine(gameFolder, IniName);
        if (File.Exists(source) && !File.Exists(target))
        {
            File.Copy(source, target);
        }
    }

    private bool IsStale(string wantedStamp)
    {
        bool upToDate = File.Exists(ExePath)
            && File.Exists(StampPath)
            && File.ReadAllText(StampPath) == wantedStamp;
        return !upToDate;
    }

    private void Patch(string originalExe, string wantedStamp)
    {
        string fresh = ExePath + ".new";
        patch(originalExe, fresh);
        File.Move(fresh, ExePath, overwrite: true);
        File.WriteAllText(StampPath, wantedStamp);
    }

    // The patched exe calls into this library, so it must always match the patcher that made the exe.
    private void WriteRuntimeIfChanged()
    {
        byte[] wanted = GameRuntime.Bytes();
        bool upToDate = File.Exists(RuntimePath) && File.ReadAllBytes(RuntimePath).AsSpan().SequenceEqual(wanted);
        if (!upToDate)
        {
            File.WriteAllBytes(RuntimePath, wanted);
        }
    }

    private static string Stamp(string originalExe)
    {
        byte[] hash = SHA256.HashData(File.ReadAllBytes(originalExe));
        return Convert.ToHexString(hash) + " " + NekiPatcher.BuildId();
    }
}

public sealed record PrepareResult(bool CopiedData, bool Patched);
