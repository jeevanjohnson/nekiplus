using System;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The profile menu and neki's own windows about profiles.
    public sealed class ProfileWindows
    {
        private const int OwnWindows = 4;

        private readonly Type[] kinds;

        public ProfileWindows(GameMembers members)
        {
            kinds = Enumerable.Range(0, OwnWindows)
                .Select(index => members.Type("profileWindow" + index))
                .ToArray();
        }

        public object? Menu { private get; set; }

        public bool Has(object dialog)
        {
            return dialog == Menu || kinds.Contains(dialog.GetType());
        }
    }
}
