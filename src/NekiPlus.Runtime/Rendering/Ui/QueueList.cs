using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Every video but the one being made, and which of them fit.
    public sealed class QueueList
    {
        public const string UpNext = "up next";
        public const string Finished = "finished";

        private readonly RenderQueue queue;
        private int first;

        public QueueList(RenderQueue queue)
        {
            this.queue = queue;
        }

        public IReadOnlyList<QueueItem> Items { get; private set; } =
            Array.Empty<QueueItem>();

        public IReadOnlyList<QueueItem> Seen { get; private set; } =
            Array.Empty<QueueItem>();

        public float HeightUnits => Items.Sum(item => item.HeightUnits);

        public void Refresh()
        {
            Items = Part(UpNext, queue.Tasks.Where(
                    task => task.State == JobState.Waiting))
                .Concat(Part(Finished, queue.Tasks.Where(
                    task => !task.IsLeft).Reverse()))
                .ToList();
        }

        public void Scroll(int items)
        {
            first += items;
        }

        public void Fit(RectangleF room, float unit)
        {
            first = ClipRange.Within(first, 0, LastFirst(room, unit));
            List<QueueItem> seen = new List<QueueItem>();
            float top = room.Y;
            foreach (QueueItem item in Items.Skip(first))
            {
                float height = item.HeightUnits * unit;
                if (top + height > room.Bottom + 1)
                {
                    break;
                }
                item.Place = new RectangleF(
                    room.X, top, room.Width, height);
                top += height;
                seen.Add(item);
            }
            Seen = seen;
        }

        // The dragged video takes the place of the row under the mouse.
        public void Drag(RenderTask task, float mouse)
        {
            RenderTask? near = Seen
                .Where(item => item.Task?.State == JobState.Waiting)
                .OrderBy(item => Math.Abs(item.Middle - mouse))
                .FirstOrDefault()?.Task;
            if (near == null || near == task)
            {
                return;
            }
            queue.Move(task, queue.Tasks
                .Where(other => other.State == JobState.Waiting)
                .ToList().IndexOf(near));
        }

        private int LastFirst(RectangleF room, float unit)
        {
            float left = room.Height + 1;
            int index = Items.Count;
            while (index > 0
                && Items[index - 1].HeightUnits * unit <= left)
            {
                index--;
                left -= Items[index].HeightUnits * unit;
            }
            return index;
        }

        private static IEnumerable<QueueItem> Part(
            string heading, IEnumerable<RenderTask> tasks)
        {
            List<QueueItem> rows = tasks.Select(
                task => new QueueItem(heading, task)).ToList();
            return rows.Count == 0 ? rows
                : rows.Prepend(new QueueItem(heading));
        }
    }
}
