using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class CloseButton : PaintedButton
{
    private const float CornerRadius = 10f;
    private const float CrossSize = 11f;
    private const float StrokeWidth = 1.6f;

    public CloseButton()
    {
        AccessibleName = "Close";
    }

    protected override GraphicsPath ShapeOf(RectangleF box)
    {
        return Shapes.RoundedRect(box, Pixels(CornerRadius));
    }

    protected override void DrawFace(Graphics graphics)
    {
        using GraphicsPath face = ShapeOf(Face);
        using SolidBrush fill = new SolidBrush(Palette.Mix(Palette.Clear, Palette.GhostHover, HoverAmount));
        graphics.FillPath(fill, face);
        DrawCross(graphics);
    }

    private void DrawCross(Graphics graphics)
    {
        float half = Pixels(CrossSize) / 2f;
        PointF center = new PointF(Face.Left + Face.Width / 2f, Face.Top + Face.Height / 2f);
        Color color = Palette.Mix(Palette.CloseIcon, Color.White, HoverAmount);
        using Pen pen = new Pen(color, Pixels(StrokeWidth))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        graphics.DrawLine(pen, center.X - half, center.Y - half, center.X + half, center.Y + half);
        graphics.DrawLine(pen, center.X + half, center.Y - half, center.X - half, center.Y + half);
    }
}
