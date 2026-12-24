using System.Drawing;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class BellIcon
    {
        private const float Grid = 24f;
        private const float LineUnits = 1.1f;

        private static readonly PointF[] Bell =
        {
            new PointF(3.5f, 16f), new PointF(5f, 14f),
            new PointF(6f, 9f), new PointF(7.8f, 4.8f),
            new PointF(12f, 3f), new PointF(16.2f, 4.8f),
            new PointF(18f, 9f), new PointF(19f, 14f),
            new PointF(20.5f, 16f), new PointF(3.5f, 16f),
        };

        private static readonly PointF[] Clapper =
        {
            new PointF(10f, 20f), new PointF(12f, 21.2f),
            new PointF(14f, 20f),
        };

        public static void Paint(
            Painter painter, RectangleF place, Color colour)
        {
            PointF[] Placed(PointF[] points) => points
                .Select(point => new PointF(
                    place.X + (point.X / Grid * place.Width),
                    place.Y + (point.Y / Grid * place.Height)))
                .ToArray();
            painter.Stroke(colour, LineUnits, Placed(Bell));
            painter.Stroke(colour, LineUnits, Placed(Clapper));
        }
    }
}
