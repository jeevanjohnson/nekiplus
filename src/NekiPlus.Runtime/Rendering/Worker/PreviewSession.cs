using System.Collections.Generic;
using System.Diagnostics;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Gl;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class PreviewSession : IFrameListener
    {
        private const int ColourBytes = 4;
        private const int StopBeforeEndMs = 150;
        private const long PictureEveryMs = 15;

        private readonly GameView game;
        private readonly ReplayStarter starter;
        private readonly PlayScreen playScreen;
        private readonly CommandReader commands;
        private readonly MistakeFinder mistakes;
        private readonly PreviewMeter meter = new PreviewMeter();
        private readonly PictureShare share;
        private readonly WorkerJob job;
        private readonly Stopwatch drawClock = Stopwatch.StartNew();
        private GlTarget? target;
        private GlReadback? readback;
        private byte[]? picture;
        private readonly PreviewWish wish = new PreviewWish();

        public PreviewSession(WorkerJob job, GameView game)
        {
            this.job = job;
            this.game = game;
            starter = new ReplayStarter(game);
            playScreen = new PlayScreen(game);
            share = new PictureShare(job.PictureShare);
            commands = new CommandReader(
                () => Process.GetCurrentProcess().Kill());
            mistakes = new MistakeFinder(game);
            wish.SeekMs = job.StartMs ?? 0;
        }

        public bool SkipsFrame()
        {
            starter.Step();
            if (starter.HasStarted)
            {
                Obey();
            }
            if (!starter.HasStarted
                || drawClock.ElapsedMilliseconds >= PictureEveryMs)
            {
                drawClock.Restart();
                return false;
            }
            return true;
        }

        public void FrameStarts()
        {
            if (!starter.HasStarted)
            {
                return;
            }
            target ??= new GlTarget(
                job.Width, job.Height, GlConstants.Rgba8, true);
            game.BaseFramebuffer = target.Framebuffer;
            target.Bind();
        }

        public void FrameDrawn()
        {
            playScreen.FrameDrawn();
            if (target == null || !game.IsPlaying || !mistakes.HasFinished)
            {
                return;
            }
            readback ??= new GlReadback(
                job.Width, job.Height, GlConstants.Bgra, ColourBytes);
            picture ??= new byte[readback.Size];
            if (readback.IsFull)
            {
                readback.Collect(picture);
                share.SetSongMs(game.SongTimeMs);
                share.Write(picture, job.Width, job.Height);
            }
            target.Bind();
            readback.Ask();
        }

        private void ChangeSettings()
        {
            foreach (KeyValuePair<string, int> pair in wish.Settings)
            {
                Change(pair.Key, pair.Value);
            }
            wish.Settings.Clear();
        }

        private void Change(string setting, int value)
        {
            if (setting == WorkerSettings.OutputKey)
            {
                Bass.SetOutput(value);
                return;
            }
            game.Change(setting, value);
            meter.Change(setting, value);
        }

        private void Obey()
        {
            commands.Update(wish);
            ChangeSettings();
            if (!playScreen.HasBeenDrawn || !game.CanControlReplay)
            {
                return;
            }
            if (!mistakes.HasFinished)
            {
                mistakes.Step();
                if (mistakes.HasFinished)
                {
                    WorkerReport.Speed(game.Song()?.Rate ?? 1.0);
                }
                return;
            }
            if (wish.SeekMs is int seekMs)
            {
                game.SeekReplay(seekMs);
                wish.SeekMs = null;
                meter.Cut();
            }
            bool atEnd = game.SongTimeMs
                >= game.SongLengthMs - StopBeforeEndMs;
            if (game.IsReplayPaused != (wish.Paused || atEnd))
            {
                game.ToggleReplay();
            }
            meter.Step(game.LiveSong());
        }
    }
}
