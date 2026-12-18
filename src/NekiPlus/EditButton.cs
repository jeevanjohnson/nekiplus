using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class EditButton : PaintedButton
{
    private const float IconSize = 16f;
    private const float StrokeWidth = 1.6f;

    public EditButton()
    {
        AccessibleName = "Change neki location";
    }

    protected override GraphicsPath ShapeOf(RectangleF box)
    {
        GraphicsPath circle = new GraphicsPath();
        circle.AddEllipse(box);
        return circle;
    }

    protected override void DrawFace(Graphics graphics)
    {
        using GraphicsPath face = ShapeOf(Face);
        Shapes.Glass(graphics, face, HoverAmount, Pixels(1f));
        DrawPencil(graphics);
    }

    private void DrawPencil(Graphics graphics)
    {
        float size = Pixels(IconSize);
        RectangleF iconBox = new RectangleF(
            Face.Left + (Face.Width - size) / 2f,
            Face.Top + (Face.Height - size) / 2f,
            size,
            size);
        Color color = Enabled ? Palette.Mix(Palette.Accent, Palette.AccentHover, HoverAmount) : Palette.Muted;
        using GraphicsPath pencil = Shapes.Pencil(iconBox);
        using Pen pen = new Pen(color, Pixels(StrokeWidth))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        graphics.DrawPath(pen, pencil);
    }
}
