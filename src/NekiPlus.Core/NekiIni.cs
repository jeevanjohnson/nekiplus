using System.Text;

namespace NekiPlus.Core;

public static class NekiIni
{
    private const string SkipLauncherKey = "SkipLauncher";
    private const string NewLine = "\r\n";
    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    public static bool? ReadSkipLauncher(string iniPath)
    {
        if (!File.Exists(iniPath))
        {
            return null;
        }
        foreach (string line in ReadText(iniPath, out _).Split('\n'))
        {
            if (IsSkipLauncherLine(line) && bool.TryParse(ValueOf(line), out bool skip))
            {
                return skip;
            }
        }
        return null;
    }

    public static void WriteSkipLauncher(string iniPath, bool skip)
    {
        bool hasBom = true;
        string text = File.Exists(iniPath) ? ReadText(iniPath, out hasBom) : "";
        string newLine = SkipLauncherKey + " = " + (skip ? "true" : "false");
        string updated = ReplaceOrAdd(text, newLine);
        File.WriteAllText(iniPath, updated, new UTF8Encoding(hasBom));
    }

    private static string ReplaceOrAdd(string text, string newLine)
    {
        string[] lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            if (IsSkipLauncherLine(lines[index]))
            {
                bool endsWithReturn = lines[index].EndsWith('\r');
                lines[index] = endsWithReturn ? newLine + "\r" : newLine;
                return string.Join('\n', lines);
            }
        }
        bool needsBreak = text.Length > 0 && !text.EndsWith('\n');
        return text + (needsBreak ? NewLine : "") + newLine + NewLine;
    }

    private static bool IsSkipLauncherLine(string line)
    {
        int equals = line.IndexOf('=');
        if (equals < 0)
        {
            return false;
        }
        string key = line[..equals].Trim();
        return key.Equals(SkipLauncherKey, StringComparison.OrdinalIgnoreCase);
    }

    private static string ValueOf(string line)
    {
        return line[(line.IndexOf('=') + 1)..].Trim();
    }

    private static string ReadText(string iniPath, out bool hasBom)
    {
        byte[] bytes = File.ReadAllBytes(iniPath);
        hasBom = bytes.AsSpan().StartsWith(Bom);
        int start = hasBom ? Bom.Length : 0;
        return Encoding.UTF8.GetString(bytes, start, bytes.Length - start);
    }
}
