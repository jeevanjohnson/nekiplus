using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;

namespace NekiPlus.Runtime.Rendering.Video
{
    public sealed class FeedThread
    {
        private const int MostSpare = 4;

        private readonly BlockingCollection<byte[]> waiting;
        private readonly BlockingCollection<byte[]> spare =
            new BlockingCollection<byte[]>(MostSpare);
        private readonly Func<Stream> open;
        private readonly Thread thread;
        private volatile Exception? failure;

        public FeedThread(string name, int most, Func<Stream> open)
        {
            this.open = open;
            waiting = new BlockingCollection<byte[]>(most);
            thread = new Thread(Run) { Name = name, IsBackground = true };
            thread.Start();
        }

        public byte[] Room(int size)
        {
            return spare.TryTake(out byte[]? used) && used.Length == size
                ? used : new byte[size];
        }

        public void Add(byte[] data)
        {
            const int patienceMs = 250;
            while (!waiting.TryAdd(data, patienceMs))
            {
                ThrowIfFailed();
            }
            ThrowIfFailed();
        }

        public void Close()
        {
            waiting.CompleteAdding();
        }

        public void WaitUntilSent()
        {
            thread.Join();
            ThrowIfFailed();
        }

        private void ThrowIfFailed()
        {
            if (failure != null)
            {
                throw new IOException("ffmpeg stopped early", failure);
            }
        }

        private void Run()
        {
            try
            {
                using Stream target = open();
                foreach (byte[] data in waiting.GetConsumingEnumerable())
                {
                    target.Write(data, 0, data.Length);
                    spare.TryAdd(data);
                }
                target.Flush();
            }
            catch (Exception problem) when (problem is IOException
                || problem is ObjectDisposedException)
            {
                failure = problem;
            }
        }
    }
}
