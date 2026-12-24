using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The short form of notices: a few lines and a strip with the number.
    public sealed class NoticeLines
    {
        public const float StripUnits = 14f;
        public const float RoundUnits = 7f;

        private const float TitleUnits = 10f;
        private const float LeastTitleUnits = 7.5f;
        private const float DetailUnits = 8.5f;
        private const float TitleRowUnits = 13f;
        private const float DetailRowUnits = 11f;
        private const float BarRowUnits = 5f;
        private const float BarUnits = 1.6f;
        private const float AboveUnits = 3f;
        private const float BelowUnits = 4f;
        private const float SideUnits = 8f;
        private const float DotUnits = 4f;
        private const float DotGapUnits = 6f;
        private const float SignUnits = 9f;
        private const float RuleUnits = 0.6f;
        private const string Everything = "mark all read";

        private readonly NoticeList list;
        private readonly Action open;

        public NoticeLines(NoticeList list, Action open)
        {
            this.list = list;
            this.open = open;
        }

        public static float HeightUnits(IEnumerable<Notice> notices)
        {
            return notices.Sum(notice => HeightUnits(notice.Words));
        }

        // "body" is the box around it all, whose round corners are kept.
        public void Paint(Painter painter, RectangleF body,
            RectangleF room, IEnumerable<Notice> notices, bool ruleOnTop)
        {
            float rule = painter.Units(RuleUnits);
            RectangleF line = room;
            foreach (Notice notice in notices)
            {
                line.Height = painter.Units(HeightUnits(notice.Words));
                PaintLine(painter, body, line, notice);
                painter.Fill(new RectangleF(line.X,
                    ruleOnTop ? line.Y : line.Bottom - rule,
                    line.Width, rule), Theme.Line);
                line.Y = line.Bottom;
            }
        }

        public void PaintStrip(Painter painter, RectangleF body,
            RectangleF strip, string words, bool offersReadAll,
            NoticeWork? work = null)
        {
            if (work != null)
            {
                PaintWork(painter, body, strip, work.Share);
            }
            painter.Press(strip, _ => open());
            Light(painter, body, strip, painter.IsHot(strip));
            RectangleF inside = strip;
            inside.Inflate(-painter.Units(SideUnits), 0);
            painter.Text(words, inside, Theme.AccentHover,
                StringAlignment.Near, false, DetailUnits);
            string count = list.Unread == 0
                ? string.Empty : list.Unread.ToString();
            painter.Text(count, inside, Theme.AccentHover,
                StringAlignment.Far, true, DetailUnits);
            if (offersReadAll)
            {
                inside.Width -= painter.Units(SideUnits)
                    + painter.WidthOf(count, true, DetailUnits);
                PaintReadAll(painter, inside);
            }
        }

        private void PaintReadAll(Painter painter, RectangleF inside)
        {
            float width = painter.WidthOf(Everything, false, DetailUnits)
                + painter.Units(2f);
            RectangleF place = new RectangleF(inside.Right - width,
                inside.Y, width, inside.Height);
            painter.Text(Everything, place,
                painter.IsHot(place) ? Theme.Good : Theme.Muted,
                StringAlignment.Far, false, DetailUnits);
            painter.Press(place, _ => list.ReadAll());
        }

        private void PaintLine(Painter painter, RectangleF body,
            RectangleF line, Notice notice)
        {
            NoticeWords words = notice.Words;
            float side = painter.Units(SideUnits);
            float sign = painter.Units(SignUnits);
            RectangleF row = RectangleF.FromLTRB(
                line.X + side, line.Y + painter.Units(AboveUnits),
                line.Right - (side / 2), line.Bottom);
            row.Height = painter.Units(TitleRowUnits);
            RectangleF cross = new RectangleF(
                row.Right - sign, row.Y, sign, row.Height);
            Action close = () => list.Read(notice);
            painter.Press(line, _ => list.Press(notice), null, close);
            painter.Press(cross, _ => close(), null, close);
            bool isHot = painter.IsHot(line) || painter.IsHot(cross);
            Light(painter, body, line, isHot);
            if (isHot)
            {
                painter.Text("×", cross, painter.IsHot(cross)
                    ? Theme.Text : Theme.Muted, StringAlignment.Center);
            }
            float dot = painter.Units(DotUnits);
            painter.Dot(new RectangleF(row.X,
                row.Y + ((row.Height - dot) / 2), dot, dot),
                NoticeColours.Of(words.Tone));
            PaintWords(painter, RectangleF.FromLTRB(
                row.X + dot + painter.Units(DotGapUnits), row.Y,
                cross.X, row.Bottom), words);
        }

        private static void PaintWords(
            Painter painter, RectangleF row, NoticeWords words)
        {
            RectangleF title = row;
            if (words.Does.Length > 0)
            {
                float sign = painter.Units(SignUnits);
                title.Width -= sign;
                painter.Text("›", new RectangleF(title.Right, title.Y,
                    sign, title.Height), Theme.Accent,
                    StringAlignment.Center);
            }
            painter.Text(words.Title, title, Theme.Text,
                StringAlignment.Near, false,
                Fit(painter, words.Title, title.Width));
            row.Y = row.Bottom;
            row.Height = painter.Units(DetailRowUnits);
            if (words.Detail.Length > 0)
            {
                painter.Text(words.Detail, row, Theme.Muted,
                    StringAlignment.Near, false, DetailUnits);
                row.Y = row.Bottom;
            }
            if (words.Share is double share)
            {
                row.Height = painter.Units(BarUnits);
                row.Y += painter.Units(BarUnits);
                painter.ThinBar(row, share);
            }
        }

        // Long titles get smaller before they are cut off.
        private static float Fit(
            Painter painter, string title, float width)
        {
            float wanted = painter.WidthOf(title, false, TitleUnits)
                + painter.Units(1f);
            return Math.Max(LeastTitleUnits, Math.Min(
                TitleUnits, TitleUnits * width / wanted));
        }

        private static void Light(Painter painter,
            RectangleF body, RectangleF part, bool isHot)
        {
            if (isHot)
            {
                painter.Within(part, () => painter.Box(body,
                    Theme.GlassHover, Color.Transparent, RoundUnits));
            }
        }

        private static void PaintWork(Painter painter, RectangleF body,
            RectangleF strip, double share)
        {
            RectangleF done = strip;
            done.Width *= (float)share;
            painter.Within(done, () => painter.Box(body,
                Theme.ProgressFill, Color.Transparent, RoundUnits));
            float edge = Math.Min(done.Width, painter.Units(1f));
            painter.Fill(new RectangleF(done.Right - edge,
                strip.Y, edge, strip.Height), Theme.Accent);
        }

        private static float HeightUnits(NoticeWords words)
        {
            return AboveUnits + TitleRowUnits + BelowUnits
                + (words.Detail.Length > 0 ? DetailRowUnits : 0)
                + (words.Share != null ? BarRowUnits : 0);
        }
    }
}
