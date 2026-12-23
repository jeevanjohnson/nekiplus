using System;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class HitArea
    {
        public HitArea(RectangleF place,
            Action<PointF>? press, Action<PointF>? drag = null)
        {
            Place = place;
            Press = press;
            Drag = drag;
        }

        public RectangleF Place { get; }

        public Action<PointF>? Press { get; }

        public Action<PointF>? Drag { get; }
    }
}
