using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class Studio : IDisposable
    {
        private const long SettleMs = 1500;
        private const int EndRoomMs = 2500;

        private readonly GameFiles files;
        private readonly LiveSettings live;
        private readonly RenderQueue queue;
        private readonly Task<RenderTools> tools;
        private readonly Task<WaveLevels> wave;
        private readonly BoardSource board;
        private readonly IReadOnlyDictionary<string, string> settings;
        private readonly Stopwatch sinceChange = Stopwatch.StartNew();
        private Benchmark? benchmark;
        private Estimate estimate;
        private bool needsBenchmark = true;

        public Studio(GameFiles files, LiveSettings live,
            RenderQueue queue, Task<RenderTools> tools, ScoreMap score,
            RenderChoices choices, BoardSource board,
            Func<(int, int)> previewSize)
        {
            this.files = files;
            this.live = live;
            this.queue = queue;
            this.tools = tools;
            Score = score;
            Choices = choices;
            this.board = board;
            AskForBoard();
            settings = live.Snapshot();
            estimate = Estimate.Guess(choices);
            Clip = new ClipRange(score.Map.LastObjectMs + EndRoomMs);
            wave = Task.Run(() => WavePeaks.Read(score.Map.SongPath));
            Player = new PreviewPlayer(
                files, Order, previewSize, live.PreviewVolume);
        }

        public ScoreMap Score { get; }

        public RenderChoices Choices { get; }

        public ClipRange Clip { get; }

        public PreviewPlayer Player { get; }

        // How loud the video would be with every knob as it is now.
        public SoundReading? Sound =>
            Player.Sound?.At(Choices.MasterPercent);

        public IReadOnlyList<int> Misses => Player.Mistakes.Misses;

        // Other modes use the same result for other things.
        public IReadOnlyList<int> SliderBreaks =>
            Score.Replay.Mode == ReplayFile.OsuMode
                ? Player.Mistakes.SliderBreaks : new int[0];

        public WaveLevels? Wave => wave.Status == TaskStatus.RanToCompletion
            ? wave.Result : null;

        public RenderTools? Tools =>
            tools.Status == TaskStatus.RanToCompletion
                ? tools.Result : null;

        public bool LacksFfmpeg => Tools != null && Tools.Ffmpeg == null;

        public double Seconds => estimate.Seconds(Order());

        public long Bytes => estimate.Bytes(Order());

        public bool IsMeasured => estimate.IsMeasured;

        public DiskCheck? Disk { get; private set; }

        public bool CanRender => Tools?.Ffmpeg != null
            && Disk != null && !Disk.IsBlocked && !board.IsLoading;

        public Encoder PickedEncoder => EncoderBook.Pick(
            Choices.Encoder, Tools?.Encoders ?? new Encoder[0]);

        public RenderOrder Order()
        {
            int end = Clip.IsWhole
                ? Math.Min(Clip.LengthMs,
                    Score.Map.LastObjectMs + EndRoomMs)
                : Clip.EndMs;
            return new RenderOrder(Score, Choices.Copy(), settings,
                Clip.StartMs, end, Clip.IsWhole);
        }

        public void Change(
            Action<RenderChoices> change, bool isCostly)
        {
            change(Choices);
            AskForBoard();
            Player.Change();
            if (isCostly)
            {
                StopBenchmark();
                estimate = Estimate.Guess(Choices);
                needsBenchmark = true;
            }
            sinceChange.Restart();
            CheckDisk();
        }

        public void SetLoudness(double lufs)
        {
            if (Player.Sound is SoundReading full && !full.IsSilent)
            {
                Change(choices => choices.MasterPercent =
                    full.MasterFor(lufs), false);
            }
        }

        public void GoToMistake(bool isNext)
        {
            IEnumerable<int> mistakes = Misses.Concat(SliderBreaks);
            int? place = isNext
                ? MistakeJump.Next(mistakes, Player.SongMs)
                : MistakeJump.Previous(mistakes, Player.SongMs);
            if (place is int songMs)
            {
                Player.Seek(songMs);
            }
        }

        public void SongLengthKnown()
        {
            Clip.SetLength(Wave!.LengthMs);
            CheckDisk();
        }

        public void CheckDisk()
        {
            Disk = DiskCheck.Of(Choices.Folder, Bytes);
        }

        // Returns whether the side panel has something new to show.
        public bool Update()
        {
            Player.Update();
            bool hasBoardNews = UpdateBoard();
            return UpdateEstimate() || hasBoardNews;
        }

        private bool UpdateBoard()
        {
            bool wasLoading = board.IsLoading;
            bool hasNews = board.Update();
            if (wasLoading && !board.IsLoading)
            {
                Change(_ => { }, false);
            }
            return hasNews;
        }

        private void AskForBoard()
        {
            if (!Choices.Look.ShowScoreboard)
            {
                board.Forget();
                return;
            }
            board.Ask(Choices.Look.Board);
            if (!board.IsLoading)
            {
                Choices.BoardRows = board.Rows.ToList();
            }
        }

        private bool UpdateEstimate()
        {
            if (Player.Speed is double speed && speed != Score.Speed)
            {
                Score.Speed = speed;
                CheckDisk();
                return true;
            }
            if (benchmark == null)
            {
                StartBenchmark();
                return false;
            }
            benchmark.Update();
            if (!benchmark.HasEnded)
            {
                return false;
            }
            estimate = benchmark.Result ?? estimate;
            benchmark = null;
            CheckDisk();
            return true;
        }

        public RenderTask Render()
        {
            StopBenchmark();
            return queue.Add(
                Order(), Tools!.Ffmpeg!, PickedEncoder, Seconds);
        }

        public void Dispose()
        {
            StopBenchmark();
            board.Forget();
            if (Player.Volume != live.PreviewVolume)
            {
                live.PreviewVolume = Player.Volume;
            }
            Player.Dispose();
        }

        private void StartBenchmark()
        {
            bool isReady = needsBenchmark
                && Tools?.Ffmpeg != null
                && queue.Left == 0
                && Player.Pictures != null
                && sinceChange.ElapsedMilliseconds > SettleMs;
            if (isReady)
            {
                needsBenchmark = false;
                benchmark = new Benchmark(
                    files, Order(), Tools!.Ffmpeg!, PickedEncoder,
                    WorkerProcess.Start);
            }
        }

        private void StopBenchmark()
        {
            benchmark?.Dispose();
            benchmark = null;
        }
    }
}
