using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace NekiPlus.Runtime.Pictures
{
    // neki keeps a profile picture only as a still jpg. The gif it came from
    // is saved next to it, named after what is in the jpg. neki moves and
    // copies the jpg with its profile, and so the gif is still found.
    public static class GifShelf
    {
        private const string StillStart = "profile_";
        private const string StillEnd = ".jpg";
        private const string GifStart = "nekiplus_";
        private const string GifEnd = ".gif";

        private static readonly byte[] GifMark =
            { (byte)'G', (byte)'I', (byte)'F', (byte)'8' };

        public static bool IsStill(string path)
        {
            string name = Path.GetFileName(path);
            return name.StartsWith(StillStart, StringComparison.Ordinal)
                && name.EndsWith(StillEnd, StringComparison.Ordinal);
        }

        // A still picture can look just like the first frame of an old gif,
        // so that gif has to go.
        public static void Put(string picked, string still)
        {
            string gif = GifOf(still);
            if (!IsGif(picked))
            {
                File.Delete(gif);
            }
            else if (!IsSameFile(picked, gif))
            {
                File.Copy(picked, gif, overwrite: true);
            }
        }

        public static byte[]? Read(string still)
        {
            string gif = GifOf(still);
            return File.Exists(gif) ? File.ReadAllBytes(gif) : null;
        }

        // The gifs are listed first: one that is saved meanwhile stays.
        public static void DropUnused(string folder)
        {
            string[] gifs = Directory.GetFiles(
                folder, GifStart + "*" + GifEnd);
            if (gifs.Length == 0)
            {
                return;
            }
            HashSet<string> used = new HashSet<string>(
                Directory.GetFiles(folder, StillStart + "*" + StillEnd)
                    .Select(GifOf),
                StringComparer.OrdinalIgnoreCase);
            foreach (string gif in gifs.Where(gif => !used.Contains(gif)))
            {
                File.Delete(gif);
            }
        }

        private static string GifOf(string still)
        {
            using SHA256 hasher = SHA256.Create();
            using FileStream file = File.OpenRead(still);
            string hash = BitConverter.ToString(hasher.ComputeHash(file))
                .Replace("-", string.Empty).ToLowerInvariant();
            return Path.Combine(
                Path.GetDirectoryName(still)!, GifStart + hash + GifEnd);
        }

        private static bool IsGif(string path)
        {
            using FileStream file = File.OpenRead(path);
            return GifMark.All(letter => file.ReadByte() == letter);
        }

        private static bool IsSameFile(string one, string other)
        {
            return string.Equals(Path.GetFullPath(one),
                Path.GetFullPath(other), StringComparison.OrdinalIgnoreCase);
        }
    }
}
