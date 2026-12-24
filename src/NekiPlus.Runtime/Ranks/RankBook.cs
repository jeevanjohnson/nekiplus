using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NekiPlus.Runtime.Ranks
{
    // Every known point. It starts with the ones that came with nekiplus; newer ones come from neki's server.
    public sealed class RankBook
    {
        public const string FileName = "nekiplus.ranks.json";

        // How many learned points of a mode are saved.
        public const int LearnedLimit = 200;

        private readonly object gate = new object();
        private readonly Dictionary<string, RankCurve> curves = new Dictionary<string, RankCurve>();
        private readonly JsonFile<RankFile> saved;
        private readonly long collected;

        public RankBook(RankFile shipped, string savedPath)
        {
            saved = new JsonFile<RankFile>(savedPath);
            collected = shipped.Collected;
            AddAll(PointsOf(shipped));
            AddAll(PointsOf(ReadSaved()).Where(IsLearned).OrderBy(point => point.Seen).ToList());
        }

        public int? RankAt(string mode, double pp)
        {
            lock (gate)
            {
                return curves.TryGetValue(mode, out RankCurve? curve) ? curve.RankAt(pp) : null;
            }
        }

        public void Learn(IReadOnlyList<RankPoint> points)
        {
            lock (gate)
            {
                List<RankPoint> news = points.Where(point => point.MakesSense && !Knows(point)).ToList();
                if (news.Count == 0)
                {
                    return;
                }
                AddAll(news);
                Save();
            }
        }

        private static IEnumerable<RankPoint> PointsOf(RankFile file)
        {
            return (file.Points ?? new List<RankPoint>()).Where(point => point != null && point.MakesSense);
        }

        private RankFile ReadSaved()
        {
            try
            {
                return saved.Read();
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                return new RankFile();
            }
        }

        // A new nekiplus may bring points that are newer than what an older one learned.
        private bool IsLearned(RankPoint point)
        {
            return point.Seen > collected;
        }

        private bool Knows(RankPoint point)
        {
            return curves.TryGetValue(point.Mode, out RankCurve? curve)
                && curve.Points.Any(known => known.Pp == point.Pp && known.Rank == point.Rank);
        }

        private void AddAll(IEnumerable<RankPoint> points)
        {
            foreach (RankPoint point in points)
            {
                if (!curves.TryGetValue(point.Mode, out RankCurve? curve))
                {
                    curve = new RankCurve();
                    curves.Add(point.Mode, curve);
                }
                curve.Add(point);
            }
        }

        private void Save()
        {
            saved.Write(new RankFile { Points = curves.Values.SelectMany(PointsToSave).ToList() });
        }

        private IEnumerable<RankPoint> PointsToSave(RankCurve curve)
        {
            return curve.Points
                .Where(IsLearned)
                .OrderByDescending(point => point.Seen)
                .Take(LearnedLimit);
        }
    }
}
