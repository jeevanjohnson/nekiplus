using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Windows' own folder window, on its own thread so neki keeps running.
    public static class FolderPicker
    {
        private static readonly ConcurrentQueue<Action> Picked =
            new ConcurrentQueue<Action>();
        private static int openWindows;

        public static IEnumerable<(string, Action)> Rows(
            string usual, Action<string> pick)
        {
            yield return ("neki's Exports folder", () => pick(usual));
            yield return ("Pick a folder…", () => Ask(usual, pick));
        }

        public static void Update()
        {
            while (Picked.TryDequeue(out Action pick))
            {
                pick();
            }
        }

        public static void Ask(string start, Action<string> pick)
        {
            if (Interlocked.Exchange(ref openWindows, 1) == 1)
            {
                return;
            }
            Thread thread = new Thread(() =>
            {
                using FolderBrowserDialog window =
                    new FolderBrowserDialog { SelectedPath = start };
                using Form owner = new Form { TopMost = true };
                if (window.ShowDialog(owner) == DialogResult.OK)
                {
                    string folder = window.SelectedPath;
                    Picked.Enqueue(() => pick(folder));
                }
                openWindows = 0;
            });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
    }
}
