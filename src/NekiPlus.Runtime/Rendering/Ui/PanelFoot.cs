using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class PanelFoot
    {
        private const float ButtonUnits = 28f;
        private const float LineUnits = 15f;
        private const float GapUnits = 7f;
        private const string FfmpegMissing =
            "ffmpeg.exe was not found. it turns the pictures into a video."
            + " put it next to neki.exe, then open this screen again.";

        private readonly Studio studio;
        private readonly GameFiles files;
        private readonly Action repaint;
        private readonly Action render;

        public PanelFoot(Studio studio, GameFiles files,
            Action repaint, Action render)
        {
            this.studio = studio;
            this.files = files;
            this.repaint = repaint;
            this.render = render;
        }

        // Returns where it starts.
        public float Paint(Painter painter, RectangleF inside,
            Action<RectangleF, IReadOnlyList<(string, Action)>> openMenu)
        {
            float gap = painter.Units(GapUnits);
            float line = painter.Units(LineUnits);
            RectangleF Row(float bottom, float height) => new RectangleF(
                inside.X, bottom - height, inside.Width, height);
            RectangleF button = Row(
                inside.Bottom, painter.Units(ButtonUnits));
            RectangleF cost = Row(button.Y - gap, line);
            RectangleF folder = Row(cost.Y, line);
            float edge = folder.Y - gap;
            painter.Fill(new RectangleF(inside.X, edge,
                inside.Width, painter.Units(0.5f)), Theme.Line);
            PaintButton(painter, button);
            PaintCost(painter, cost);
            PaintFolder(painter, folder, openMenu);
            return PaintNote(painter, inside, edge);
        }

        private void PaintButton(Painter painter, RectangleF place)
        {
            if (studio.LacksFfmpeg)
            {
                painter.MainButton("get ffmpeg", place, FfmpegPage.Open);
                return;
            }
            bool isTight =
                studio.Disk?.Verdict == DiskVerdict.AlmostFull;
            painter.MainButton(isTight ? "render anyway" : "render video",
                place, render, studio.CanRender);
        }

        private void PaintCost(Painter painter, RectangleF place)
        {
            DiskCheck? disk = studio.Disk;
            painter.Text("takes " + TimeText.About(studio.Seconds),
                place, Theme.Muted);
            string size = SizeText.Of(studio.Bytes);
            painter.Text(disk == null ? size : size + " of "
                + SizeText.Of(disk.FreeBytes) + " free on " + disk.Drive,
                place, DiskColour(disk), StringAlignment.Far);
        }

        private void PaintFolder(Painter painter, RectangleF place,
            Action<RectangleF, IReadOnlyList<(string, Action)>> openMenu)
        {
            const string name = "save to";
            const string change = "change";
            float gap = painter.Units(GapUnits);
            float width = painter.WidthOf(change) + painter.Units(2f);
            RectangleF link = new RectangleF(place.Right - width,
                place.Y, width, place.Height);
            painter.Pill(change, link, () => openMenu(place,
                FolderPicker.Rows(files.UsualExports, SaveTo).ToList()),
                PillKind.Link);
            painter.Text(name, place, Theme.Muted);
            painter.Text(ShortPath.Of(studio.Choices.Folder),
                RectangleF.FromLTRB(
                    place.X + painter.WidthOf(name) + gap, place.Y,
                    link.X - gap, place.Bottom),
                Theme.SoftText, StringAlignment.Far);
        }

        private void SaveTo(string folder)
        {
            studio.Change(choices => choices.Folder = folder, false);
            repaint();
        }

        private static Color DiskColour(DiskCheck? disk)
        {
            if (disk == null || disk.IsBlocked)
            {
                return Theme.Bad;
            }
            return disk.Verdict == DiskVerdict.AlmostFull
                ? Theme.Warn : Theme.Muted;
        }

        private float PaintNote(
            Painter painter, RectangleF inside, float bottom)
        {
            const int faint = 20;
            const int clear = 90;
            (string text, bool isStop) = Note();
            if (text.Length == 0)
            {
                return bottom;
            }
            float pad = painter.Units(7f);
            float height = painter.ParagraphHeight(
                text, inside.Width - (pad * 2)) + (pad * 2);
            RectangleF box = new RectangleF(inside.X,
                bottom - painter.Units(GapUnits) - height,
                inside.Width, height);
            Color colour = isStop ? Theme.Bad : Theme.Warn;
            painter.Box(box, Color.FromArgb(faint, colour),
                Color.FromArgb(clear, colour), 8f);
            RectangleF words = box;
            words.Inflate(-pad, -pad);
            painter.Paragraph(text, words, colour);
            return box.Y;
        }

        private (string Text, bool IsStop) Note()
        {
            if (studio.LacksFfmpeg)
            {
                return (FfmpegMissing, true);
            }
            if (studio.Player.Problem is string problem)
            {
                return ("the preview stopped: " + problem, true);
            }
            if (studio.Disk == null)
            {
                return ("the \"save to\" folder can't be used."
                    + " pick another one.", true);
            }
            return (studio.Disk.Message, studio.Disk.IsBlocked);
        }
    }
}
