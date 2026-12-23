using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Gets the online scores for a replay's scoreboard. The hidden neki is
    // offline, so the one the player uses asks and hands them over.
    public sealed class BoardSource
    {
        private const string Waiting = "loading scores…";
        private const string Fallback = " showing your local ones.";
        private static readonly BoardRow[] None = new BoardRow[0];

        private readonly BoardAccess access;
        private readonly ReplayFile replay;
        private BoardPick asked = new BoardPick();
        private Task<List<string>>? fetch;
        private List<string>? friendLines;
        private string shownNote = string.Empty;

        public BoardSource(BoardAccess access, ReplayFile replay)
        {
            this.access = access;
            this.replay = replay;
        }

        public IReadOnlyList<BoardRow> Rows { get; private set; } = None;

        public bool IsLoading { get; private set; }

        // Empty when there is nothing the player needs to know.
        public string Note { get; private set; } = string.Empty;

        private string[]? Mods => asked.SameMods
            ? access.Calls.ModNames(replay.Mods) : null;

        // neki works out local pp itself, whatever the map's status is.
        public bool OffersPp(BoardScope scope)
        {
            return scope == BoardScope.Local || access.GivesPp;
        }

        public void Ask(BoardPick pick)
        {
            if (HasSameScores(pick))
            {
                return;
            }
            Forget();
            asked = pick.Copy();
            if (!pick.IsOnline)
            {
                return;
            }
            if (!access.HasScores)
            {
                Note = "this map has no online scores." + Fallback;
                return;
            }
            IsLoading = true;
            Note = Waiting;
            if (pick.Scope == BoardScope.Friends)
            {
                AskFriends();
                return;
            }
            AskEveryone();
        }

        // Returns whether there is something new to show.
        public bool Update()
        {
            if (IsLoading)
            {
                Read();
            }
            bool isNew = Note != shownNote;
            shownNote = Note;
            return isNew;
        }

        public void Forget()
        {
            access.FriendRanking.Forget();
            asked = new BoardPick();
            fetch = null;
            friendLines = null;
            Rows = None;
            Note = string.Empty;
            IsLoading = false;
        }

        // Everyone's scores are only sorted by pp, but a friend's best score
        // can be another one.
        private bool HasSameScores(BoardPick pick)
        {
            bool isLocal = !pick.IsOnline && !asked.IsOnline;
            bool canDifferByPp = pick.Scope == BoardScope.Friends;
            return isLocal || (pick.Scope == asked.Scope
                && pick.SameMods == asked.SameMods
                && (!canDifferByPp || pick.ByPp == asked.ByPp));
        }

        private void AskEveryone()
        {
            string url = BoardRequest.Url(
                access.BeatmapId, replay.Mode, Mods);
            NekiCalls calls = access.Calls;
            fetch = Task.Run(() => calls.Read(calls.Get(url)));
        }

        private void AskFriends()
        {
            FriendQuestion question = new FriendQuestion(
                access.BeatmapId, BoardRequest.Mode(replay.Mode), Mods,
                asked.ByPp && access.GivesPp);
            access.FriendRanking.Ask(question, access.Friends(),
                (lines, _, __) => friendLines = lines,
                access.Calls.WithoutRedraw());
        }

        private void Read()
        {
            if (asked.Scope == BoardScope.Friends)
            {
                ReadFriends();
            }
            else if (fetch!.IsFaulted)
            {
                End(new List<string>(),
                    "osu! did not send the scores." + Fallback);
            }
            else if (fetch.IsCompleted)
            {
                End(fetch.Result, "nobody has a score here." + Fallback);
            }
        }

        private void ReadFriends()
        {
            string? progress =
                access.FriendRanking.Note(access.BeatmapId);
            if (friendLines == null || access.FriendRanking.IsAsking)
            {
                Note = "friends: " + (progress ?? Waiting);
                return;
            }
            string problem = (progress ?? "no friend has a score here")
                .TrimEnd('.').ToLowerInvariant();
            End(friendLines, problem + "." + Fallback);
            if (Rows.Count > 0 && progress != null)
            {
                Note = "friends: " + problem;
            }
        }

        private void End(List<string> lines, string whyEmpty)
        {
            Rows = lines.Where(line => !IsThisPlay(new ScoreLine(line)))
                .Select(line => new BoardRow(line, PpOf(line)))
                .ToList();
            Note = Rows.Count == 0 ? whyEmpty : string.Empty;
            IsLoading = false;
        }

        // The replay already has a row of its own.
        private bool IsThisPlay(ScoreLine line)
        {
            return line.Score == replay.Points && string.Equals(
                line.Player, replay.Player,
                StringComparison.OrdinalIgnoreCase);
        }

        private double? PpOf(string line)
        {
            Dictionary<long, double> all = access.Calls.PpById;
            lock (all)
            {
                return all.TryGetValue(new ScoreLine(line).Id,
                    out double pp) ? pp : (double?)null;
            }
        }
    }
}
