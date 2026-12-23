using System;
using System.IO;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class Recorder
    {
        private const double SmallPictureEveryMs = 2000.0;

        private readonly WorkerJob job;
        private readonly GameView game;
        private readonly StepPlan plan;
        private readonly PicturePainter painter;
        private readonly SoundMixer mixer;
        private readonly LoudnessMeter meter;
        private readonly VideoFile video;
        private readonly PictureShare? share;
        private readonly byte[] smallPicture;
        private long steps;
        private DateTime lastSmallPicture = DateTime.MinValue;

        public Recorder(WorkerJob job, GameView game, StepPlan plan)
        {
            this.job = job;
            this.game = game;
            this.plan = plan;
            painter = new PicturePainter(
                job.Width, job.Height, plan.Subframes);
            smallPicture = new byte[painter.SmallPictures.Size];
            int rate = SongRate();
            mixer = new SoundMixer(rate, GameView.SongFile);
            meter = new LoudnessMeter(rate);
            video = new VideoFile(job, rate);
            share = job.PictureShare.Length == 0
                ? null : new PictureShare(job.PictureShare);
            SoundLog.Listener = mixer;
        }

        public SoundReading Sound => meter.Reading;

        public long Frames => steps / plan.StepsPerFrame;

        public double RecordedMs => steps * plan.StepMs;

        public bool WantsNextStep =>
            (steps + 1) % plan.StepsPerSubframe == 0;

        public void StartStep()
        {
            game.BaseFramebuffer = painter.GameFramebuffer;
            painter.BindGame();
        }

        public void StepDrawn()
        {
            if (painter.AddSubframe())
            {
                TakePicture();
            }
        }

        public void StepPassed()
        {
            steps++;
            SongPlace? song = game.Song();
            float[] mix = mixer.MixUntil(RecordedMs, song);
            meter.Add(mix);
            video.AddSound(mix);
        }

        public void Cut()
        {
            mixer.StopAll();
        }

        public void Finish()
        {
            while (!painter.Pictures.IsEmpty)
            {
                CollectPicture();
            }
            SoundLog.Listener = null;
            video.Finish();
            mixer.Dispose();
        }

        private void TakePicture()
        {
            if (painter.Pictures.IsFull)
            {
                CollectPicture();
            }
            painter.AskForPicture();
            ShareSmallPicture();
        }

        private void CollectPicture()
        {
            byte[] room = video.PictureRoom(painter.Pictures.Size);
            painter.Pictures.Collect(room);
            video.AddPicture(room);
        }

        private void ShareSmallPicture()
        {
            if (share == null)
            {
                return;
            }
            if (!painter.SmallPictures.IsEmpty)
            {
                painter.SmallPictures.Collect(smallPicture);
                share.Write(smallPicture,
                    painter.SmallWidth, painter.SmallHeight);
            }
            DateTime now = DateTime.UtcNow;
            if ((now - lastSmallPicture).TotalMilliseconds
                >= SmallPictureEveryMs)
            {
                lastSmallPicture = now;
                painter.AskForSmallPicture();
            }
        }

        private int SongRate()
        {
            const int usualRate = 44100;
            object? track = game.Track;
            byte[]? song = track == null ? null : GameView.SongFile(track);
            if (song == null)
            {
                return usualRate;
            }
            using SongDecoder decoder = new SongDecoder(song, 0f);
            return decoder.Frequency > 0 ? decoder.Frequency : usualRate;
        }
    }
}
