using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class LaunchButton : PaintedButton
{
    private const float TextSize = 15f;

    protected override GraphicsPath ShapeOf(RectangleF box)
    {
        return Shapes.RoundedRect(box, box.Height / 2f);
    }

    protected override void DrawFace(Graphics graphics)
    {
        using GraphicsPath face = ShapeOf(Face);
        Shapes.Glass(graphics, face, HoverAmount, Pixels(1f));
        using SolidBrush text = new SolidBrush(Enabled ? Palette.Text : Palette.Muted);
        using StringFormat centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        graphics.DrawString(Text, FontAt(TextSize), text, Face, centered);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }
}
