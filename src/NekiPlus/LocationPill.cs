using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class LocationPill : PaintedControl
{
    private const float TextSize = 12.5f;
    private const float SidePadding = 14f;
    private const float DotRadius = 3.5f;
    private const float DotGap = 9f;
    private const string MissingText = "Couldn't find neki.exe";

    private string folder = "";
    private string fileName = MissingText;
    private bool found;

    public void ShowFound(string exePath)
    {
        found = true;
        folder = Path.GetDirectoryName(exePath) + Path.DirectorySeparatorChar;
        fileName = Path.GetFileName(exePath);
        Invalidate();
    }

    public void ShowMissing()
    {
        found = false;
        folder = "";
        fileName = MissingText;
        Invalidate();
    }

    protected override void Draw(Graphics graphics)
    {
        RectangleF face = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using GraphicsPath pill = Shapes.RoundedRect(face, face.Height / 2f);
        Shapes.Glass(graphics, pill, 0f, Pixels(1f));

        float dotCenterX = Pixels(SidePadding) + Pixels(DotRadius);
        PointF dotCenter = new PointF(dotCenterX, Height / 2f);
        Shapes.GlowingDot(graphics, dotCenter, Pixels(DotRadius), found ? Palette.Success : Palette.Danger);

        float textLeft = dotCenterX + Pixels(DotRadius) + Pixels(DotGap);
        float textRight = Width - Pixels(SidePadding);
        DrawPath(graphics, textLeft, textRight);
    }

    private void DrawPath(Graphics graphics, float left, float right)
    {
        Font font = FontAt(TextSize);
        using StringFormat format = new StringFormat(StringFormat.GenericTypographic)
        {
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        float Measure(string text) => graphics.MeasureString(text, font, PointF.Empty, format).Width;

        float folderSpace = Math.Max(0f, right - left - Measure(fileName));
        string shownFolder = ShortenFolder(folder, folderSpace, Measure);
        float folderWidth = Measure(shownFolder);

        using SolidBrush muted = new SolidBrush(Palette.Muted);
        graphics.DrawString(shownFolder, font, muted, new RectangleF(left, 0, folderWidth, Height), format);

        using SolidBrush bright = new SolidBrush(found ? Palette.Text : Palette.SoftText);
        RectangleF nameBox = new RectangleF(left + folderWidth, 0, right - left - folderWidth, Height);
        graphics.DrawString(fileName, font, bright, nameBox, format);
    }

    private static string ShortenFolder(string path, float maxWidth, Func<string, float> measure)
    {
        if (measure(path) <= maxWidth)
        {
            return path;
        }
        char separator = Path.DirectorySeparatorChar;
        string[] parts = path.TrimEnd(separator).Split(separator);
        string start = parts[0] + separator + "…" + separator;
        string end = "";
        for (int index = parts.Length - 1; index > 0; index--)
        {
            string longerEnd = parts[index] + separator + end;
            if (measure(start + longerEnd) > maxWidth)
            {
                break;
            }
            end = longerEnd;
        }
        return start + end;
    }
}
