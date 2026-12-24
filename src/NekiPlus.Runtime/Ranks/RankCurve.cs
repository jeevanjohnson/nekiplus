using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Ranks
{
    // One mode's known points, from low to high pp. More pp never has a worse rank.
    public sealed class RankCurve
    {
        private readonly List<RankPoint> points = new List<RankPoint>();

        public IReadOnlyList<RankPoint> Points => points;

        // The added point is the newer one, so older points that disagree with it go away.
        public void Add(RankPoint added)
        {
            points.RemoveAll(known => Disagree(known, added));
            int place = points.FindIndex(known => known.Pp > added.Pp);
            points.Insert(place < 0 ? points.Count : place, added);
        }

        public int? RankAt(double pp)
        {
            if (points.Count == 0 || pp < points[0].Pp)
            {
                return null;
            }
            int above = points.FindIndex(known => known.Pp > pp);
            return above < 0 ? points[points.Count - 1].Rank : Between(points[above - 1], points[above], pp);
        }

        private static bool Disagree(RankPoint known, RankPoint added)
        {
            return known.Pp == added.Pp
                || (known.Pp > added.Pp && known.Rank > added.Rank)
                || (known.Pp < added.Pp && known.Rank < added.Rank);
        }

        // Ranks grow by times, not by steps, as pp goes down, so the line is drawn on their logarithm.
        private static int Between(RankPoint low, RankPoint high, double pp)
        {
            double share = (pp - low.Pp) / (high.Pp - low.Pp);
            double lowLog = Math.Log(low.Rank);
            double highLog = Math.Log(high.Rank);
            return (int)Math.Round(Math.Exp(lowLog + share * (highLog - lowLog)));
        }
    }
}
