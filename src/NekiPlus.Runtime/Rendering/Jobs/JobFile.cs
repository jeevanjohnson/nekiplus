using System;
using System.IO;
using System.Runtime.Serialization;

namespace NekiPlus.Runtime.Rendering.Jobs
{
    // The job a hidden neki works on. Its name says whether the video is
    // finished, so a clean-up after a crash knows which videos to keep.
    public sealed class JobFile
    {
        private const string FinishedName = "done.json";

        private readonly string finishedPath;

        public JobFile(string path)
        {
            Path = path;
            finishedPath = System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(path)!, FinishedName);
        }

        public string Path { get; }

        public WorkerJob? Finished => Read(finishedPath);

        public void Write(WorkerJob job)
        {
            File.Delete(finishedPath);
            job.Write(Path);
        }

        // The video is whole at this point, so trouble with this file must
        // not make it fail.
        public void MarkFinished()
        {
            try
            {
                File.Delete(finishedPath);
                File.Move(Path, finishedPath);
            }
            catch (Exception problem) when (problem is IOException
                || problem is UnauthorizedAccessException)
            {
            }
        }

        // Keeps the job if its video can't be deleted, so the next start
        // of neki tries again.
        public void DropUnfinishedVideo()
        {
            string video = Read(Path)?.OutputPath ?? string.Empty;
            if (video.Length == 0 || PatientDelete.Try(video))
            {
                Forget();
            }
        }

        public void Forget()
        {
            PatientDelete.Try(Path);
        }

        public void ForgetFinished()
        {
            PatientDelete.Try(finishedPath);
        }

        // Half a file means neki closed while writing it: no video was
        // begun.
        private static WorkerJob? Read(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }
            try
            {
                return WorkerJob.Read(path);
            }
            catch (SerializationException)
            {
                return null;
            }
        }
    }
}
