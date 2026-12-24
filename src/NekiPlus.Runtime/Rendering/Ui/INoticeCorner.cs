using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // What a screen shows of the notices while the panel is closed.
    public interface INoticeCorner
    {
        // Everything the stack covers now.
        RectangleF Area { get; }

        bool IsOver(PointF point);

        // The mouse here opens the stack.
        bool OpensStack(PointF point);

        void Draw(Stage stage, NoticeWork? work, bool isHeld);

        void MouseMove(PointF point);

        void MouseDown(PointF point);

        void RightDown(PointF point);
    }
}
