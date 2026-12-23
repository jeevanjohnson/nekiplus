using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using NekiPlus.Runtime.Rendering;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Forgets the frames of a replay that was once online, downloads them
    // again through neki and writes them to a file the way the button does.
    public static class FetchCheck
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static
            | BindingFlags.Public | BindingFlags.NonPublic;

        public static void Run(string osuFolder, string executable,
            string replay, string workFolder, Report report)
        {
            Assembly neki = PatchedGame.Load(osuFolder, executable, workFolder);
            GameMembers members = GameMembers.Load(neki);
            GameControls game = Controls(members, new GameFiles(
                executable, osuFolder, workFolder, name => name));
            object score = Read(members, replay);
            FieldInfo frames = members.Field("replayData");
            byte[] before = (byte[])frames.GetValue(score);
            frames.SetValue(score, null);
            report.Check("without its frames the score needs a download",
                !game.HasReplayData(score), "");

            ReplayFetch fetch = new ReplayFetch(game, score);
            fetch.Start();
            object scheduler = Scheduler(members);
            Stopwatch clock = Stopwatch.StartNew();
            while (!fetch.HasAnswer && clock.Elapsed.TotalSeconds < 60)
            {
                Pump(scheduler);
                Thread.Sleep(20);
            }
            report.Check("neki answers", fetch.HasAnswer, clock.Elapsed.TotalSeconds.ToString("0.0") + " s");
            report.Check("the replay was downloaded", game.HasReplayData(score), "");
            if (!game.HasReplayData(score))
            {
                return;
            }
            string saved = (string)typeof(GameControls).GetMethod("SaveReplayData", Any)!
                .Invoke(game, new[] { score });
            ReplayFile first = ReplayFile.Read(replay);
            ReplayFile again = ReplayFile.Read(saved);
            byte[] after = (byte[])frames.GetValue(Read(members, saved));
            report.Check("the written file has the same player, mods and hits",
                (first.Player, first.Mods, first.Mode, first.Accuracy)
                    == (again.Player, again.Mods, again.Mode, again.Accuracy), again.Player);
            report.Check("the written file has the downloaded frames",
                after.SequenceEqual((byte[])frames.GetValue(score)),
                after.Length + " bytes, the original has " + before.Length);
        }

        public static GameControls Controls(GameMembers members, GameFiles files)
        {
            object game = FormatterServices.GetUninitializedObject(typeof(GameControls));
            Set(game, "Members", members);
            Set(game, "Files", files);
            typeof(GameControls).GetField("mode", Any)!
                .SetValue(game, members.Field("mode"));
            return (GameControls)game;
        }

        private static void Set(object owner, string property, object value)
        {
            owner.GetType().GetField("<" + property + ">k__BackingField", Any)!
                .SetValue(owner, value);
        }

        private static object Read(GameMembers members, string path)
        {
            Type type = members.Method("writeReplay").DeclaringType!;
            object score = Activator.CreateInstance(type, true)!;
            MethodInfo read = type.GetMethod("ReadFrom", Any)!;
            using FileStream file = File.OpenRead(path);
            BinaryReader reader = (BinaryReader)Activator.CreateInstance(
                read.GetParameters()[0].ParameterType, file)!;
            reader.ReadByte();
            read.Invoke(score, new object[] { reader });
            return score;
        }

        private static object Scheduler(GameMembers members)
        {
            return members.Field("mode").DeclaringType!.GetFields(Any)
                .Where(field => field.IsStatic && field.FieldType.GetMethods(Any)
                    .Any(method => method.Name == "Schedule"))
                .Select(field => field.GetValue(null))
                .First(value => value != null);
        }

        private static void Pump(object scheduler)
        {
            scheduler.GetType().GetMethods(Any)
                .Single(method => method.ReturnType == typeof(bool) && !method.IsVirtual
                    && method.GetParameters().Length == 0
                    && method.DeclaringType == scheduler.GetType())
                .Invoke(scheduler, null);
        }
    }
}
