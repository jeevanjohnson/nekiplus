using System.IO;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class FileMirror
    {
        public static void CopyFile(string from, string to)
        {
            FileInfo source = new FileInfo(from);
            FileInfo target = new FileInfo(to);
            if (!source.Exists)
            {
                if (target.Exists)
                {
                    target.Delete();
                }
                return;
            }
            if (target.Exists && target.Length == source.Length
                && target.LastWriteTimeUtc == source.LastWriteTimeUtc)
            {
                return;
            }
            Directory.CreateDirectory(target.DirectoryName!);
            source.CopyTo(to, true);
        }

        public static void CopyFolder(string from, string to)
        {
            if (!Directory.Exists(from))
            {
                return;
            }
            Directory.CreateDirectory(to);
            string[] names = Directory.GetFiles(from)
                .Select(path => Path.GetFileName(path)!).ToArray();
            foreach (string old in Directory.GetFiles(to)
                .Where(path => !names.Contains(Path.GetFileName(path))))
            {
                File.Delete(old);
            }
            foreach (string name in names)
            {
                CopyFile(Path.Combine(from, name), Path.Combine(to, name));
            }
        }
    }
}
