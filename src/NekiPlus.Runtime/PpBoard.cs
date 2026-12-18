using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    // A pp leaderboard's rows and the pp each one shows.
    internal sealed class PpBoard<TScore>
        where TScore : class, INekiScore
    {
        private const double NoPp = -1;

        private readonly Dictionary<TScore, double> shownPp;
        private readonly Dictionary<long, double> ppByScoreId;
        private readonly Func<TScore, double?> localPp;

        public PpBoard(
            List<TScore> rows,
            Dictionary<TScore, double> shownPp,
            Dictionary<long, double> ppByScoreId,
            Func<TScore, double?> localPp)
        {
            Rows = rows;
            this.shownPp = shownPp;
            this.ppByScoreId = ppByScoreId;
            this.localPp = localPp;
        }

        public List<TScore> Rows { get; }

        public static bool Beats(double pp, TScore score, double otherPp, TScore other)
        {
            return pp > otherPp || (pp == otherPp && score.Points > other.Points);
        }

        public double PpOfRow(TScore row)
        {
            return shownPp.TryGetValue(row, out double pp) ? pp : NoPp;
        }

        // Online pp when the score is in the online answer, else neki's own pp calculation.
        public double PpOfPlayerScore(TScore score)
        {
            if (shownPp.TryGetValue(score, out double shown))
            {
                return shown;
            }
            lock (ppByScoreId)
            {
                if (ppByScoreId.TryGetValue(score.OnlineId, out double online))
                {
                    return online;
                }
            }
            return localPp(score) ?? NoPp;
        }

        public void Remove(TScore? row)
        {
            if (row == null)
            {
                return;
            }
            Rows.Remove(row);
            shownPp.Remove(row);
        }

        public void Insert(int place, TScore score, double pp)
        {
            Rows.Insert(place, score);
            ShowPp(score, pp);
        }

        public void TrimTo(int limit)
        {
            while (Rows.Count > limit)
            {
                Remove(Rows[Rows.Count - 1]);
            }
        }

        public TScore Unlisted(TScore score, double pp)
        {
            TScore copy = (TScore)score.CopyAtRank(0);
            ShowPp(copy, pp);
            return copy;
        }

        // Fresh copies, so neki's own score objects never end up in the board.
        public void Renumber()
        {
            for (int index = 0; index < Rows.Count; index++)
            {
                TScore row = Rows[index];
                TScore copy = (TScore)row.CopyAtRank(index + 1);
                if (shownPp.TryGetValue(row, out double pp))
                {
                    shownPp.Remove(row);
                    shownPp[copy] = pp;
                }
                Rows[index] = copy;
            }
        }

        private void ShowPp(TScore score, double pp)
        {
            if (pp != NoPp)
            {
                shownPp[score] = pp;
            }
        }
    }
}
