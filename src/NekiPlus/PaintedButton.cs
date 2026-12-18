using System.Drawing.Drawing2D;

namespace NekiPlus;

public abstract class PaintedButton : PaintedControl
{
    private const float FocusRoom = 4f;
    private const float FocusRingWidth = 2f;
    private readonly Fade hover = new Fade(Fade.HoverMs);

    protected PaintedButton()
    {
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        hover.Changed += Invalidate;
    }

    public static Rectangle BoundsAround(Rectangle face)
    {
        int room = (int)FocusRoom;
        return Rectangle.Inflate(face, room, room);
    }

    protected float HoverAmount => Enabled ? hover.Amount : 0f;

    protected RectangleF Face
    {
        get
        {
            RectangleF face = ClientRectangle;
            face.Inflate(-Pixels(FocusRoom), -Pixels(FocusRoom));
            return face;
        }
    }

    protected abstract GraphicsPath ShapeOf(RectangleF box);

    protected abstract void DrawFace(Graphics graphics);

    protected override void Draw(Graphics graphics)
    {
        DrawFace(graphics);
        if (Focused && ShowFocusCues)
        {
            DrawFocusRing(graphics);
        }
    }

    protected override bool IsInputKey(Keys keyData)
    {
        return keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            OnClick(EventArgs.Empty);
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hover.To(1f);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover.To(0f);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            hover.Dispose();
        }
        base.Dispose(disposing);
    }

    private void DrawFocusRing(Graphics graphics)
    {
        RectangleF ringBox = Face;
        float grow = Pixels(FocusRoom) - Pixels(FocusRingWidth) / 2f;
        ringBox.Inflate(grow, grow);
        using GraphicsPath ring = ShapeOf(ringBox);
        using Pen pen = new Pen(Palette.Accent, Pixels(FocusRingWidth));
        graphics.DrawPath(pen, ring);
    }
}
