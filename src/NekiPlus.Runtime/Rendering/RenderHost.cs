using System;
using System.Diagnostics;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Remote;

namespace NekiPlus.Runtime.Rendering
{
    public static class RenderHost
    {
        private static IFrameListener? listener;

        private static bool HasListener =>
            RenderMode.IsOn || RemoteMode.IsOn;

        public static bool SkipsFrame()
        {
            return HasListener && Guard(() => Listener().SkipsFrame());
        }

        public static void FrameStarts()
        {
            if (HasListener)
            {
                Guard(() => Run(Listener().FrameStarts));
            }
        }

        public static void FrameDrawn()
        {
            if (HasListener)
            {
                Guard(() => Run(Listener().FrameDrawn));
            }
        }

        private static IFrameListener Listener()
        {
            return listener ??= Create(RenderMode.Job);
        }

        private static IFrameListener Create(WorkerJob? job)
        {
            GameMembers members =
                GameMembers.Load(Assembly.GetEntryAssembly()!);
            GameView game = new GameView(members);
            if (job == null)
            {
                return new RemoteSession(members, game);
            }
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
