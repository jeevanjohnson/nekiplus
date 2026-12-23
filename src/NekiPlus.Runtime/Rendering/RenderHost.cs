using System;
using System.Diagnostics;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering
{
    public static class RenderHost
    {
        private static IFrameListener? listener;

        public static bool SkipsFrame()
        {
            return RenderMode.IsOn && Guard(() => Listener().SkipsFrame());
        }

        public static void FrameStarts()
        {
            if (RenderMode.IsOn)
            {
                Guard(() => Run(Listener().FrameStarts));
            }
        }

        public static void FrameDrawn()
        {
            if (RenderMode.IsOn)
            {
                Guard(() => Run(Listener().FrameDrawn));
            }
        }

        private static IFrameListener Listener()
        {
            return listener ??= Create(RenderMode.Job!);
        }

        private static IFrameListener Create(WorkerJob job)
        {
            GameView game = new GameView(
                GameMembers.Load(Assembly.GetEntryAssembly()!));
            return job.Kind == JobKind.Export
                ? new ExportSession(job, game)
                : new PreviewSession(job, game);
        }

        private static bool Run(Action action)
        {
            action();
            return true;
        }

        // neki hides errors from its draw loop and carries on, which would
        // leave a broken video behind.
        private static bool Guard(Func<bool> action)
        {
            try
            {
                return action();
            }
            catch (Exception problem)
            {
                WorkerReport.Failed(problem);
                Process.GetCurrentProcess().Kill();
                throw;
            }
        }
    }
}
