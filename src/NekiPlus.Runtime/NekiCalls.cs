using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    // The parts of neki a friend ranking uses: its osu! API client, its answer reader and its UI thread.
    public sealed class NekiCalls
    {
        public NekiCalls(
            Func<string, string> get,
            Func<string, List<string>> read,
            Func<int, string[]> modNames,
            Action<Action> onGameThread,
            Action redraw,
            Dictionary<long, double> ppById)
        {
            Get = get;
            Read = read;
            ModNames = modNames;
            OnGameThread = onGameThread;
            Redraw = redraw;
            PpById = ppById;
        }

        public Func<string, string> Get { get; }

        public Func<string, List<string>> Read { get; }

        public Func<int, string[]> ModNames { get; }

        public Action<Action> OnGameThread { get; }

        public Action Redraw { get; }

        public Dictionary<long, double> PpById { get; }

        // For answers that do not belong on song select's leaderboard.
        public NekiCalls WithoutRedraw()
        {
            return new NekiCalls(Get, Read, ModNames, OnGameThread, () => { }, PpById);
        }
    }
}
