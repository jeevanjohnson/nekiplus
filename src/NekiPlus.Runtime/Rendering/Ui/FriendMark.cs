using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A friend's first letter on a colour that stays theirs, until their
    // picture is there.
    public static class FriendMark
    {
        private const float LetterShare = 0.5f;

        private static readonly Color[] Colours =
        {
            Theme.Accent,
            Color.FromArgb(243, 183, 198),
            Theme.Good,
            Theme.Warn,
            Color.FromArgb(201, 179, 245),
            Color.FromArgb(154, 219, 224),
            Color.FromArgb(242, 181, 154),
        };

        public static void Paint(
            Painter painter, RectangleF place, Friend friend)
        {
            painter.Dot(place, Colours[friend.Id % Colours.Length]);
            string letter = friend.Name.Length == 0
                ? "?" : friend.Name.Substring(0, 1).ToUpperInvariant();
            painter.Text(letter, place, Theme.DarkText,
                StringAlignment.Center, true,
                place.Height / painter.Units(1f) * LetterShare);
        }
    }
}
