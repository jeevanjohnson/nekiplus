using System;
using System.Threading.Tasks;

namespace NekiPlus.Runtime.Rendering.Remote
{
    public sealed class RemoteRequest
    {
        private static readonly TimeSpan LongestWait =
            TimeSpan.FromSeconds(30);

        private readonly TaskCompletionSource<string> answer =
            new TaskCompletionSource<string>();

        public RemoteRequest(string line)
        {
            Line = line;
        }

        public string Line { get; }

        public void Reply(string text)
        {
            answer.TrySetResult(text);
        }

        public string WaitForAnswer()
        {
            return answer.Task.Wait(LongestWait)
                ? answer.Task.Result
                : "wrong neki is stuck";
        }
    }
}
