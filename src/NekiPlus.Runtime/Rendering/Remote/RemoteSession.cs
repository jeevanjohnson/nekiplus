using System.Diagnostics;

namespace NekiPlus.Runtime.Rendering.Remote
{
    // Each command gets a frame of its own. The answer goes out after the
    // frame that shows what the command did.
    public sealed class RemoteSession : IFrameListener
    {
        private readonly RemotePipe pipe = new RemotePipe(
            RemoteMode.PipeName, () => Process.GetCurrentProcess().Kill());
        private readonly RemoteScreen screen;
        private readonly RemoteCommands commands;
        private RemoteRequest? obeyed;
        private string answer = string.Empty;

        public RemoteSession(GameMembers members, GameView game)
        {
            RemoteWindow window = new RemoteWindow(members);
            screen = new RemoteScreen(game, window);
            commands = new RemoteCommands(game, window, screen);
        }

        public bool SkipsFrame()
        {
            return false;
        }

        public void FrameStarts()
        {
            screen.StartFrame();
        }

        public void FrameDrawn()
        {
            obeyed?.Reply(answer);
            obeyed = null;
            if (pipe.TryTake(out RemoteRequest? request))
            {
                answer = commands.Obey(request!.Line);
                obeyed = request;
            }
        }
    }
}
