using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    // Spaces nekiplus's osu! requests by how busy the last minute was: free when quiet, slower as the
    // minute fills, and a growing pause after osu! says "too many requests". Quiet time undoes both.
    public sealed class RequestPacer
    {
        public const int Budget = 50;

        // Every request of nekiplus counts for the same minute.
        public static readonly RequestPacer Shared = new RequestPacer(() => DateTime.UtcNow);

        private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan BusyWait = TimeSpan.FromMilliseconds(500);
        private static readonly TimeSpan HeavyWait = TimeSpan.FromMilliseconds(1500);
        private static readonly TimeSpan FirstPenalty = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan LongestPenalty = TimeSpan.FromSeconds(30);
        private const int QuietUnder = 20;
        private const int BusyUnder = 35;

        private readonly Func<DateTime> now;
        private readonly Queue<DateTime> started = new Queue<DateTime>();
        private readonly object gate = new object();
        private DateTime nextAllowed = DateTime.MinValue;
        private TimeSpan penalty = TimeSpan.Zero;
        private DateTime penaltySince = DateTime.MinValue;

        public RequestPacer(Func<DateTime> now)
        {
            this.now = now;
        }

        // Takes the next slot and says how long to wait for it.
        public TimeSpan Take()
        {
            lock (gate)
            {
                DateTime time = now();
                ForgetOld(time);
                DateTime slot = Later(nextAllowed, time);
                if (started.Count >= Budget)
                {
                    slot = Later(slot, started.Peek() + Window);
                }
                started.Enqueue(slot);
                nextAllowed = slot + Spacing() + penalty;
                return slot - time;
            }
        }

        public void TooManyRequests()
        {
            lock (gate)
            {
                penalty = penalty == TimeSpan.Zero ? FirstPenalty : Shorter(penalty + penalty, LongestPenalty);
                penaltySince = now();
                nextAllowed = Later(nextAllowed, penaltySince + penalty);
            }
        }

        public int UsedThisMinute()
        {
            lock (gate)
            {
                ForgetOld(now());
                return started.Count;
            }
        }

        private void ForgetOld(DateTime time)
        {
            while (started.Count > 0 && started.Peek() + Window <= time)
            {
                started.Dequeue();
            }
            if (penalty != TimeSpan.Zero && penaltySince + Window <= time)
            {
                penalty = TimeSpan.Zero;
            }
        }

        private TimeSpan Spacing()
        {
            if (started.Count < QuietUnder)
            {
                return TimeSpan.Zero;
            }
            return started.Count < BusyUnder ? BusyWait : HeavyWait;
        }

        private static DateTime Later(DateTime one, DateTime other)
        {
            return one > other ? one : other;
        }

        private static TimeSpan Shorter(TimeSpan one, TimeSpan other)
        {
            return one < other ? one : other;
        }
    }
}
