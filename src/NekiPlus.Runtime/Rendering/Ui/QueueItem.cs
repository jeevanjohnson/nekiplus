using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // One line of the queue's list: a heading, or a video below it.
    public sealed class QueueItem
    {
        private const float HeadingUnits = 22f;
        private const float RowUnits = 40f;

        public QueueItem(string heading, RenderTask? task = null)
        {
            Heading = heading;
            Task = task;
        }

        public string Heading { get; }

        public RenderTask? Task { get; }

        public float HeightUnits =>
            Task == null ? HeadingUnits : RowUnits;

        public RectangleF Place { get; set; }

        public float Middle => Place.Y + (Place.Height / 2);
    }
}
