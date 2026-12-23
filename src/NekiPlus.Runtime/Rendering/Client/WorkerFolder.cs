using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    // A small neki install of its own, so a hidden neki never writes to the
    // files of the one the player is using.
    public sealed class WorkerFolder
    {
        public const string ExecutableName = "neki-render.exe";

        private const string RuntimeName = "NekiPlus.Runtime.dll";
        private const string HudPictures = "HUD images";
        private const string MapGammas = "neki.gamma.json";
        private static readonly string[] SharedConfigs =
        {
            "neki.cfg", "neki.hitsounds.json", "neki.maniaspeed.json",
        };
        private static readonly string[] Databases =
        {
            "osu!.neki.db", "scores.neki.db", "collection.neki.db",
            "presence.neki.db", "neki.sync", "neki.checkpoints",
        };

        // Changing a setting quickly can prepare the same folder twice.
        private static readonly ConcurrentDictionary<string, object> Locks =
            new ConcurrentDictionary<string, object>();

        private readonly GameFiles files;
        private readonly string folder;

        public WorkerFolder(GameFiles files, string name)
        {
            this.files = files;
            folder = Path.Combine(files.WorkFolder, name);
        }

        public string Executable => Path.Combine(folder, ExecutableName);

        public string JobPath => Path.Combine(folder, "job.json");

        private string Data => Path.Combine(folder, "data");

        private string Config => Path.Combine(Data, "config");

        public string Prepare(WorkerJob job, RenderChoices choices,
            IReadOnlyDictionary<string, string> settings, string replay)
        {
            lock (Locks.GetOrAdd(folder, _ => new object()))
            {
                CopyProgram();
                CopyData();
                WriteSettings(job, choices, settings);
                string copy = Path.Combine(folder, "replay.osr");
                File.Copy(replay, copy, true);
                job.Write(JobPath);
                return copy;
            }
        }

        public void ForgetJob()
        {
            File.Delete(JobPath);
        }

        private void CopyProgram()
        {
            Directory.CreateDirectory(folder);
            FileMirror.CopyFile(files.Executable, Executable);
            FileMirror.CopyFile(
                Path.Combine(files.Folder, RuntimeName),
                Path.Combine(folder, RuntimeName));
            FileMirror.CopyFolder(
                Path.Combine(files.Folder, "data", "native"),
                Path.Combine(Data, "native"));
            File.WriteAllLines(Path.Combine(folder, "neki.ini"), new[]
            {
                "OsuFolder = " + files.OsuFolder,
                "FullyOffline = true",
                "SkipLauncher = true",
            }, Encoding.UTF8);
        }

        private void CopyData()
        {
            string replays = Path.Combine(Data, "replays");
            if (Directory.Exists(replays))
            {
                Directory.Delete(replays, true);
            }
            Directory.CreateDirectory(replays);
            // Without this neki moves the replays out of osu!'s folder.
            File.WriteAllText(
                Path.Combine(Data, "replays.moved"), "done\r\n");
            foreach (string name in Databases)
            {
                FileMirror.CopyFile(files.DataFile(name),
                    Path.Combine(Data, "databases", name));
            }
            foreach (string name in SharedConfigs)
            {
                FileMirror.CopyFile(
                    files.DataFile(name), Path.Combine(Config, name));
            }
            FileMirror.CopyFolder(files.DataFile(HudPictures),
                Path.Combine(Data, HudPictures));
        }

        private void WriteSettings(WorkerJob job, RenderChoices choices,
            IReadOnlyDictionary<string, string> settings)
        {
            Directory.CreateDirectory(Config);
            IEnumerable<string> lines =
                Lines(files.PlayerConfigName).ToList();
            List<string> keys = lines.Select(ConfigText.Key).ToList();
            Dictionary<string, string> live = settings
                .Where(pair => keys.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            lines = ConfigText.With(lines, live);
            lines = ConfigText.With(
                lines, WorkerSettings.For(choices, job));
            File.WriteAllLines(
                Path.Combine(Config, files.PlayerConfigName), lines);
            WriteHud(choices.Look);
            WriteGammas(choices.Look);
        }

        private void WriteGammas(Look look)
        {
            string copy = Path.Combine(Config, MapGammas);
            if (look.IgnoresGamma)
            {
                File.Delete(copy);
                return;
            }
            FileMirror.CopyFile(files.DataFile(MapGammas), copy);
        }

        private void WriteHud(Look look)
        {
            foreach (string name in HudFile.Names)
            {
                string copy = Path.Combine(Config, name);
                bool isNeeded = name == HudFile.UsualName
                    || File.Exists(files.DataFile(name));
                if (!isNeeded)
                {
                    File.Delete(copy);
                    continue;
                }
                List<string> lines = HudFile.With(
                    HudParts.With(Lines(name), look.HudParts),
                    HudFile.Mods, look.ShowMods);
                File.WriteAllLines(copy, look.ShowKeys ? lines
                    : HudFile.With(lines, HudFile.Keys, false));
            }
        }

        private string[] Lines(string name)
        {
            string path = files.DataFile(name);
            return File.Exists(path)
                ? File.ReadAllLines(path) : new string[0];
        }
    }
}
