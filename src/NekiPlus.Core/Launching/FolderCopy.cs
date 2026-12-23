namespace NekiPlus.Core.Launching;

public static class FolderCopy
{
    public static void Copy(string source, string target, Action<float> reportPart)
    {
        Directory.CreateDirectory(target);
        foreach (string folder in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(TargetOf(folder, source, target));
        }

        string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
        for (int index = 0; index < files.Length; index++)
        {
            File.Copy(files[index], TargetOf(files[index], source, target));
            reportPart((index + 1f) / files.Length);
        }
    }

    private static string TargetOf(string path, string source, string target)
    {
        return Path.Combine(target, Path.GetRelativePath(source, path));
    }
}
