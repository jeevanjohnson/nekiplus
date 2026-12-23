using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class RenderQueue
    {
        private const string FolderName = "export";
        private const string ReplayFolder = "waiting replays";

        private readonly GameFiles files;
        private readonly LiveSettings settings;
        private readonly SavedQueue saved;
        private readonly List<RenderTask> tasks = new List<RenderTask>();
        private bool wasBackground;
        private bool isStopped;

        public RenderQueue(GameFiles files, LiveSettings settings)
        {
            this.files = files;
            this.settings = settings;
            saved = new SavedQueue(files.WorkFolder);
            wasBackground = settings.IsBackground;
            DeleteUnfinishedVideo();
            Restore();
        }

        public IReadOnlyList<RenderTask> Tasks => tasks;

        public RenderTask? Current => tasks.FirstOrDefault(
            task => task.State == JobState.Rendering);

        // The video that finished or failed last, for the notice.
        public RenderTask? LastEnded { get; private set; }

        public int Left => tasks.Count(task => task.IsLeft);

        public int Waiting => tasks.Count(
            task => task.State == JobState.Waiting);

        public double SecondsLeft => tasks
            .Where(task => task.IsLeft)
            .Sum(task => task.SecondsLeft);

        // Counts this run only: rows finished before it started are over.
        public int RunPosition { get; private set; }

        public int RunTotal => RunPosition + Waiting;

        private string Replays =>
            Path.Combine(files.WorkFolder, ReplayFolder);

        public RenderTask Add(RenderOrder order, string ffmpeg,
            Encoder encoder, double guessedSeconds)
        {
            string name = order.Score.VideoName.From(settings.NamePattern);
            string output = VideoName.FreePath(
                order.Choices.Folder, name, IsTaken);
            string replay = order.Score.CopyReplay(
                Replays, Guid.NewGuid().ToString("N"));
            WorkerJob job = order.ToJob(ffmpeg, encoder,
                output, RenderOrder.NewShareName());
            RenderTask task = NewTask(new RenderTicket(
                order, job, replay, guessedSeconds));
            Save();
            return task;
        }

        public void Update(bool isPlaying)
        {
            if (isStopped)
            {
                return;
            }
            bool isBackground = settings.IsBackground;
            RenderTask? current = Current;
            if (current == null)
            {
                StartNext();
                return;
            }
            if (isBackground != wasBackground)
            {
                wasBackground = isBackground;
                current.SetBackground(isBackground);
            }
            current.Update(
                isBackground, isPlaying && settings.PausesInPlay);
            if (!current.IsLeft)
            {
                LastEnded = current;
                Save();
            }
        }

        public void Remove(RenderTask task)
        {
            tasks.Remove(task);
            task.Dispose();
            Save();
        }

        // "place" counts the waiting videos only.
        public void Move(RenderTask task, int place)
        {
            List<RenderTask> waiting = tasks.Where(
                other => other.State == JobState.Waiting).ToList();
            if (!waiting.Remove(task))
            {
                return;
            }
            waiting.Insert(
                ClipRange.Within(place, 0, waiting.Count), task);
            tasks.RemoveAll(other => other.State == JobState.Waiting);
            tasks.AddRange(waiting);
            Save();
        }

        public void ClearEnded()
        {
            foreach (RenderTask task in
                tasks.Where(task => !task.IsLeft).ToList())
            {
                Remove(task);
            }
        }

        public void CancelAll()
        {
            foreach (RenderTask task in
                tasks.Where(task => task.IsLeft).ToList())
            {
                Remove(task);
            }
        }

        // The saved list stays, so the next neki carries on with it.
        public void Stop()
        {
            isStopped = true;
            Current?.PutBack();
        }

        private RenderTask NewTask(RenderTicket ticket)
        {
            RenderTask task = new RenderTask(
                ticket, new WorkerFolder(files, FolderName));
            tasks.Add(task);
            return task;
        }

        private void StartNext()
        {
            RenderTask? next = tasks.FirstOrDefault(
                task => task.State == JobState.Waiting);
            if (next == null)
            {
                RunPosition = 0;
                return;
            }
            RunPosition++;
            next.Start();
        }

        private void Save()
        {
            saved.Write(tasks.Where(task => task.IsLeft)
                .Select(task => task.Ticket).ToList());
        }

        // neki may have been closed by force in the middle of a render.
        private void DeleteUnfinishedVideo()
        {
            WorkerFolder folder = new WorkerFolder(files, FolderName);
            if (!File.Exists(folder.JobPath))
            {
                return;
            }
            try
            {
                WorkerJob job = WorkerJob.Read(folder.JobPath);
                RenderTask.DeleteIfThere(job.OutputPath);
            }
            catch (SerializationException)
            {
                // Closed while the job was written: no video was begun.
            }
            folder.ForgetJob();
        }

        private void Restore()
        {
            foreach (RenderTicket ticket in saved.Read())
            {
                RenderTask task = NewTask(ticket.With(
                    StillFreePath(ticket.Job.OutputPath),
                    RenderOrder.NewShareName()));
                if (ticket.MissingFile is string problem)
                {
                    task.Refuse(problem);
                }
            }
            DeleteUnusedReplays();
            Save();
        }

        // Another file may have taken the name while neki was closed.
        private string StillFreePath(string path)
        {
            return VideoName.FreePath(Path.GetDirectoryName(path)!,
                Path.GetFileNameWithoutExtension(path), IsTaken);
        }

        private void DeleteUnusedReplays()
        {
            if (!Directory.Exists(Replays))
            {
                return;
            }
            IEnumerable<string> used =
                tasks.Select(task => task.Ticket.ReplayCopy);
            foreach (string replay in Directory.GetFiles(Replays)
                .Except(used, StringComparer.OrdinalIgnoreCase))
            {
                File.Delete(replay);
            }
        }

        private bool IsTaken(string path)
        {
            return File.Exists(path) || tasks.Any(task => task.IsLeft
                && string.Equals(task.OutputPath, path,
                    StringComparison.OrdinalIgnoreCase));
        }
    }
}
