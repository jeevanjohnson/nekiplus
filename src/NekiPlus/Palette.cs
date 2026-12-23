namespace NekiPlus;

public static class Palette
{
    public static readonly Color Background = Color.Black;
    public static readonly Color Glow = Color.FromArgb(71, 37, 37, 37);
    public static readonly Color FrameBorder = Color.FromArgb(25, 25, 25);

    public static readonly Color Text = Color.FromArgb(250, 250, 250);
    public static readonly Color SoftText = Color.FromArgb(212, 212, 212);
    public static readonly Color Muted = Color.FromArgb(167, 167, 173);
    public static readonly Color CloseIcon = Color.FromArgb(138, 138, 144);

    public static readonly Color Accent = Color.FromArgb(168, 199, 250);
    public static readonly Color AccentHover = Color.FromArgb(213, 229, 255);
    public static readonly Color Success = Color.FromArgb(159, 220, 181);
    public static readonly Color Danger = Color.FromArgb(255, 146, 146);

    public static readonly Color Glass = Color.FromArgb(9, 255, 255, 255);
    public static readonly Color GlassHover = Color.FromArgb(20, 255, 255, 255);
    public static readonly Color Line = Color.FromArgb(25, 255, 255, 255);
    public static readonly Color LineHover = Color.FromArgb(51, 255, 255, 255);
    public static readonly Color GhostHover = Color.FromArgb(17, 255, 255, 255);
    public static readonly Color AccentGlass = Color.FromArgb(20, 168, 199, 250);
    public static readonly Color AccentGlassHover = Color.FromArgb(38, 168, 199, 250);
    public static readonly Color ProgressFill = Color.FromArgb(87, 168, 199, 250);
    public static readonly Color AccentLine = Color.FromArgb(89, 168, 199, 250);
    public static readonly Color AccentLineHover = Color.FromArgb(150, 168, 199, 250);
    public static readonly Color Clear = Color.FromArgb(0, 255, 255, 255);

    public static Color Mix(Color from, Color to, float amount)
    {
        return Color.FromArgb(
            Blend(from.A, to.A, amount),
            Blend(from.R, to.R, amount),
            Blend(from.G, to.G, amount),
            Blend(from.B, to.B, amount));
    }

    private static int Blend(int from, int to, float amount)
    {
        return (int)Math.Round(from + (to - from) * amount);
    }
}
