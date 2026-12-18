using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime
{
    public static class PpOrder
    {
        private const double NoPp = -1;

        public static bool Applies(bool byPp, int ranking, int mapStatus)
        {
            return byPp && RankingChoice.HasPpTwin(ranking) && MapStatus.GivesPp(mapStatus);
        }

        public static List<TScore> Arrange<TScore>(
            List<TScore> scores,
            Dictionary<TScore, double> shownPp,
            Dictionary<long, double> ppByScoreId,
            bool byPp,
            int ranking,
            int mapStatus)
            where TScore : class, INekiScore
        {
            if (!Applies(byPp, ranking, mapStatus))
            {
                return scores;
            }
            Dictionary<TScore, double> ppOfScore = ReadPp(scores, ppByScoreId);
            List<TScore> ordered = scores
                .OrderByDescending(score => ppOfScore[score])
                .ThenByDescending(score => score.Points)
                .ToList();
            return Renumber(ordered, ppOfScore, shownPp);
        }

        public static string Note(int count)
        {
            return "top " + count + " by score, sorted by pp";
        }

        // neki locks this same dictionary while it fills it from a background thread.
        private static Dictionary<TScore, double> ReadPp<TScore>(
            List<TScore> scores,
            Dictionary<long, double> ppByScoreId)
            where TScore : class, INekiScore
        {
            Dictionary<TScore, double> ppOfScore = new Dictionary<TScore, double>();
            lock (ppByScoreId)
            {
                foreach (TScore score in scores)
                {
                    bool known = ppByScoreId.TryGetValue(score.OnlineId, out double pp);
                    ppOfScore[score] = known ? pp : NoPp;
                }
            }
            return ppOfScore;
        }

        // The copies keep neki's own list, and its score ranks, untouched for the in-game scoreboard.
        private static List<TScore> Renumber<TScore>(
            List<TScore> ordered,
            Dictionary<TScore, double> ppOfScore,
            Dictionary<TScore, double> shownPp)
            where TScore : class, INekiScore
        {
            List<TScore> copies = new List<TScore>(ordered.Count);
            for (int index = 0; index < ordered.Count; index++)
            {
                TScore copy = (TScore)ordered[index].CopyAtRank(index + 1);
                double pp = ppOfScore[ordered[index]];
                if (pp != NoPp)
                {
                    shownPp[copy] = pp;
                }
                copies.Add(copy);
            }
            return copies;
        }
    }
}
