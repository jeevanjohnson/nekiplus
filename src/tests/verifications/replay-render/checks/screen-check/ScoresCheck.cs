using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NekiPlus.Runtime;
using NekiPlus.Runtime.Rendering;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Uses the patched neki's own reader on an answer the way osu! writes
    // it, without asking osu!.
    public static class ScoresCheck
    {
        private const int HiddenDoubleTime = 72;
        private const string Answer = "{\"score_count\":1,\"scores\":[{\"id\":5,\"user_id\":9,"
            + "\"user\":{\"username\":\"ann\"},\"score\":1234,\"max_combo\":10,\"pp\":77.5,"
            + "\"perfect\":true,\"mods\":[\"HD\"],\"created_at\":\"2020-01-01T00:00:00Z\","
            + "\"replay\":true,\"statistics\":{\"count_300\":10}}]}";

        public static void Run(string osuFolder, string executable,
            string workFolder, Report report)
        {
            Assembly neki = PatchedGame.Load(osuFolder, executable, workFolder);
            GameMembers members = GameMembers.Load(neki);
            NekiCalls calls = GameCalls.Of(members);
            List<string> lines = calls.Read(Answer);
            ScoreLine line = new ScoreLine(lines.Single());
            report.Check("neki's answer becomes a score line",
                (line.Id, line.Player, line.Score) == (5, "ann", 1234), lines[0]);
            report.Check("neki keeps the pp of the answer",
                calls.PpById[line.Id] == 77.5, "");
            string mods = string.Join(" ", calls.ModNames(HiddenDoubleTime));
            report.Check("neki names the mods for osu!", mods == "HD DT", mods);
            string friends = GameCalls.ProfileStore(members);
            report.Check("the friend list is found",
                friends.EndsWith("neki.profile"), "");
            string map = members.Method("currentMap").ReturnType.Name;
            string[] facts = { "mapOnlineId", "mapStatus", "mapScores", "mapBest" };
            report.Check("the map's facts are fields of the map", facts.All(name =>
                members.Field(name).DeclaringType!.IsAssignableFrom(
                    members.Method("currentMap").ReturnType)), map);
            report.Check("the map's online id and status have the right shape",
                members.Field("mapOnlineId").FieldType == typeof(int)
                    && members.Field("mapStatus").FieldType.IsEnum, "");
            CheckReplays(members, FetchCheck.Controls(members, new GameFiles(
                executable, osuFolder, workFolder, name => name)), report);
        }

        // The right-click menu only offers a render when this says so.
        private static void CheckReplays(
            GameMembers members, GameControls game, Report report)
        {
            Type type = members.Method("writeReplay").DeclaringType!;
            object score = Activator.CreateInstance(type, true)!;
            report.Check("a score without a replay or an online id offers no render",
                !game.MayHaveReplay(score), "");
            FieldInfo id = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic
                | BindingFlags.Public).Single(field => field.FieldType == typeof(long));
            id.SetValue(score, 5L);
            report.Check("an online score offers one",
                ((INekiScore)score).OnlineId == 5 && game.MayHaveReplay(score), "");
        }
    }
}
