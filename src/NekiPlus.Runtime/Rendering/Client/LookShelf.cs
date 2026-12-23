using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Everything the look tab offers for one replay.
    public sealed class LookShelf
    {
        public LookShelf(Look game, IReadOnlyList<string> skins,
            IReadOnlyList<HudPart> hudParts, LookBook book,
            BoardSource board)
        {
            Game = game;
            Skins = skins;
            HudParts = hudParts;
            Book = book;
            Board = board;
        }

        // How the player's own game looks now.
        public Look Game { get; }

        public IReadOnlyList<string> Skins { get; }

        public IReadOnlyList<HudPart> HudParts { get; }

        public LookBook Book { get; }

        public BoardSource Board { get; }

        // A saved look may use a skin that was deleted since.
        public Look Ready(Look look)
        {
            Look ready = look.Copy();
            if (!Skins.Contains(ready.Skin))
            {
                ready.Skin = Game.Skin;
            }
            return ready;
        }
    }
}
