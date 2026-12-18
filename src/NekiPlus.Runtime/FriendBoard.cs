using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime
{
    // Turns each friend's scores on a map into one row per friend, in neki's line format.
    public sealed class FriendBoard
    {
        private const double NoPp = -1;

        private readonly string[]? selectedMods;
        private readonly Func<int, string[]> modNames;
        private readonly bool byPp;
        private readonly Dictionary<long, double> ppById;

        public FriendBoard(
            string[]? selectedMods,
            Func<int, string[]> modNames,
            bool byPp,
            Dictionary<long, double> ppById)
        {
            this.selectedMods = selectedMods;
            this.modNames = modNames;
            this.byPp = byPp;
            this.ppById = ppById;
        }

        public List<string> Rows(IEnumerable<List<string>> scoresPerFriend)
        {
            List<ScoreLine> best = scoresPerFriend
                .Select(BestOf)
                .Where(line => line != null)
                .Select(line => line!)
                .ToList();
            best.Sort(HigherFirst);
            return best.Select((line, index) => line.AtRank(index + 1)).ToList();
        }

        private int HigherFirst(ScoreLine one, ScoreLine other)
        {
            if (Beats(one, other))
            {
                return -1;
            }
            return Beats(other, one) ? 1 : 0;
        }

        private ScoreLine? BestOf(List<string> scores)
        {
            ScoreLine? best = null;
            foreach (ScoreLine line in scores.Select(text => new ScoreLine(text)).Where(HasSelectedMods))
            {
                if (best == null || Beats(line, best))
                {
                    best = line;
                }
            }
            return best;
        }

        private bool HasSelectedMods(ScoreLine line)
        {
            if (selectedMods == null)
            {
                return true;
            }
            HashSet<string> wanted = new HashSet<string>(selectedMods, StringComparer.OrdinalIgnoreCase);
            return wanted.SetEquals(modNames(line.Mods));
        }

        private bool Beats(ScoreLine line, ScoreLine other)
        {
            if (byPp)
            {
                double pp = PpOf(line);
                double otherPp = PpOf(other);
                if (pp != otherPp)
                {
                    return pp > otherPp;
                }
            }
            return line.Score > other.Score;
        }

        private double PpOf(ScoreLine line)
        {
            lock (ppById)
            {
                return ppById.TryGetValue(line.Id, out double pp) ? pp : NoPp;
            }
        }
    }
}
