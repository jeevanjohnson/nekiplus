using System.Collections.Generic;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    // What a hidden neki should do, and with which play and settings.
    public sealed class RunRequest
    {
        public RunRequest(WorkerJob job, RenderChoices choices,
            IReadOnlyDictionary<string, string> settings, string replay)
        {
            Job = job;
            Choices = choices;
            Settings = settings;
            Replay = replay;
        }

        public WorkerJob Job { get; }

        public RenderChoices Choices { get; }

        public IReadOnlyDictionary<string, string> Settings { get; }

        public string Replay { get; }
    }
}
