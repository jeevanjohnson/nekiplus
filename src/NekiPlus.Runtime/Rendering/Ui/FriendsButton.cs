using System;
using System.Diagnostics;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // "friends · 12" at the right of song select's two ranking menus.
    public sealed class FriendsButton
    {
        private const long CheckMs = 250;

        // In neki's own units, up to its icon for the scores' web page.
        private static readonly RectangleF Place =
            new RectangleF(140f, 73.5f, 58f, 15f);

        private readonly GameControls game;
        private readonly Action press;
        private readonly Stopwatch sinceCheck = new Stopwatch();
        private GameTextButton? button;
        private string shown = string.Empty;

        public FriendsButton(GameControls game, Action press)
        {
            this.game = game;
            this.press = press;
        }

        public void AddTo(object layer)
        {
            shown = Words();
            button = new GameTextButton(
                game.Members, layer, shown, Place, press);
            sinceCheck.Restart();
        }

        // The list also changes with the profile and by hand in its file.
        public void Update()
        {
            if (button == null || sinceCheck.ElapsedMilliseconds < CheckMs)
            {
                return;
            }
            sinceCheck.Restart();
            string now = Words();
            if (now != shown)
            {
                shown = now;
                button.Say(now);
            }
        }

        private string Words()
        {
            return "friends · " + game.Friends().Count;
        }
    }
}
