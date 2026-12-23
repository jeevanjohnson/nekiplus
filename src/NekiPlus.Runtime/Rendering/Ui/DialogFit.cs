using System.Drawing;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Gl;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // neki lays a dialog out once, for the screen size it opened at. On a
    // new size it closes most of them, but questions and menus stay open.
    public sealed class DialogFit
    {
        private readonly FieldInfo shown;
        private readonly DialogMover mover;
        private object? dialog;
        private Size size;

        public DialogFit(GameMembers members)
        {
            shown = members.Field("shownDialog");
            mover = new DialogMover(members);
        }

        public void Update()
        {
            object? now = shown.GetValue(null);
            if (now == null)
            {
                dialog = null;
                return;
            }
            Size newSize = GlState.ScreenSize();
            bool isSameDialog = ReferenceEquals(now, dialog);
            if (isSameDialog && newSize != size)
            {
                mover.Fit(now, size, newSize);
            }
            dialog = now;
            size = newSize;
        }
    }
}
