using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime
{
    // neki ranks the scoreboard beside gameplay by pp on Local Ranking (pp).
    // nekiplus turns that same pp mode on for its pp boards, but only while score is hidden on them.
    public static class InGameScoreboard
    {
        private const double NoPp = -1;
        private const double LiveStart = 0;

        public static bool KeepsLocalPp(bool canWorkOutPp, bool showScore)
        {
            return canWorkOutPp && !showScore;
        }

        public static bool RanksByPp(bool canWorkOutPp, bool showScore, bool byPp, int ranking, int mapStatus)
        {
            return canWorkOutPp && !showScore && PpOrder.Applies(byPp, ranking, mapStatus);
        }

        public static void ShowPp<TScore>(
            IEnumerable<IScoreboardRow> rows,
            object map,
            Dictionary<long, double> ppByScoreId,
            Func<TScore, double?> localPp,
            bool canWorkOutPp,
            bool showScore,
            bool byPp,
            int ranking,
            int mapStatus)
            where TScore : class, INekiScore
        {
            if (!RanksByPp(canWorkOutPp, showScore, byPp, ranking, mapStatus))
            {
                return;
            }
            PpBoard<TScore> board = NewBoard(ppByScoreId, localPp);
            List<IScoreboardRow> allRows = rows.ToList();
            Dictionary<TScore, double> ppOfOthers = ShowOthers(board, allRows);
            IScoreboardRow? best = allRows.Find(row => row.IsPersonalBest && row.Score is TScore);
            if (best != null)
            {
                ShowBest(board, best, ppOfOthers, PersonalBestPool.Of<TScore>(map));
            }
        }

        private static PpBoard<TScore> NewBoard<TScore>(
            Dictionary<long, double> ppByScoreId,
            Func<TScore, double?> localPp)
            where TScore : class, INekiScore
        {
            return new PpBoard<TScore>(
                new List<TScore>(),
                new Dictionary<TScore, double>(),
                ppByScoreId,
                localPp);
        }

        // Starting the player's row at 0 pp is what makes neki keep it on live pp.
        private static Dictionary<TScore, double> ShowOthers<TScore>(
            PpBoard<TScore> board,
            List<IScoreboardRow> rows)
            where TScore : class, INekiScore
        {
            Dictionary<TScore, double> ppOfOthers = new Dictionary<TScore, double>();
            foreach (IScoreboardRow row in rows.Where(row => !row.IsPersonalBest))
            {
                if (!(row.Score is TScore score))
                {
                    row.ShowPp(LiveStart);
                    continue;
                }
                double pp = board.PpOfPlayerScore(score);
                ppOfOthers[score] = pp;
                row.ShowPp(Shown(pp));
            }
            return ppOfOthers;
        }

        private static void ShowBest<TScore>(
            PpBoard<TScore> board,
            IScoreboardRow row,
            Dictionary<TScore, double> ppOfOthers,
            List<TScore> localScores)
            where TScore : class, INekiScore
        {
            TScore current = (TScore)row.Score!;
            TScore best = PersonalBest.Pick(board, current, localScores);
            double pp = board.PpOfPlayerScore(best);
            if (best != current)
            {
                row.ShowScore(best);
            }
            row.ShowPp(Shown(pp));
            row.ShowRank(RankOf(best, pp, ppOfOthers));
        }

        // Like the song select personal best: its place in the pp order, or no rank when it misses a full board.
        private static int RankOf<TScore>(TScore best, double pp, Dictionary<TScore, double> ppOfOthers)
            where TScore : class, INekiScore
        {
            int ahead = ppOfOthers.Count(other => !PpBoard<TScore>.Beats(pp, best, other.Value, other.Key));
            bool missesFullBoard = ahead >= PersonalBest.ListLimit;
            return missesFullBoard ? 0 : ahead + 1;
        }

        private static double? Shown(double pp)
        {
            return pp == NoPp ? (double?)null : pp;
        }
    }
}
