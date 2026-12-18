using System.Drawing.Drawing2D;

namespace NekiPlus;

public static class Backdrop
{
    private const float GlowWidth = 350f * 0.72f;
    private const float GlowHeight = 280f * 0.72f;
    private const float GlowCenterHeight = 0.48f;

    public static void Paint(Graphics graphics, Size area, float scale, bool drawBorder)
    {
        Shapes.Smooth(graphics);
        PaintGlow(graphics, area, scale);
        if (drawBorder)
        {
            using Pen border = new Pen(Palette.FrameBorder);
            graphics.DrawRectangle(border, 0, 0, area.Width - 1, area.Height - 1);
        }
    }

    private static void PaintGlow(Graphics graphics, Size area, float scale)
    {
        float width = GlowWidth * scale;
        float height = GlowHeight * scale;
        float left = (area.Width - width) / 2f;
        float top = area.Height * GlowCenterHeight - height / 2f;
        using GraphicsPath ellipse = new GraphicsPath();
        ellipse.AddEllipse(left, top, width, height);
        using PathGradientBrush glow = new PathGradientBrush(ellipse)
        {
            CenterColor = Palette.Glow,
            SurroundColors = [Color.FromArgb(0, Palette.Glow)],
        };
        graphics.FillPath(glow, ellipse);
    }
}
