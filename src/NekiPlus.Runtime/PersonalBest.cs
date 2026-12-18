using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    public static class PersonalBest
    {
        public const int LocalPerformance = 5;
        public const int ListLimit = 100;

        public static bool WantsLocalPp(int ranking, bool byPp, int mapStatus)
        {
            return ranking == LocalPerformance || PpOrder.Applies(byPp, ranking, mapStatus);
        }

        // rows is the pp board's own list of copies, so it is changed in place.
        public static TScore Show<TScore>(
            TScore nekiBest,
            List<TScore> localScores,
            List<TScore> rows,
            Dictionary<TScore, double> shownPp,
            Dictionary<long, double> ppByScoreId,
            Func<TScore, double?> localPp,
            bool byPp,
            int ranking,
            int mapStatus)
            where TScore : class, INekiScore
        {
            if (!PpOrder.Applies(byPp, ranking, mapStatus) || localScores.Count == 0)
            {
                return nekiBest;
            }
            PpBoard<TScore> board = new PpBoard<TScore>(rows, shownPp, ppByScoreId, localPp);
            TScore? playerRow = rows.Find(row => row.Player == localScores[0].Player);
            TScore best = Pick(board, playerRow, localScores);
            return Place(board, playerRow, best);
        }

        // The player's row comes first, so a local score must have more pp to replace it.
        internal static TScore Pick<TScore>(PpBoard<TScore> board, TScore? playerRow, List<TScore> localScores)
            where TScore : class, INekiScore
        {
            TScore best = playerRow ?? localScores[0];
            double bestPp = board.PpOfPlayerScore(best);
            foreach (TScore score in localScores)
            {
                double pp = board.PpOfPlayerScore(score);
                if (PpBoard<TScore>.Beats(pp, score, bestPp, best))
                {
                    best = score;
                    bestPp = pp;
                }
            }
            return best;
        }

        // The player's row is placed again too: its pp may come from the local calculation, which the pp order did not know.
        private static TScore Place<TScore>(PpBoard<TScore> board, TScore? playerRow, TScore best)
            where TScore : class, INekiScore
        {
            double bestPp = board.PpOfPlayerScore(best);
            board.Remove(playerRow);
            int place = board.Rows.FindIndex(row => PpBoard<TScore>.Beats(bestPp, best, board.PpOfRow(row), row));
            if (place < 0 && board.Rows.Count >= ListLimit)
            {
                return board.Unlisted(best, bestPp);
            }
            if (place < 0)
            {
                place = board.Rows.Count;
            }
            board.Insert(place, best, bestPp);
            board.TrimTo(ListLimit);
            board.Renumber();
            return board.Rows[place];
        }
    }
}
