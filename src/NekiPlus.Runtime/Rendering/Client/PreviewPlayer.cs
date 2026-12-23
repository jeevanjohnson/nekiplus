using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class PreviewPlayer : IDisposable
    {
        private const long SettleMs = 500;
        private const int LeadMs = 1000;
        private const int LongestLeadMs = 2500;
        private const long AppliedShowsMs = 1400;
        private static readonly SlowPart[] NoParts = new SlowPart[0];

        private readonly WorkerFolder[] folders;
        private readonly Func<RenderOrder> order;
        private readonly Func<(int Width, int Height)> size;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Stopwatch sinceChange = new Stopwatch();
        private readonly Stopwatch sinceMeeting = new Stopwatch();
        private readonly Stopwatch sinceApplied = new Stopwatch();
        private readonly Stopwatch loadClock = Stopwatch.StartNew();
        private readonly SeekWait seekWait = new SeekWait();
        private readonly LoadPace pace = new LoadPace();
        private IReadOnlyList<SlowPart> applied = NoParts;
        private Preview? shown;
        private Preview? next;
        private int meetingMs;
        private int turn;
        private int startMs;

        public PreviewPlayer(GameFiles files, Func<RenderOrder> order,
            Func<(int Width, int Height)> size, int volume)
        {
            Volume = volume;
            this.order = order;
            this.size = size;
            folders = new[]
            {
                new WorkerFolder(files, "preview 1"),
                new WorkerFolder(files, "preview 2"),
            };
            Start();
        }

        // Only for the speakers: never part of the video.
        public int Volume { get; private set; }

        public SoundReading? Sound => shown?.Sound;

        public bool IsPaused { get; private set; }

        public PictureShare? Pictures => shown?.Pictures;

        public int SongMs => seekWait.Shown(
            shown?.Pictures.SongMs ?? startMs, clock.ElapsedMilliseconds);

        public ReplayMistakes Mistakes { get; private set; } =
            ReplayMistakes.None;

        public double? Speed => shown?.Speed;

        public string? Problem => (next ?? shown)?.Problem;

        // Changes the player made that the picture does not show yet.
        public IReadOnlyList<SlowPart> Applying { get; private set; } =
            NoParts;

        public IReadOnlyList<SlowPart> Applied =>
            sinceApplied.IsRunning
                && sinceApplied.ElapsedMilliseconds < AppliedShowsMs
                ? applied : NoParts;

        public double ApplyShare =>
            pace.Share(loadClock.ElapsedMilliseconds);

        public void Change()
        {
            RenderChoices wanted = order().Choices;
            shown?.Show(wanted);
            next?.Show(wanted);
            FindApplying(wanted);
            RenderChoices? coming = (next ?? shown)?.StartedWith;
            bool isShownRight = shown != null && Applying.Count == 0;
            if (isShownRight)
            {
                ForgetNext();
                sinceChange.Reset();
            }
            else if (coming?.SlowChanges(wanted).Count > 0)
            {
                sinceChange.Restart();
                loadClock.Restart();
            }
            else
            {
                sinceChange.Reset();
            }
        }

        public void Update()
        {
            if (sinceChange.ElapsedMilliseconds > SettleMs)
            {
                sinceChange.Reset();
                Start();
            }
            shown?.Update();
            next?.Update();
            if (next?.Problem != null)
            {
                Applying = NoParts;
            }
            if (next != null && next.HasPicture && CanTakeOver(next))
            {
                TakeOver(next);
            }
        }

        public void SetVolume(int percent)
        {
            Volume = percent;
            shown?.SetVolume(percent);
            next?.SetVolume(percent);
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            shown?.Pause(IsPaused);
            if (sinceMeeting.IsRunning)
            {
                Meet(SongMs);
            }
        }

        public void Seek(int songMs)
        {
            startMs = songMs;
            seekWait.Start(songMs, clock.ElapsedMilliseconds);
            shown?.Seek(songMs);
            if (sinceMeeting.IsRunning)
            {
                Meet(songMs);
            }
        }

        public void Dispose()
        {
            sinceChange.Reset();
            sinceMeeting.Reset();
            shown?.Dispose();
            next?.Dispose();
            shown = null;
            next = null;
        }

        private void FindApplying(RenderChoices wanted)
        {
            Applying = shown == null ? NoParts
                : shown.StartedWith.SlowChanges(wanted);
        }

        private void TakeOver(Preview waiting)
        {
            bool isFirst = shown == null;
            pace.Took(loadClock.ElapsedMilliseconds
                + (isFirst ? SettleMs + LeadMs : 0));
            IReadOnlyList<SlowPart> before = Applying;
            shown?.Dispose();
            shown = waiting;
            next = null;
            sinceMeeting.Reset();
            Mistakes = shown.Mistakes ?? Mistakes;
            shown.Pause(IsPaused);
            FindApplying(order().Choices);
            applied = before.Except(Applying).ToList();
            sinceApplied.Restart();
        }

        // The new preview waits, paused, a little ahead of the old one, so
        // its counters have settled when the old one gets there.
        private bool CanTakeOver(Preview waiting)
        {
            const int closeMs = 100;
            if (!sinceMeeting.IsRunning)
            {
                Meet(SongMs);
            }
            long waited = sinceMeeting.ElapsedMilliseconds;
            bool isThere = Math.Abs(
                waiting.Pictures.SongMs - meetingMs) < closeMs;
            if (shown == null)
            {
                return isThere;
            }
            bool isTime = IsPaused
                ? waited >= LeadMs : SongMs >= meetingMs;
            return (isThere && isTime) || waited >= LongestLeadMs;
        }

        private void Meet(int songMs)
        {
            bool isMoving = shown != null && !IsPaused;
            meetingMs = isMoving ? songMs + LeadMs : songMs;
            sinceMeeting.Restart();
            next?.Seek(meetingMs);
        }

        // The folder of the shown preview must stay the one in use.
        private void ForgetNext()
        {
            if (next == null)
            {
                return;
            }
            next.Dispose();
            next = null;
            turn = 1 - turn;
            sinceMeeting.Reset();
        }

        private void Start()
        {
            ForgetNext();
            turn = 1 - turn;
            (int width, int height) = size();
            next = new Preview(folders[turn], order(),
                width, height, SongMs, Volume, isPaused: true);
        }
    }
}
