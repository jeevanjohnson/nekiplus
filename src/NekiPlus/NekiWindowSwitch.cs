using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class NekiWindowSwitch : PaintedButton
{
    private const float TextSize = 12f;
    private const float Inset = 3f;
    private const string ShowText = "neki launcher";
    private const string SkipText = "straight to game";

    private readonly Fade slide = new Fade(Fade.HoverMs);
    private bool? sideUnderMouse;

    public NekiWindowSwitch()
    {
        AccessibleName = "Open neki launcher or go straight to the game";
        slide.Changed += Invalidate;
    }

    public event Action<bool>? Picked;

    public bool ShowsNekiWindow { get; private set; } = true;

    public void Show(bool showsNekiWindow)
    {
        ShowsNekiWindow = showsNekiWindow;
        slide.To(SlideTarget);
    }

    protected override GraphicsPath ShapeOf(RectangleF box)
    {
        return Shapes.RoundedRect(box, box.Height / 2f);
    }

    protected override void DrawFace(Graphics graphics)
    {
        using GraphicsPath face = ShapeOf(Face);
        Shapes.Glass(graphics, face, HoverAmount, Pixels(1f));
        DrawHighlight(graphics);
        DrawLabel(graphics, ShowText, LeftHalf, picked: ShowsNekiWindow);
        DrawLabel(graphics, SkipText, RightHalf, picked: !ShowsNekiWindow);
    }

    protected override bool IsInputKey(Keys keyData)
    {
        return keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left)
        {
            Pick(true);
        }
        if (e.KeyCode == Keys.Right)
        {
            Pick(false);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        sideUnderMouse = e.X < Width / 2f;
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        bool wanted = sideUnderMouse ?? !ShowsNekiWindow;
        sideUnderMouse = null;
        Pick(wanted);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            slide.Dispose();
        }
        base.Dispose(disposing);
    }

    private float SlideTarget => ShowsNekiWindow ? 0f : 1f;

    private RectangleF LeftHalf => new RectangleF(Face.Left, Face.Top, Face.Width / 2f, Face.Height);

    private RectangleF RightHalf => new RectangleF(Face.Left + Face.Width / 2f, Face.Top, Face.Width / 2f, Face.Height);

    private void Pick(bool showsNekiWindow)
    {
        if (showsNekiWindow == ShowsNekiWindow)
        {
            return;
        }
        Show(showsNekiWindow);
        Picked?.Invoke(showsNekiWindow);
    }

    private void DrawHighlight(Graphics graphics)
    {
        RectangleF box = LeftHalf;
        box.Offset(box.Width * slide.Amount, 0f);
        box.Inflate(-Pixels(Inset), -Pixels(Inset));
        using GraphicsPath highlight = Shapes.RoundedRect(box, box.Height / 2f);
        Color fill = Enabled ? Palette.AccentGlassHover : Palette.Glass;
        Color line = Enabled ? Palette.AccentLine : Palette.Line;
        using SolidBrush brush = new SolidBrush(fill);
        using Pen pen = new Pen(line, Pixels(1f));
        graphics.FillPath(brush, highlight);
        graphics.DrawPath(pen, highlight);
    }

    private void DrawLabel(Graphics graphics, string text, RectangleF half, bool picked)
    {
        Color color = LabelColor(picked);
        using SolidBrush brush = new SolidBrush(color);
        using StringFormat centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        graphics.DrawString(text, FontAt(TextSize), brush, half, centered);
    }

    private Color LabelColor(bool picked)
    {
        if (!Enabled)
        {
            return Palette.Muted;
        }
        if (picked)
        {
            return Palette.AccentHover;
        }
        return Palette.Mix(Palette.Muted, Palette.SoftText, HoverAmount);
    }
}
