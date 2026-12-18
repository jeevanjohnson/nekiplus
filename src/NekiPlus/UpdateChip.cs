using System.Drawing.Drawing2D;

namespace NekiPlus;

public sealed class UpdateChip : PaintedButton
{
    private const float TextSize = 12f;
    private const float SidePadding = 11f;
    private const float DotRadius = 3f;
    private const float DotGap = 7f;

    private string lead = "";
    private string action = "";

    public UpdateChip()
    {
        AccessibleName = "Update nekiplus";
        Visible = false;
    }

    public void ShowOffer(string versionLabel)
    {
        Show(versionLabel + " is out · ", "update", clickable: true);
    }

    public void ShowProgress(float amount)
    {
        int percent = (int)Math.Round(amount * 100f);
        Show("updating… " + percent + "%", "", clickable: false);
    }

    public void ShowFailure()
    {
        Show("update failed · ", "retry", clickable: true);
    }

    protected override GraphicsPath ShapeOf(RectangleF box)
    {
        return Shapes.RoundedRect(box, box.Height / 2f);
    }

    protected override void DrawFace(Graphics graphics)
    {
        using GraphicsPath face = ShapeOf(Face);
        DrawGlass(graphics, face);

        float dotCenterX = Face.Left + Pixels(SidePadding) + Pixels(DotRadius);
        PointF dotCenter = new PointF(dotCenterX, Face.Top + Face.Height / 2f);
        Shapes.GlowingDot(graphics, dotCenter, Pixels(DotRadius), Palette.Accent);

        float textLeft = dotCenterX + Pixels(DotRadius) + Pixels(DotGap);
        DrawLabel(graphics, textLeft);
    }

    private void Show(string newLead, string newAction, bool clickable)
    {
        lead = newLead;
        action = newAction;
        Enabled = clickable;
        Visible = true;
        Invalidate();
    }

    private void DrawGlass(Graphics graphics, GraphicsPath face)
    {
        float hover = HoverAmount;
        using SolidBrush fill = new SolidBrush(Palette.Mix(Palette.AccentGlass, Palette.AccentGlassHover, hover));
        using Pen line = new Pen(Palette.Mix(Palette.AccentLine, Palette.AccentLineHover, hover), Pixels(1f));
        graphics.FillPath(fill, face);
        graphics.DrawPath(line, face);
    }

    private void DrawLabel(Graphics graphics, float left)
    {
        Font font = FontAt(TextSize);
        using StringFormat format = new StringFormat(StringFormat.GenericTypographic)
        {
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
        };
        float leadWidth = graphics.MeasureString(lead, font, PointF.Empty, format).Width;
        RectangleF leadBox = new RectangleF(left, Face.Top, Face.Right - left, Face.Height);
        RectangleF actionBox = new RectangleF(left + leadWidth, Face.Top, Face.Right - left - leadWidth, Face.Height);

        using SolidBrush leadBrush = new SolidBrush(Palette.Text);
        using SolidBrush actionBrush = new SolidBrush(Palette.Mix(Palette.Accent, Palette.AccentHover, HoverAmount));
        graphics.DrawString(lead, font, leadBrush, leadBox, format);
        graphics.DrawString(action, font, actionBrush, actionBox, format);
    }
}
