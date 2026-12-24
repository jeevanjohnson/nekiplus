using System;
using System.Collections.Generic;
using System.IO;
using System.Net;

namespace NekiPlus.Runtime.Ranks
{
    // neki asks one server for a global rank. When that server cannot answer, the known points do.
    public sealed class BackupRank
    {
        public static readonly TimeSpan RestAfterFailure = TimeSpan.FromSeconds(60);

        private static readonly object SharedGate = new object();
        private static BackupRank? shared;

        private readonly RankBook book;
        private readonly Func<DateTime> now;
        private readonly object gate = new object();
        private readonly HashSet<(long Pp, int Rank)> estimates = new HashSet<(long Pp, int Rank)>();
        private DateTime restUntil = DateTime.MinValue;

        public BackupRank(RankBook book, Func<DateTime> now)
        {
            this.book = book;
            this.now = now;
        }

        // Called by neki in place of its own server call.
        public static string Ask(
            double pp, string mode, Func<double, string, string> askServer, string profileStorePath)
        {
            return Shared(profileStorePath).Answer(pp, mode, askServer);
        }

        // Called by neki before it saves a profile's best rank. It skips a rank of 0.
        public static int RankToSave(int rank, double pp)
        {
            lock (SharedGate)
            {
                return shared?.IsEstimate(rank, pp) == true ? 0 : rank;
            }
        }

        public string Answer(double pp, string mode, Func<double, string, string> askServer)
        {
            string? early = IsResting() ? Estimate(pp, mode) : null;
            if (early != null)
            {
                return early;
            }
            string answer;
            try
            {
                answer = askServer(pp, mode);
            }
            catch (Exception problem) when (IsServerProblem(problem))
            {
                Rest();
                string? estimate = Estimate(pp, mode);
                if (estimate == null)
                {
                    throw;
                }
                return estimate;
            }
            if (!RankAnswer.HasRank(answer))
            {
                Rest();
                return Estimate(pp, mode) ?? answer;
            }
            ForgetEstimate(pp);
            book.Learn(RankAnswer.PointsIn(answer, mode, UnixTime.Of(now())));
            return answer;
        }

        public bool IsEstimate(int rank, double pp)
        {
            lock (gate)
            {
                return estimates.Contains((Hundredths(pp), rank));
            }
        }

        private static BackupRank Shared(string profileStorePath)
        {
            lock (SharedGate)
            {
                if (shared == null)
                {
                    string folder = Path.GetDirectoryName(profileStorePath) ?? string.Empty;
                    string path = Path.Combine(folder, RankBook.FileName);
                    RankBook book = new RankBook(ShippedRanks.Read(), path);
                    shared = new BackupRank(book, () => DateTime.UtcNow);
                }
                return shared;
            }
        }

        // neki cancels its own request when the player set it to fully offline; that is not the server's fault.
        private static bool IsServerProblem(Exception problem)
        {
            return problem is WebException { Status: not WebExceptionStatus.RequestCanceled }
                || problem is IOException;
        }

        // neki asks for pp with two decimals.
        private static long Hundredths(double pp)
        {
            return (long)Math.Round(pp * 100);
        }

        private string? Estimate(double pp, string mode)
        {
            int? rank = book.RankAt(mode, pp);
            if (rank == null)
            {
                return null;
            }
            lock (gate)
            {
                estimates.Add((Hundredths(pp), rank.Value));
            }
            return RankAnswer.Of(rank.Value);
        }

        private void ForgetEstimate(double pp)
        {
            lock (gate)
            {
                estimates.RemoveWhere(estimate => estimate.Pp == Hundredths(pp));
            }
        }

        private bool IsResting()
        {
            lock (gate)
            {
                return now() < restUntil;
            }
        }

        private void Rest()
        {
            lock (gate)
            {
                restUntil = now() + RestAfterFailure;
            }
        }
    }
}
