using System.Security.Cryptography;
using NekiAvatarPatch;

namespace NekiPlus.Core;

public sealed class PatchedGame
{
    private const string ExeName = "neki.exe";
    private const string IniName = "neki.ini";
    private const string DataName = "data";
    private const string StampName = "patched-from.txt";

    private readonly string gameFolder;

    public PatchedGame(string gameFolder)
    {
        this.gameFolder = gameFolder;
    }

    public string ExePath => Path.Combine(gameFolder, ExeName);

    public string IniPath => Path.Combine(gameFolder, IniName);

    public string RuntimePath => Path.Combine(gameFolder, GameRuntime.FileName);

    public PrepareResult Prepare(string originalExe)
    {
        string originalFolder = Path.GetDirectoryName(originalExe)!;
        Directory.CreateDirectory(gameFolder);

        bool copiedData = CopyDataOnce(originalFolder);
        CopyIniOnce(originalFolder);
        bool patched = PatchIfStale(originalExe);
        WriteRuntimeIfChanged();

        return new PrepareResult(copiedData, patched);
    }

    private bool CopyDataOnce(string originalFolder)
    {
        string target = Path.Combine(gameFolder, DataName);
        if (Directory.Exists(target))
        {
            return false;
        }
        string partial = target + ".partial";
        if (Directory.Exists(partial))
        {
            Directory.Delete(partial, recursive: true);
        }
        CopyFolder(Path.Combine(originalFolder, DataName), partial);
        Directory.Move(partial, target);
        return true;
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

    private bool PatchIfStale(string originalExe)
    {
        string wantedStamp = Stamp(originalExe);
        string stampPath = Path.Combine(gameFolder, StampName);
        bool upToDate = File.Exists(ExePath)
            && File.Exists(stampPath)
            && File.ReadAllText(stampPath) == wantedStamp;
        if (upToDate)
        {
            return false;
        }

        string fresh = ExePath + ".new";
        NekiPatcher.Patch(originalExe, fresh);
        File.Move(fresh, ExePath, overwrite: true);
        File.WriteAllText(stampPath, wantedStamp);
        return true;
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

    private static void CopyFolder(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        }
        foreach (string folder in Directory.GetDirectories(source))
        {
            CopyFolder(folder, Path.Combine(target, Path.GetFileName(folder)));
        }
    }
}

public sealed record PrepareResult(bool CopiedData, bool Patched);
