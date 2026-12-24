using System;
using System.Collections;
using System.Drawing;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // What the notices need to know about the screen under them.
    public sealed class NoticeScreen
    {
        private const string MenuScreen = "Menu";
        private const string SelectScreen = "SelectPlay";
        private const string ResultsScreen = "Rank";

        // osu!'s own songselect-bottom picture: the line on the bar starts
        // 90 pixels above the end of a screen 768 pixels high.
        private const float BarShare = 90f / 768f;
        private const float LightBehindWindow = 0.8f;
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly GameControls game;
        private readonly ProfileWindows windows;
        private readonly FieldInfo dialog;
        private readonly FieldInfo card;
        private readonly FieldInfo sprites;
        private readonly FieldInfo box;
        private readonly FieldInfo menu;
        private readonly FieldInfo light;
        private readonly FieldInfo options;
        private readonly MethodInfo optionsAreOpen;

        public NoticeScreen(GameControls game, ProfileWindows windows)
        {
            this.game = game;
            this.windows = windows;
            GameMembers members = game.Members;
            dialog = members.Field("shownDialog");
            card = members.Field("playerCard");
            sprites = members.Field("cardSprites");
            box = members.Field("spriteBox");
            menu = members.Field("menuLayer");
            light = members.Field("layerLight");
            options = members.Field("options");
            optionsAreOpen = members.Method("optionsAreOpen");
        }

        public bool IsMenu => game.ShowsMainMenu;

        // The border stays in view behind the profile windows, but it is not
        // in use there.
        public bool IsBehindWindow =>
            dialog.GetValue(null) is object shown && windows.Has(shown);

        public NoticeSpot Spot()
        {
            if (dialog.GetValue(null) != null && !IsBehindWindow)
            {
                return NoticeSpot.None;
            }
            switch (game.Screen)
            {
                case MenuScreen when !HasOpenOptions() && HasCard():
                    return NoticeSpot.BelowCard;
                case SelectScreen when HasCard():
                    return NoticeSpot.AboveCard;
                case ResultsScreen when !IsBehindWindow:
                    return NoticeSpot.Bell;
                default:
                    return NoticeSpot.None;
            }
        }

        public static float BarTop(float screenHeight)
        {
            return (float)Math.Floor(screenHeight * (1 - BarShare));
        }

        // The card's back is the first thing it draws.
        public RectangleF Card()
        {
            object place = box.GetValue(Sprites()![0])!;
            float Side(string name) => Convert.ToSingle(
                place.GetType().GetField(name, Any)!.GetValue(place));
            return new RectangleF(Side("X"), Side("Y"),
                Side("Width"), Side("Height"));
        }

        // The closed main menu fades away after a while, also under a mouse
        // that moves.
        public float Light()
        {
            if (IsBehindWindow)
            {
                return LightBehindWindow;
            }
            return game.ShowsMainMenu
                && menu.GetValue(null) is object layer
                ? (float)light.GetValue(layer)! : 1f;
        }

        private bool HasOpenOptions()
        {
            return options.GetValue(null) is object shown
                && (bool)optionsAreOpen.Invoke(shown, null)!;
        }

        private bool HasCard()
        {
            return Sprites()?.Count > 0 && Card().Width > 0;
        }

        private IList? Sprites()
        {
            return card.GetValue(null) is object own
                ? (IList?)sprites.GetValue(own) : null;
        }
    }
}
