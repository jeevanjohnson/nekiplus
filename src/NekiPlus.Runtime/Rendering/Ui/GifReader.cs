using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using NekiPlus.Runtime.Pictures;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Reads one gif on its own thread and keeps the next frame ready. It
    // waits while no frame is taken, so a picture nobody sees costs nothing.
    public sealed class GifReader : IDisposable
    {
        private readonly string still;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly ManualResetEventSlim mayWork =
            new ManualResetEventSlim(true);
        private readonly AutoResetEvent taken = new AutoResetEvent(false);
        private readonly object gate = new object();
        private Bitmap? ready;
        private long readyFrom;
        private volatile bool isDone;

        // True when there is no gif, or none that moves.
        public bool HasNothing { get; private set; }

        public GifReader(string still)
        {
            this.still = still;
            new Thread(Work)
            {
                IsBackground = true,
                Name = "nekiplus gif",
                Priority = ThreadPriority.BelowNormal,
            }.Start();
        }

        // The next frame once its time has come. The taker disposes it.
        public Bitmap? Take()
        {
            mayWork.Set();
            lock (gate)
            {
                if (ready == null || clock.ElapsedMilliseconds < readyFrom)
                {
                    return null;
                }
                Bitmap frame = ready;
                ready = null;
                taken.Set();
                return frame;
            }
        }

        public void Rest()
        {
            mayWork.Reset();
        }

        public void Dispose()
        {
            isDone = true;
            mayWork.Set();
            taken.Set();
        }

        // Without the gif the still picture stays, so no problem gets out.
        private void Work()
        {
            try
            {
                byte[]? file = GifShelf.Read(still);
                SmallGif? gif = file == null
                    ? null : SmallGif.Read(file, GoesOn);
                file = null;
                if (gif?.Moves == true)
                {
                    Play(gif);
                }
            }
            catch (Exception)
            {
            }
            lock (gate)
            {
                ready?.Dispose();
                ready = null;
                HasNothing = true;
            }
        }

        // Frames whose time is already over are left out.
        private void Play(SmallGif gif)
        {
            long next = 0;
            while (GoesOn())
            {
                GifMoment moment = gif.Times.At(
                    Math.Max(next, clock.ElapsedMilliseconds));
                Bitmap frame = gif.Frame(moment.Frame);
                lock (gate)
                {
                    ready = frame;
                    readyFrom = moment.Starts;
                }
                next = moment.Ends;
                taken.WaitOne();
            }
        }

        private bool GoesOn()
        {
            mayWork.Wait();
            return !isDone;
        }
    }
}
