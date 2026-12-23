using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // How the waiting and the finished videos look in the queue.
    public sealed class QueueRows
    {
        private const float MarkUnits = 14f;
        private const float ThumbUnits = 30f;
        private const float GapUnits = 7f;
        private const float WideShare = 16f / 9f;
        private const float RoundUnits = 4f;
        private const float WaitingLight = 0.45f;

        private readonly QueueList list;
        private readonly TaskPictures pictures;
        private readonly Action<RenderTask> remove;
        private readonly Action clear;

        public QueueRows(QueueList list, TaskPictures pictures,
            Action<RenderTask> remove, Action clear)
        {
            this.list = list;
            this.pictures = pictures;
            this.remove = remove;
            this.clear = clear;
        }

        public void Draw(Stage stage, float unit)
        {
            foreach (QueueItem item in list.Seen)
            {
                if (item.Task != null)
                {
                    stage.ShowSmall(pictures.Of(item.Task),
                        Thumb(item.Place, unit), RoundUnits * unit,
                        item.Task.State == JobState.Waiting
                            ? WaitingLight : 1f);
                }
            }
        }

        public void Paint(Painter painter)
        {
            foreach (QueueItem item in list.Seen)
            {
                if (item.Task == null)
                {
                    PaintHeading(painter, item);
                }
                else if (item.Task.State == JobState.Waiting)
                {
                    PaintWaiting(painter, item.Place, item.Task);
                }
                else
                {
                    PaintEnded(painter, item.Place, item.Task);
                }
            }
        }

        private void PaintHeading(Painter painter, QueueItem item)
        {
            painter.Text(item.Heading, item.Place, Theme.Muted);
            if (item.Heading == QueueList.Finished)
            {
                Pill(painter, item.Place, item.Place.Right,
                    "clear list", clear, PillKind.Link);
            }
        }

        private void PaintWaiting(
            Painter painter, RectangleF row, RenderTask task)
        {
            painter.Press(row, _ => { },
                point => list.Drag(task, point.Y));
            PaintGrip(painter, row, painter.IsHot(row)
                ? Theme.Text : Theme.Muted);
            float right = Pill(painter, row, row.Right, "remove",
                () => remove(task), PillKind.Danger);
            PaintWords(painter, row, right, task.Ticket.ShortTitle,
                task.Ticket.Summary + " · "
                    + TimeText.About(task.SecondsLeft), Theme.Muted);
        }

        private void PaintEnded(
            Painter painter, RectangleF row, RenderTask task)
        {
            bool isDone = task.State == JobState.Done;
            float size = painter.Units(6f);
            painter.Dot(new RectangleF(row.X + painter.Units(1f),
                row.Y + ((row.Height - size) / 2), size, size),
                isDone ? Theme.Good : Theme.Bad);
            float right = isDone
                ? Pill(painter, row, Pill(painter, row, row.Right,
                    "open folder", () => VideoActions.OpenFolder(task)),
                    "play", () => VideoActions.Play(task),
                    PillKind.Picked)
                : Pill(painter, row, row.Right, "remove",
                    () => remove(task));
            PaintWords(painter, row, right, task.Ticket.ShortTitle,
                isDone ? TaskWords.Result(task) : task.Problem,
                isDone ? Theme.Muted : Theme.Bad);
        }

        private static void PaintWords(Painter painter, RectangleF row,
            float right, string title, string details, Color colour)
        {
            float line = painter.Units(13f);
            RectangleF words = RectangleF.FromLTRB(
                Thumb(row, painter.Units(1f)).Right
                    + painter.Units(GapUnits),
                row.Y + (row.Height / 2) - line, right, 0);
            words.Height = line;
            painter.Text(title, words, Theme.Text);
            words.Y += line;
            painter.Text(details, words, colour);
        }

        private static void PaintGrip(
            Painter painter, RectangleF row, Color colour)
        {
            const int lines = 3;
            const int columns = 2;
            float size = painter.Units(1.6f);
            float step = painter.Units(3.6f);
            float top = row.Y + ((row.Height - (step * lines)) / 2);
            for (int index = 0; index < lines * columns; index++)
            {
                painter.Dot(new RectangleF(
                    row.X + painter.Units(1f) + (index % columns * step),
                    top + (index / columns * step), size, size), colour);
            }
        }

        // Ends at "right"; gives back where the next thing can end.
        private static float Pill(Painter painter, RectangleF row,
            float right, string text, Action press,
            PillKind kind = PillKind.Plain)
        {
            float width = kind == PillKind.Link
                ? painter.WidthOf(text) + painter.Units(2f)
                : painter.PillWidth(text);
            float height = painter.Units(Painter.PillUnits);
            painter.Pill(text, new RectangleF(right - width,
                row.Y + ((row.Height - height) / 2), width, height),
                press, kind);
            return right - width - painter.Units(GapUnits);
        }

        private static RectangleF Thumb(RectangleF row, float unit)
        {
            float height = ThumbUnits * unit;
            return new RectangleF(row.X + (MarkUnits * unit),
                row.Y + ((row.Height - height) / 2),
                height * WideShare, height);
        }
    }
}
