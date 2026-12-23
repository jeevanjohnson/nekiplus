using System.Drawing;
using System.Windows.Forms;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public interface IPage
    {
        void Draw(Stage stage);

        void MouseDown(PointF point);

        void MouseMove(PointF point);

        void MouseUp();

        void Wheel(PointF point, int clicks, bool withControl);

        void KeyDown(Keys key);

        void Closed();
    }
}
