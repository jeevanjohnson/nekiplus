using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class SurfaceGroup : IDisposable
    {
        private readonly List<Surface> surfaces;
        private HitArea? held;

        public SurfaceGroup(params Surface[] bottomToTop)
        {
            surfaces = bottomToTop.ToList();
        }

        public bool IsOver(PointF point)
        {
            return Top(point) != null;
        }

        public void MouseDown(PointF point)
        {
            held = Top(point)?.At(point);
            held?.Press?.Invoke(point);
        }

        public void RightDown(PointF point)
        {
            Top(point)?.At(point)?.RightPress?.Invoke();
        }

        public void MouseMove(PointF point)
        {
            if (held != null)
            {
                held.Drag?.Invoke(point);
                return;
            }
            Surface? top = Top(point);
            foreach (Surface surface in surfaces)
            {
                surface.Hover(surface == top ? point : new PointF(-1, -1));
            }
        }

        public void MouseUp()
        {
            held = null;
        }

        public void Dispose()
        {
            surfaces.ForEach(surface => surface.Dispose());
        }

        private Surface? Top(PointF point)
        {
            return surfaces.LastOrDefault(
                surface => surface.Place.Contains(Point.Round(point)));
        }
    }
}
