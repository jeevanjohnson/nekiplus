using System;
using System.IO;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class FfmpegFinder
    {
        private const string FileName = "ffmpeg.exe";

        public static string? Find(string gameFolder)
        {
            string searched =
                Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            return Find(gameFolder, searched, File.Exists);
        }

        public static string? Find(
            string gameFolder, string searched, Func<string, bool> exists)
        {
            char[] unwanted = Path.GetInvalidPathChars();
            return new[] { gameFolder }
                .Concat(searched.Split(Path.PathSeparator))
                .Select(folder => folder.Trim().Trim('"'))
                .Where(folder => folder.Length > 0
                    && folder.IndexOfAny(unwanted) < 0)
                .Select(folder => Path.Combine(folder, FileName))
                .FirstOrDefault(exists);
        }
    }
}
