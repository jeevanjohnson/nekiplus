using System.Collections.Generic;
using System.IO;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;

namespace ScreenCheck
{
    // A throwaway neki folder, its settings and the replay to use.
    public sealed class GameFolder
    {
        public GameFolder(string osuFolder, string folder, string replay, string map)
        {
            folder = Path.GetFullPath(folder);
            string data = Path.Combine(folder, "data");
            Files = new GameFiles(Path.Combine(folder, "neki-render.exe"), osuFolder,
                Path.Combine(folder, "cache"), name => Path.Combine(
                    data, name.EndsWith(".db") ? "databases" : "config", name));
            Settings = new LiveSettings(ReadSettings());
            Score = ScoreMap.Read(replay, map);
        }

        public GameFiles Files { get; }

        public LiveSettings Settings { get; }

        public ScoreMap Score { get; }

        private Dictionary<string, object> ReadSettings()
        {
            Dictionary<string, string> values = File
                .ReadAllLines(Files.DataFile(Files.PlayerConfigName))
                .Where(line => ConfigText.Key(line).Length > 0)
                .GroupBy(ConfigText.Key)
                .ToDictionary(lines => lines.Key, lines => ValueOf(lines.Last()));
            values[LiveSettings.SpeedKey] = LiveSettings.Fast;
            values[LiveSettings.PauseKey] = "0";
            values[LiveSettings.NameKey] = "{title}";
            values[LiveSettings.FolderKey] = string.Empty;
            values[LiveSettings.TabKey] = "video";
            values[LiveSettings.VolumeKey] = "0";
            values["Username"] = QueueCheck.FakeName;
            values["Password"] = QueueCheck.FakePassword;
            return values.ToDictionary(
                pair => pair.Key, pair => (object)new FakeSetting(pair.Value));
        }

        private static string ValueOf(string line)
        {
            return line.Substring(line.IndexOf('=') + 1).Trim();
        }
    }
}
