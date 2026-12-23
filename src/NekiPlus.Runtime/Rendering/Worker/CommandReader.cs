using System;
using System.Collections.Concurrent;
using System.Threading;
using NekiPlus.Runtime.Rendering.Messages;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class CommandReader
    {
        private readonly ConcurrentQueue<string> lines =
            new ConcurrentQueue<string>();

        public CommandReader(Action ended)
        {
            Thread thread = new Thread(() => Read(ended))
            {
                Name = "nekiplus commands",
                IsBackground = true,
            };
            thread.Start();
        }

        public void Update(PreviewWish wish)
        {
            while (lines.TryDequeue(out string? line))
            {
                CommandLines.Read(line, wish);
            }
        }

        private void Read(Action ended)
        {
            while (Console.In.ReadLine() is string line)
            {
                lines.Enqueue(line);
            }
            ended();
        }
    }
}
