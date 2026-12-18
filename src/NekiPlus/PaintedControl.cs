namespace NekiPlus;

public abstract class PaintedControl : Control
{
    protected PaintedControl()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    protected float Pixels(float logicalPixels)
    {
        return logicalPixels * DeviceDpi / 96f;
    }

    protected Font FontAt(float logicalPixels)
    {
        return Typeface.At(logicalPixels, DeviceDpi);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Shapes.Smooth(e.Graphics);
        Draw(e.Graphics);
    }

    protected abstract void Draw(Graphics graphics);
}
