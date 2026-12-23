using System.IO;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class ShortPath
    {
        private const int MostLetters = 34;

        // Keeps the drive and the last folder, which say the most.
        public static string Of(string folder)
        {
            if (folder.Length <= MostLetters)
            {
                return folder;
            }
            return Path.GetPathRoot(folder) + "…\\"
                + Path.GetFileName(folder.TrimEnd('\\'));
        }
    }
}
