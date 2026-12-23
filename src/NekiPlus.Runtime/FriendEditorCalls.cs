using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    // What the friend editor needs from the game around it.
    public sealed class FriendEditorCalls
    {
        public FriendEditorCalls(
            Func<string, string> lookUp,
            Func<List<string>> profiles,
            Action<Action> inBackground,
            Action<Action> onGameThread,
            Action saved)
        {
            LookUp = lookUp;
            Profiles = profiles;
            InBackground = inBackground;
            OnGameThread = onGameThread;
            Saved = saved;
        }

        public Func<string, string> LookUp { get; }

        public Func<List<string>> Profiles { get; }

        public Action<Action> InBackground { get; }

        public Action<Action> OnGameThread { get; }

        public Action Saved { get; }
    }
}
