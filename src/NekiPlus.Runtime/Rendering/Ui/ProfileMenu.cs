using System;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // What a click on the player's card opens.
    public static class ProfileMenu
    {
        private const string NoName = "Guest";

        public static object Open(
            GameControls game, Action<NoticeWords> tell)
        {
            object dialog = game.ShowDialog(
                Title(game.ProfileName), usesSkin: true);
            game.AddButton(dialog, "1. View nekiplus profile",
                GameTheme.Blue,
                () => tell(GameNotices.ProfilesComingSoon()));
            game.AddButton(dialog, "2. View local profile",
                GameTheme.Orange, game.OpenLocalProfile);
            game.AddButton(dialog, "3. Close", GameTheme.Grey, () => { });
            return dialog;
        }

        private static string Title(string profileName)
        {
            return string.IsNullOrEmpty(profileName)
                ? NoName : profileName;
        }
    }
}
