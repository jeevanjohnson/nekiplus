using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NekiPlus.Runtime.Rendering;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Turns a saved replay back into a play that neki has not saved yet.
    public static class NewPlayCheck
    {
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic;

        public static void Run(string osuFolder, string executable,
            string replay, string workFolder, Report report)
        {
            Assembly neki = PatchedGame.Load(
                osuFolder, executable, workFolder);
            GameMembers members = GameMembers.Load(neki);
            GameControls game = FetchCheck.Controls(members, new GameFiles(
                executable, osuFolder, workFolder, name => name));
            object score = FetchCheck.Read(members, replay);
            FieldInfo data = members.Field("replayData");
            string before = Unpack(members, data.GetValue(score));
            FillFrames(members.Field("replayFrames"), score, before);
            data.SetValue(score, null);
            report.Check("the new play has no file or packed replay",
                !game.HasReplay(score) && !game.HasReplayData(score), "");

            game.PackNewReplay(score);
            report.Check("the new play needs no download",
                game.HasReplayData(score), "");
            if (!game.HasReplayData(score))
            {
                return;
            }
            string saved = (string)typeof(GameControls)
                .GetMethod("SaveReplayData", Any)!
                .Invoke(game, new[] { score });
            string after = Unpack(members, data.GetValue(
                FetchCheck.Read(members, saved)));
            report.Check("the written file has every frame of the play",
                Moves(before).SequenceEqual(Moves(after)),
                Moves(after).Length + " frames");

            object empty = FetchCheck.Read(members, replay);
            data.SetValue(empty, null);
            game.PackNewReplay(empty);
            report.Check("a score without frames still needs a download",
                !game.HasReplayData(empty), "");
        }

        private static string Unpack(GameMembers members, object packed)
        {
            MethodInfo unpack = members.Method("compress").DeclaringType!
                .GetMethods(Any).Single(method =>
                    method.Name == "Decompress"
                    && method.GetParameters().Length == 1
                    && method.GetParameters()[0].ParameterType
                        == typeof(byte[]));
            return Encoding.ASCII.GetString(
                (byte[])unpack.Invoke(null, new[] { packed }));
        }

        private static void FillFrames(
            FieldInfo field, object score, string text)
        {
            Type frame = field.FieldType.GetGenericArguments()[0];
            ConstructorInfo make = frame.GetConstructors(Any)
                .Single(made => made.GetParameters().Length == 4);
            Type keys = make.GetParameters()[3].ParameterType;
            IList frames = (IList)Activator.CreateInstance(field.FieldType);
            int time = 0;
            foreach (string[] move in Moves(text)
                .Select(line => line.Split('|')))
            {
                time += int.Parse(move[0], CultureInfo.InvariantCulture);
                frames.Add(make.Invoke(new[]
                {
                    time, Number(move[1]), Number(move[2]),
                    Enum.Parse(keys, move[3]),
                }));
            }
            field.SetValue(score, frames);
        }

        // The last entry holds the random seed instead of a move.
        private static string[] Moves(string text)
        {
            return text.Split(',').Where(line => line.Length > 0
                && !line.StartsWith("-12345|")).ToArray();
        }

        private static object Number(string text)
        {
            return float.Parse(text, CultureInfo.InvariantCulture);
        }
    }
}
