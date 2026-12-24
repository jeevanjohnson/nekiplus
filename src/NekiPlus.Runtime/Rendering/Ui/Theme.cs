using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The colours of the nekiplus launcher.
    public static class Theme
    {
        public static readonly Color Back = Color.Black;
        public static readonly Color Glow = Color.FromArgb(37, 37, 39);
        public static readonly Color Card = Color.FromArgb(12, 12, 13);
        public static readonly Color SolidCard = Color.FromArgb(235, Card);
        public static readonly Color Shade = Color.FromArgb(178, 0, 0, 0);
        public static readonly Color Text = Color.FromArgb(250, 250, 250);
        public static readonly Color SoftText = Color.FromArgb(212, 212, 212);
        public static readonly Color Muted = Color.FromArgb(167, 167, 173);
        public static readonly Color DarkText = Color.FromArgb(16, 20, 28);
        public static readonly Color Groove = Color.FromArgb(44, 44, 47);

        public static readonly Color Glass = White(9);
        public static readonly Color GlassHover = White(20);
        public static readonly Color Line = White(25);
        public static readonly Color LineHover = White(51);

        public static readonly Color Accent = Color.FromArgb(168, 199, 250);
        public static readonly Color AccentHover =
            Color.FromArgb(213, 229, 255);
        public static readonly Color AccentGlass = Color.FromArgb(38, Accent);
        public static readonly Color AccentGlassHover =
            Color.FromArgb(64, Accent);
        public static readonly Color AccentLine = Color.FromArgb(89, Accent);
        public static readonly Color AccentLineHover =
            Color.FromArgb(150, Accent);
        // A dark tab that lets a little of the skin through.
        public static readonly Color TabTop =
            Color.FromArgb(215, 24, 30, 42);
        public static readonly Color TabTopHover =
            Color.FromArgb(230, 52, 64, 88);
        public static readonly Color TabBottom =
            Color.FromArgb(215, 4, 5, 8);
        public static readonly Color ProgressFill =
            Color.FromArgb(87, Accent);

        public static readonly Color Good = Color.FromArgb(159, 220, 181);
        public static readonly Color Warn = Color.FromArgb(243, 208, 138);
        public static readonly Color Bad = Color.FromArgb(255, 146, 146);

        private static Color White(int alpha)
        {
            return Color.FromArgb(alpha, Color.White);
        }
    }
}
