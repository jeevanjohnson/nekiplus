using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class TextLine : PaintedControl
{
    private const float SlantAmount = 0.2f;
    private readonly float textSize;
    private readonly bool slanted;
    private Color color;

    public TextLine(float textSize, Color color, bool slanted)
    {
        this.textSize = textSize;
        this.color = color;
        this.slanted = slanted;
    }

    public void Show(string text, Color newColor)
    {
        color = newColor;
        Text = text;
        Invalidate();
    }

    protected override void Draw(Graphics graphics)
    {
        if (slanted)
        {
            Slant(graphics);
        }
        using SolidBrush brush = new SolidBrush(color);
        using StringFormat centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        graphics.DrawString(Text, FontAt(textSize), brush, ClientRectangle, centered);
    }

    private void Slant(Graphics graphics)
    {
        float middleY = Height / 2f;
        using Matrix shear = new Matrix(1, 0, -SlantAmount, 1, SlantAmount * middleY, 0);
        graphics.Transform = shear;
    }
}
