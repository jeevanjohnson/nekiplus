using System.Drawing.Drawing2D;

namespace NekiTailored;

public sealed class SplashLogo : Control
{
    private readonly string title;

    public SplashLogo(string title)
    {
        this.title = title;
        DoubleBuffered = true;
        BackColor = Palette.Background;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        PaintSplashes(graphics);
        PaintTitle(graphics);
    }

    private void PaintSplashes(Graphics graphics)
    {
        int middleX = Width / 2;
        int middleY = Height / 2;
        using SolidBrush blue = new SolidBrush(Palette.SplashBlue);
        using SolidBrush purple = new SolidBrush(Palette.SplashPurple);
        graphics.FillEllipse(blue, middleX - 120, middleY - 55, 130, 100);
        graphics.FillEllipse(blue, middleX - 60, middleY - 70, 90, 80);
        graphics.FillEllipse(purple, middleX - 10, middleY - 45, 130, 95);
        graphics.FillEllipse(purple, middleX + 40, middleY + 5, 70, 50);
    }

    private void PaintTitle(Graphics graphics)
    {
        using Font font = FitTitleFont(graphics);
        using StringFormat centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        RectangleF area = new RectangleF(0, 0, Width, Height);
        RectangleF shadow = area with { X = 3, Y = 3 };
        using SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(140, 0, 0, 0));
        graphics.DrawString(title.ToUpperInvariant(), font, shadowBrush, shadow, centered);
        graphics.DrawString(title.ToUpperInvariant(), font, Brushes.White, area, centered);
    }

    private Font FitTitleFont(Graphics graphics)
    {
        float size = 40;
        while (size > 12)
        {
            Font font = new Font("Segoe UI Black", size, FontStyle.Italic);
            float width = graphics.MeasureString(title.ToUpperInvariant(), font).Width;
            if (width <= Width - 30)
            {
                return font;
            }
            font.Dispose();
            size -= 2;
        }
        return new Font("Segoe UI Black", size, FontStyle.Italic);
    }
}
