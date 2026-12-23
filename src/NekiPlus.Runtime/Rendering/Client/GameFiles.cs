using System;
using System.IO;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class GameFiles
    {
        private readonly Func<string, string> dataFile;

        public GameFiles(string executable, string osuFolder,
            string cacheFolder, Func<string, string> dataFile)
        {
            Executable = executable;
            OsuFolder = osuFolder;
            WorkFolder = Path.Combine(cacheFolder, "nekiplus renders");
            this.dataFile = dataFile;
        }

        public string Executable { get; }

        public string Folder => Path.GetDirectoryName(Executable)!;

        public string OsuFolder { get; }

        public string WorkFolder { get; }

        public string UsualExports => Path.Combine(Folder, "Exports");

        public string PlayerConfigName
        {
            get
            {
                char[] unwanted = Path.GetInvalidFileNameChars();
                return "neki." + string.Concat(Environment.UserName
                    .Where(letter => letter != '.'
                        && !unwanted.Contains(letter))) + ".cfg";
            }
        }

        public string DataFile(string name)
        {
            return dataFile(name);
        }
    }
}
