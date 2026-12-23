using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class LaunchButton : PaintedButton
{
    private const float TextSize = 15f;
    private const float EdgeWidth = 2f;

    private float? filled;

    public void ShowReady(string text)
    {
        filled = null;
        Text = text;
        Invalidate();
    }

    public void ShowProgress(string step, float amount)
    {
        int percent = (int)MathF.Floor(amount * 100f);
        filled = amount;
        Text = step + " · " + percent + "%";
        Invalidate();
    }

    protected override GraphicsPath ShapeOf(RectangleF box)
    {
        return Shapes.RoundedRect(box, box.Height / 2f);
    }

    protected override void DrawFace(Graphics graphics)
    {
        using GraphicsPath face = ShapeOf(Face);
        Shapes.Glass(graphics, face, HoverAmount, Pixels(1f));
        if (filled is float amount)
        {
            DrawFill(graphics, face, amount);
        }
        bool bright = Enabled || filled != null;
        using SolidBrush text = new SolidBrush(bright ? Palette.Text : Palette.Muted);
        using StringFormat centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        graphics.DrawString(Text, FontAt(TextSize), text, Face, centered);
    }

    private void DrawFill(Graphics graphics, GraphicsPath face, float amount)
    {
        RectangleF done = Face;
        done.Width *= amount;
        float edgeWidth = Math.Min(Pixels(EdgeWidth), done.Width);
        RectangleF edge = new RectangleF(done.Right - edgeWidth, done.Top, edgeWidth, done.Height);

        GraphicsState before = graphics.Save();
        graphics.SetClip(face, CombineMode.Intersect);
        using SolidBrush fill = new SolidBrush(Palette.ProgressFill);
        using SolidBrush edgeBrush = new SolidBrush(Palette.Accent);
        graphics.FillRectangle(fill, done);
        graphics.FillRectangle(edgeBrush, edge);
        graphics.Restore(before);
    }
}
