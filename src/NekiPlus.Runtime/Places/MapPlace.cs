using System;
using System.Collections.Generic;
using System.Threading;

namespace NekiPlus.Runtime.Places
{
    // The personal best row's place when the score is outside the top 100. neki asks while it draws the row,
    // so a guess is worked out in the background. Only the row's name changes then: the board does not load again.
    public sealed class MapPlace
    {
        public const int Listed = 100;

        // Scrolling past maps must not cost requests.
        public static readonly TimeSpan BeforeAsking = TimeSpan.FromSeconds(1.5);

        public static readonly TimeSpan AfterFailure = TimeSpan.FromMinutes(1);

        private const string TooManyRequests = "(429)";

        private static readonly MapPlace Shared = new MapPlace(
            StartThread, RequestPacer.Shared, Thread.Sleep, () => DateTime.UtcNow);

        private readonly Action<Action> runInBackground;
        private readonly RequestPacer pacer;
        private readonly Action<TimeSpan> sleep;
        private readonly Func<DateTime> now;
        private readonly object gate = new object();
        private readonly Dictionary<string, int> places = new Dictionary<string, int>();
        private readonly Dictionary<string, DateTime> notBefore = new Dictionary<string, DateTime>();
        private string? current;

        // The row's name, while its place is worked out. Only the game thread uses these two.
        private string? unplaced;
        private NamedRow? row;

        public MapPlace(
            Action<Action> runInBackground, RequestPacer pacer, Action<TimeSpan> sleep, Func<DateTime> now)
        {
            this.runInBackground = runInBackground;
            this.pacer = pacer;
            this.sleep = sleep;
            this.now = now;
        }

        // Called by neki in place of the name it shows on a personal best without a rank.
        public static string Label<TScore>(
            string name,
            TScore best,
            List<TScore> rows,
            int beatmapId,
            int total,
            int ranking,
            bool byPp,
            bool friends,
            NekiCalls calls)
            where TScore : class, INekiScore
        {
            bool plainGlobal = ranking == RankingChoice.Top && !byPp && !friends;
            if (!plainGlobal || beatmapId <= 0 || rows == null || rows.Count < Listed || total <= Listed)
            {
                return name;
            }
            KnownPlace lastListed = new KnownPlace(rows[Listed - 1].Points, Listed);
            if (best.Points <= 0 || best.Points > lastListed.Points)
            {
                return name;
            }
            PlaceQuestion question = new PlaceQuestion(beatmapId, best.Mode, best.Points, total, lastListed);
            return Shared.LabelOf(question, name, calls);
        }

        // Called by neki for every row it draws, right after it made the row's name.
        public static void NameDrawn(Action<string> rename)
        {
            Shared.KeepRow(rename);
        }

        public string LabelOf(PlaceQuestion question, string name, NekiCalls calls)
        {
            int? place = PlaceOf(question, calls);
            unplaced = place == null ? question.Key : null;
            return place == null ? name : PlaceGuess.Text(place.Value, question.Total);
        }

        // The other rows are drawn without a label, so they are no row to rename.
        public void KeepRow(Action<string> rename)
        {
            if (unplaced != null)
            {
                row = new NamedRow(unplaced, rename);
                unplaced = null;
            }
        }

        public int? PlaceOf(PlaceQuestion question, NekiCalls calls)
        {
            string key = question.Key;
            lock (gate)
            {
                if (places.TryGetValue(key, out int place))
                {
                    return place;
                }
                bool rests = notBefore.TryGetValue(key, out DateTime next) && now() < next;
                if (current == key || rests)
                {
                    return null;
                }
                current = key;
            }
            runInBackground(() => Search(question, calls));
            return null;
        }

        private static void StartThread(Action work)
        {
            Thread thread = new Thread(() => work()) { IsBackground = true, Name = "nekiplus map place" };
            thread.Start();
        }

        private void Search(PlaceQuestion question, NekiCalls calls)
        {
            string key = question.Key;
            try
            {
                sleep(BeforeAsking);
                int place = new PlaceSearch(url => Get(key, url, calls)).Find(question);
                lock (gate)
                {
                    places[key] = place;
                }
                calls.OnGameThread(() => Rename(key, PlaceGuess.Text(place, question.Total)));
            }
            catch (OperationCanceledException)
            {
                // The player went to another map.
            }
            catch (Exception failure)
            {
                // An error on a thread of its own would close the game. The row keeps the name.
                Rest(key, failure);
            }
            finally
            {
                lock (gate)
                {
                    current = current == key ? null : current;
                }
            }
        }

        private void Rename(string key, string text)
        {
            if (row?.Key == key)
            {
                row.Rename(text);
                row = null;
            }
        }

        private string Get(string key, string url, NekiCalls calls)
        {
            StopIfNotCurrent(key);
            sleep(pacer.Take());
            StopIfNotCurrent(key);
            return calls.Get(url);
        }

        private void StopIfNotCurrent(string key)
        {
            lock (gate)
            {
                if (current != key)
                {
                    throw new OperationCanceledException();
                }
            }
        }

        private void Rest(string key, Exception failure)
        {
            if (failure.Message.Contains(TooManyRequests))
            {
                pacer.TooManyRequests();
            }
            lock (gate)
            {
                notBefore[key] = now() + AfterFailure;
            }
        }

        private sealed class NamedRow
        {
            public NamedRow(string key, Action<string> rename)
            {
                Key = key;
                Rename = rename;
            }

            public string Key { get; }

            public Action<string> Rename { get; }
        }
    }
}
