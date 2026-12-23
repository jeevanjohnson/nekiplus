using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering
{
    // Gives the hidden neki's map the online scores that came with the job,
    // right before neki builds the scoreboard from them.
    public static class ScoreboardFill
    {
        public static void Fill(object map)
        {
            WorkerJob? job = RenderMode.Job;
            List<BoardRow>? rows = job?.BoardRows;
            if (rows == null || rows.Count == 0)
            {
                return;
            }
            GameMembers members =
                GameMembers.Load(Assembly.GetEntryAssembly()!);
            IList scores =
                (IList)members.Field("mapScores").GetValue(map)!;
            MethodInfo read = members.Method("scoreFromLine");
            object mode = Enum.ToObject(
                read.GetParameters()[0].ParameterType, job!.ReplayMode);
            Dictionary<long, double> pp = GameCalls.Of(members).PpById;
            scores.Clear();
            foreach (BoardRow row in rows)
            {
                scores.Add(read.Invoke(
                    null, new[] { mode, row.Line, map }));
                if (row.Pp is double known)
                {
                    pp[new ScoreLine(row.Line).Id] = known;
                }
            }
            // This is the local best, which only fits a local scoreboard.
            members.Field("mapBest").SetValue(map, null);
        }
    }
}
