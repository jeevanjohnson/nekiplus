using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace NekiPlus;

public static class Shapes
{
    private const float PencilViewBox = 24f;

    public static void Smooth(Graphics graphics)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
    }

    public static void Glass(Graphics graphics, GraphicsPath shape, float hover, float lineWidth)
    {
        using SolidBrush fill = new SolidBrush(Palette.Mix(Palette.Glass, Palette.GlassHover, hover));
        using Pen line = new Pen(Palette.Mix(Palette.Line, Palette.LineHover, hover), lineWidth);
        graphics.FillPath(fill, shape);
        graphics.DrawPath(line, shape);
    }

    public static GraphicsPath RoundedRect(RectangleF box, float radius)
    {
        float diameter = Math.Min(radius * 2, Math.Min(box.Width, box.Height));
        GraphicsPath path = new GraphicsPath();
        path.AddArc(box.Left, box.Top, diameter, diameter, 180, 90);
        path.AddArc(box.Right - diameter, box.Top, diameter, diameter, 270, 90);
        path.AddArc(box.Right - diameter, box.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(box.Left, box.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void GlowingDot(Graphics graphics, PointF center, float radius, Color color)
    {
        float glowRadius = radius * 3f;
        using GraphicsPath glow = new GraphicsPath();
        glow.AddEllipse(Around(center, glowRadius));
        using PathGradientBrush glowBrush = new PathGradientBrush(glow)
        {
            CenterColor = Color.FromArgb(110, color),
            SurroundColors = [Color.FromArgb(0, color)],
        };
        graphics.FillPath(glowBrush, glow);
        using SolidBrush dot = new SolidBrush(color);
        graphics.FillEllipse(dot, Around(center, radius));
    }

    public static GraphicsPath Pencil(RectangleF box)
    {
        GraphicsPath path = new GraphicsPath();
        path.AddLine(Point(box, 4, 20), Point(box, 8, 20));
        path.AddLine(Point(box, 8, 20), Point(box, 18.5f, 9.5f));
        float arcRadius = 2.83f * box.Width / PencilViewBox;
        PointF arcCenter = Point(box, 16.5f, 7.5f);
        path.AddArc(arcCenter.X - arcRadius, arcCenter.Y - arcRadius, arcRadius * 2, arcRadius * 2, 45, -180);
        path.AddLine(Point(box, 14.5f, 5.5f), Point(box, 4, 16));
        path.CloseFigure();
        path.StartFigure();
        path.AddLine(Point(box, 13.5f, 6.5f), Point(box, 17.5f, 10.5f));
        return path;
    }

    private static PointF Point(RectangleF box, float x, float y)
    {
        float scale = box.Width / PencilViewBox;
        return new PointF(box.Left + x * scale, box.Top + y * scale);
    }

    private static RectangleF Around(PointF center, float radius)
    {
        return new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
    }
}
