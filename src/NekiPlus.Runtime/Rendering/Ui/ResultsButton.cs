using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Gl;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // "render video" under neki's own Watch replay button.
    public sealed class ResultsButton
    {
        private const float Width = 118f;

        // As high as neki's "Online Ranking" beside it.
        private const float Top = 454f;
        private const float Height = 26f;

        // Left of neki's frame time.
        private const float RoomAtRight = 48f;

        private static readonly RectangleF Place =
            new RectangleF(Width + RoomAtRight, Top, Width, Height);

        private readonly GameMembers members;
        private Action<Size>? add;

        public ResultsButton(GameMembers members)
        {
            this.members = members;
        }

        // Only a drawn frame knows the screen's size, so it waits for one.
        public void AddTo(object layer, Action press)
        {
            add = screen => _ = new GameTabButton(
                members, layer, "render video", Place, screen, press);
        }

        public void Update()
        {
            Action<Size>? waiting = add;
            add = null;
            waiting?.Invoke(GlState.ScreenSize());
        }
    }
}
