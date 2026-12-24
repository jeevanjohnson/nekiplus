using System.Drawing;

namespace NekiPlus.Runtime.Notices
{
    // A stack gets shorter when one of its notices closes. The place it has
    // covered still counts as the stack until the mouse leaves it.
    public sealed class HeldArea
    {
        private RectangleF? area;

        public bool IsHeld => area != null;

        public void Follow(PointF mouse, bool isOnStack)
        {
            if (area?.Contains(mouse) == false)
            {
                area = null;
            }
            if (area == null && isOnStack)
            {
                area = new RectangleF(mouse, SizeF.Empty);
            }
        }

        public void Cover(RectangleF place)
        {
            if (area is RectangleF now)
            {
                area = RectangleF.Union(now, place);
            }
        }

        public void LetGo()
        {
            area = null;
        }
    }
}
