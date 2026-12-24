using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class ProgressPanel
    {
        private const float PadUnits = 14f;
        private const float LineUnits = 15f;
        private const float BarTopUnits = 72f;
        private const float BarUnits = 24f;
        private const float StatTopUnits = 110f;
        private const float MainUnits = 28f;
        private const float SmallUnits = 20f;
        private const float GapUnits = 7f;

        private readonly RenderTask task;
        private readonly Action close;
        private readonly Action cancel;
        private string shown = string.Empty;

        public ProgressPanel(
            RenderTask task, Action close, Action cancel)
        {
            this.task = task;
            this.close = close;
            this.cancel = cancel;
            Surface = new Surface(Paint);
        }

        public Surface Surface { get; }

        public void Update()
        {
            string now = TaskWords.Heading(task) + BarText()
                + TaskWords.Speed(task) + TaskWords.TimeLeft(task);
            if (now != shown)
            {
                shown = now;
                Surface.Change();
            }
        }

        public void Draw(Stage stage, float unit)
        {
            if (task.State != JobState.Failed)
            {
                stage.Progress(Bar(Surface.Place, unit),
                    task.State == JobState.Done ? 1 : task.Share, unit);
            }
            Surface.Draw(stage, unit);
        }

        private static RectangleF Bar(RectangleF place, float unit)
        {
            float pad = PadUnits * unit;
            return new RectangleF(place.X + pad,
                place.Y + pad + (BarTopUnits * unit),
                place.Width - (pad * 2), BarUnits * unit);
        }

        private string BarText()
        {
            switch (task.State)
            {
                case JobState.Done: return "done";
                case JobState.Waiting: return "waiting for its turn";
                default: return TaskWords.Percent(task);
            }
        }

        private void Paint(Painter painter)
        {
            RectangleF place = painter.Place;
            painter.Fill(new RectangleF(place.X, place.Y,
                painter.Units(0.5f), place.Height), Theme.Line);
            place.Inflate(
                -painter.Units(PadUnits), -painter.Units(PadUnits));
            RectangleF Line(float topUnits) => new RectangleF(place.X,
                place.Y + painter.Units(topUnits),
                place.Width, painter.Units(LineUnits));
            painter.Text(TaskWords.Heading(task), Line(2f), Theme.Text,
                StringAlignment.Near, true, 14f);
            painter.Text(task.Ticket.ShortTitle, Line(24f), Theme.Text,
                StringAlignment.Near, true);
            painter.Text(task.Ticket.Play, Line(37f), Theme.Muted);
            painter.Text(task.Ticket.Summary, Line(50f), Theme.Muted);
            if (task.State == JobState.Failed)
            {
                RectangleF words = Line(BarTopUnits);
                words.Height = place.Height / 2;
                painter.Paragraph(task.Problem, words, Theme.Bad);
            }
            else
            {
                PaintBar(painter);
                PaintStats(painter, Line(StatTopUnits));
            }
            PaintButtons(painter, place);
        }

        private void PaintBar(Painter painter)
        {
            RectangleF bar = Bar(painter.Place, painter.Units(1f));
            painter.Box(bar, Color.Transparent, Theme.LineHover, 99f);
            painter.Text(BarText(), bar, Theme.Text,
                StringAlignment.Center, true);
        }

        private void PaintStats(Painter painter, RectangleF line)
        {
            void Stat(string name, string value)
            {
                painter.Text(name, line, Theme.Muted);
                painter.Text(value, line, Theme.Text, StringAlignment.Far);
                line.Y += line.Height + painter.Units(2f);
            }
            if (task.State == JobState.Done)
            {
                Stat("size", SizeText.Of(task.Bytes));
                Stat("loudness", SoundAdvice.Lufs(task.Sound));
                Stat("highest peak", SoundAdvice.Peak(task.Sound));
                Stat("saved in", ShortPath.Of(task.Ticket.Choices.Folder));
                return;
            }
            Stat("time", TaskWords.TimeLeft(task));
            Stat("speed", TaskWords.Speed(task));
            line.Y += painter.Units(GapUnits);
            line.Height *= 3;
            painter.Paragraph("you can keep playing while it renders."
                + " its progress is in the notifications.",
                line, Theme.Muted);
        }

        private void PaintButtons(Painter painter, RectangleF place)
        {
            float gap = painter.Units(GapUnits);
            float small = painter.Units(SmallUnits);
            float main = painter.Units(MainUnits);
            RectangleF low = new RectangleF(place.X,
                place.Bottom - small, place.Width, small);
            RectangleF high = new RectangleF(place.X,
                low.Y - gap - main, place.Width, main);
            if (task.State == JobState.Done)
            {
                painter.MainButton("play video", high,
                    () => VideoActions.Play(task));
                low.Width = (low.Width - gap) / 2;
                painter.Pill("open folder", low,
                    () => VideoActions.OpenFolder(task));
                low.X = low.Right + gap;
                painter.Pill("close", low, close);
                return;
            }
            if (task.State == JobState.Failed)
            {
                high.Y = place.Bottom - main;
                painter.MainButton("close", high, close);
                return;
            }
            painter.MainButton("keep playing neki", high, close);
            painter.Pill("cancel this video", low,
                cancel, PillKind.Danger);
        }
    }
}
