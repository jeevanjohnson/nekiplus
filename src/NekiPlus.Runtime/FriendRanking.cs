using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace NekiPlus.Runtime
{
    // Asks for several friends' scores at once, paced by how busy the last minute was,
    // and hands neki a growing board after every answer.
    public sealed class FriendRanking
    {
        public const int AtOnce = 5;

        private const string TooManyRequests = "(429)";

        public static readonly FriendRanking Shared = new FriendRanking(
            StartThread,
            new RequestPacer(() => DateTime.UtcNow),
            Thread.Sleep);

        private readonly Action<Action> runInBackground;
        private readonly RequestPacer pacer;
        private readonly Action<TimeSpan> sleep;
        private readonly object gate;
        private readonly Dictionary<string, List<string>> answers;
        private FriendJob? current;

        public FriendRanking(Action<Action> runInBackground, RequestPacer pacer, Action<TimeSpan> sleep)
            : this(runInBackground, pacer, sleep, new object(), new Dictionary<string, List<string>>())
        {
        }

        private FriendRanking(
            Action<Action> runInBackground,
            RequestPacer pacer,
            Action<TimeSpan> sleep,
            object gate,
            Dictionary<string, List<string>> answers)
        {
            this.gate = gate;
            this.answers = answers;
            this.runInBackground = runInBackground;
            this.pacer = pacer;
            this.sleep = sleep;
        }

        public bool IsAsking
        {
            get
            {
                lock (gate)
                {
                    return current != null && !current.Progress.Done;
                }
            }
        }

        // Asks its own question, but shares the answers and the request budget.
        public FriendRanking Twin()
        {
            return new FriendRanking(runInBackground, pacer, sleep, gate, answers);
        }

        public void Forget()
        {
            lock (gate)
            {
                current = null;
            }
        }

        public static void AskShared(
            int beatmapId,
            string mode,
            string[]? selectedMods,
            int mapStatus,
            bool byPp,
            string profileStorePath,
            string profile,
            Action<List<string>, int, string?> done,
            NekiCalls calls)
        {
            bool sortsByPp = byPp && MapStatus.GivesPp(mapStatus);
            FriendQuestion question = new FriendQuestion(beatmapId, mode, selectedMods, sortsByPp);
            List<Friend> friends = FriendBook.Shared(profileStorePath).Of(profile);
            Shared.Ask(question, friends, done, calls);
        }

        public static void RefreshShared(string profileStorePath, string profile)
        {
            Shared.Refresh(FriendBook.Shared(profileStorePath).Of(profile));
        }

        public void Refresh(List<Friend> friends)
        {
            FriendJob? previous;
            lock (gate)
            {
                previous = current;
            }
            if (previous == null)
            {
                return;
            }
            Ask(previous.Question, friends, previous.Done, previous.Calls);
            previous.Calls.Redraw();
        }
        public static string? SharedNote(int beatmapId)
        {
            return Shared.Note(beatmapId);
        }

        public void Ask(
            FriendQuestion question,
            List<Friend> friends,
            Action<List<string>, int, string?> done,
            NekiCalls calls)
        {
            FriendJob job = new FriendJob(question, friends, done, calls);
            List<Friend> unanswered;
            lock (gate)
            {
                current = job;
                unanswered = friends.Where(friend => !answers.ContainsKey(Key(question, friend))).ToList();
                job.Progress.Checked = friends.Count - unanswered.Count;
            }
            Deliver(job, redraw: false);
            Queue<Friend> waiting = new Queue<Friend>(unanswered);
            int workers = Math.Min(AtOnce, unanswered.Count);
            for (int worker = 0; worker < workers; worker++)
            {
                runInBackground(() => Fetch(job, waiting));
            }
        }

        public string? Note(int beatmapId)
        {
            lock (gate)
            {
                bool sameMap = current != null && current.Question.BeatmapId == beatmapId;
                return sameMap ? current!.Progress.Note() : null;
            }
        }

        private static void StartThread(Action work)
        {
            Thread thread = new Thread(() => work()) { IsBackground = true, Name = "nekiplus friend ranking" };
            thread.Start();
        }

        private static string Key(FriendQuestion question, Friend friend)
        {
            return string.Join(
                "|",
                question.BeatmapId.ToString(CultureInfo.InvariantCulture),
                question.Mode,
                friend.Id.ToString(CultureInfo.InvariantCulture));
        }

        private bool IsCurrent(FriendJob job)
        {
            lock (gate)
            {
                return current == job;
            }
        }

        private void Fetch(FriendJob job, Queue<Friend> waiting)
        {
            while (IsCurrent(job))
            {
                Friend friend;
                lock (waiting)
                {
                    if (waiting.Count == 0)
                    {
                        return;
                    }
                    friend = waiting.Dequeue();
                }
                sleep(pacer.Take());
                if (!IsCurrent(job))
                {
                    return;
                }
                List<string>? scores = ScoresOf(job, friend);
                lock (gate)
                {
                    Count(job, friend, scores);
                }
                Deliver(job, redraw: true);
            }
        }

        // One friend's failure is counted and skipped, whatever went wrong.
        private List<string>? ScoresOf(FriendJob job, Friend friend)
        {
            FriendQuestion question = job.Question;
            try
            {
                string answer = job.Calls.Get(FriendRequest.Url(question.BeatmapId, friend.Id, question.Mode));
                return job.Calls.Read(FriendRequest.WithUsername(answer, friend.Name));
            }
            catch (Exception failure)
            {
                if (failure.Message.Contains(TooManyRequests))
                {
                    pacer.TooManyRequests();
                }
                return null;
            }
        }

        private void Count(FriendJob job, Friend friend, List<string>? scores)
        {
            if (scores == null)
            {
                job.Progress.Failed++;
                return;
            }
            answers[Key(job.Question, friend)] = scores;
            job.Progress.Checked++;
        }

        // Answers can reach the game thread out of order, so the board is built there, from every answer so far.
        private void Deliver(FriendJob job, bool redraw)
        {
            lock (gate)
            {
                job.Progress.Rows = job.Board.Rows(KnownAnswers(job)).Count;
            }
            job.Calls.OnGameThread(() =>
            {
                List<string> rows;
                lock (gate)
                {
                    if (current != job)
                    {
                        return;
                    }
                    rows = job.Board.Rows(KnownAnswers(job));
                }
                job.Done(rows, rows.Count, null);
                if (redraw)
                {
                    job.Calls.Redraw();
                }
            });
        }

        private List<List<string>> KnownAnswers(FriendJob job)
        {
            List<List<string>> known = new List<List<string>>();
            foreach (Friend friend in job.Friends)
            {
                if (answers.TryGetValue(Key(job.Question, friend), out List<string>? scores))
                {
                    known.Add(scores);
                }
            }
            return known;
        }

        private sealed class FriendJob
        {
            public FriendJob(
                FriendQuestion question,
                List<Friend> friends,
                Action<List<string>, int, string?> done,
                NekiCalls calls)
            {
                Question = question;
                Friends = friends;
                Done = done;
                Calls = calls;
                Board = new FriendBoard(question.SelectedMods, calls.ModNames, question.ByPp, calls.PpById);
                Progress = new FriendProgress(question.BeatmapId, friends.Count);
            }

            public FriendQuestion Question { get; }

            public List<Friend> Friends { get; }

            public Action<List<string>, int, string?> Done { get; }

            public NekiCalls Calls { get; }

            public FriendBoard Board { get; }

            public FriendProgress Progress { get; }
        }
    }
}
