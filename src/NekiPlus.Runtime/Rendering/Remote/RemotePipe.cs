using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Pipes;
using System.Threading;

namespace NekiPlus.Runtime.Rendering.Remote
{
    // Anyone may leave and come back later. A neki that is forgotten has to
    // close by itself, because nobody can see it.
    public sealed class RemotePipe
    {
        private static readonly TimeSpan LongestQuiet =
            TimeSpan.FromMinutes(10);

        private readonly ConcurrentQueue<RemoteRequest> requests =
            new ConcurrentQueue<RemoteRequest>();
        private readonly string name;
        private readonly Timer quiet;

        public RemotePipe(string name, Action whenForgotten)
        {
            this.name = name;
            quiet = new Timer(
                _ => whenForgotten(), null,
                LongestQuiet, Timeout.InfiniteTimeSpan);
            new Thread(Listen)
            {
                Name = "nekiplus remote",
                IsBackground = true,
            }.Start();
        }

        public bool TryTake(out RemoteRequest? request)
        {
            return requests.TryDequeue(out request);
        }

        private void Listen()
        {
            while (true)
            {
                using NamedPipeServerStream pipe = new NamedPipeServerStream(
                    name, PipeDirection.InOut, 1);
                pipe.WaitForConnection();
                try
                {
                    Talk(pipe);
                }
                catch (IOException)
                {
                    // The other side left in the middle of an answer.
                }
            }
        }

        private void Talk(Stream pipe)
        {
            StreamReader questions = new StreamReader(pipe);
            StreamWriter answers = new StreamWriter(pipe) { AutoFlush = true };
            while (questions.ReadLine() is string line)
            {
                quiet.Change(LongestQuiet, Timeout.InfiniteTimeSpan);
                RemoteRequest request = new RemoteRequest(line);
                requests.Enqueue(request);
                answers.WriteLine(request.WaitForAnswer());
            }
        }
    }
}
