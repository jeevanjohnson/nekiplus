using System.IO;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class ScoreMap
    {
        public ScoreMap(ReplayFile replay, OsuMapFile map)
        {
            Replay = replay;
            Map = map;
            Mods = ModNames.Short(replay.Mods);
            Speed = ModNames.Speed(replay.Mods);
        }

        public ReplayFile Replay { get; }

        public OsuMapFile Map { get; }

        public string Mods { get; }

        // neki lets players change how fast a speed mod is, so this is only
        // right once the replay has been opened.
        public double Speed { get; set; }

        public string Title => Map.Artist + " - " + Map.Title
            + " [" + Map.Difficulty + "]"
            + (Mods.Length == 0 ? string.Empty : " (" + Mods + ")");

        public string Play => string.Join(" · ", new[]
        {
            Map.Difficulty, Replay.Player, Mods,
        }.Where(word => word.Length > 0));

        public string ShortTitle => Map.Title;

        public VideoName VideoName => new VideoName(Replay.Player,
            Map.Artist, Map.Title, Map.Difficulty, Mods);

        public static ScoreMap Read(string replayPath, string mapPath)
        {
            return new ScoreMap(
                ReplayFile.Read(replayPath), OsuMapFile.Read(mapPath));
        }

        public string CopyReplay(string folder, string name)
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, name + ".osr");
            File.Copy(Replay.Path, path, true);
            return path;
        }
    }
}
