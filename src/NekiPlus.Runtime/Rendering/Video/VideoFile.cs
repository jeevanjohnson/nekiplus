using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Video
{
    public sealed class VideoFile
    {
        private const int WaitingPictures = 4;
        private const int WaitingSounds = 4096;

        private readonly Process ffmpeg;
        private readonly FeedThread pictures;
        private readonly FeedThread sounds;
        private readonly StringBuilder complaints = new StringBuilder();

        public VideoFile(WorkerJob job, int audioRate)
        {
            string pipe = "nekiplus-sound-" + Guid.NewGuid().ToString("N");
            NamedPipeServerStream server = new NamedPipeServerStream(
                pipe, PipeDirection.Out);
            ffmpeg = Start(job.FfmpegPath, FfmpegCommand.For(
                job, @"\\.\pipe\" + pipe, audioRate));
            pictures = new FeedThread("nekiplus pictures",
                WaitingPictures, () => ffmpeg.StandardInput.BaseStream);
            sounds = new FeedThread("nekiplus sounds", WaitingSounds, () =>
            {
                server.WaitForConnection();
                return server;
            });
        }

        public byte[] PictureRoom(int size)
        {
            return pictures.Room(size);
        }

        public void AddPicture(byte[] picture)
        {
            Try(() => pictures.Add(picture));
        }

        public void AddSound(float[] mix)
        {
            byte[] data = new byte[mix.Length * sizeof(float)];
            Buffer.BlockCopy(mix, 0, data, 0, data.Length);
            Try(() => sounds.Add(data));
        }

        // ffmpeg reads pictures and sounds in turns, so both have to be
        // closed before waiting for either.
        public void Finish()
        {
            Try(() =>
            {
                pictures.Close();
                sounds.Close();
                pictures.WaitUntilSent();
                sounds.WaitUntilSent();
            });
            ffmpeg.WaitForExit();
            if (ffmpeg.ExitCode != 0)
            {
                throw new IOException(Complaint());
            }
        }

        private Process Start(string path, string arguments)
        {
            ProcessStartInfo start = new ProcessStartInfo(path, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardError = true,
            };
            Process process = Process.Start(start)!;
            process.ErrorDataReceived += (sender, line) =>
            {
                lock (complaints)
                {
                    complaints.AppendLine(line.Data);
                }
            };
            process.BeginErrorReadLine();
            return process;
        }

        private void Try(Action action)
        {
            try
            {
                action();
            }
            catch (IOException problem)
            {
                const int patienceMs = 2000;
                ffmpeg.WaitForExit(patienceMs);
                throw new IOException(Complaint(), problem);
            }
        }

        private string Complaint()
        {
            lock (complaints)
            {
                string text = complaints.ToString().Trim();
                return text.Length == 0 ? "ffmpeg stopped early" : text;
            }
        }
    }
}
