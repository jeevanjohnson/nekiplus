using System;
using System.Windows.Forms;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public interface IPanelTab : IDisposable
    {
        string Name { get; }

        void Paint(PanelRows rows);

        // Called on every frame, for what moves too often to paint.
        void Draw(Stage stage, float unit);

        // Returns whether the tab used the key.
        bool KeyDown(Keys key);

        // Another tab opens or the screen closes.
        void Leave();
    }
}
