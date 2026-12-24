using System;
using System.Diagnostics;

namespace NekiPlus.Runtime
{
    // What a button does when it opens a web page.
    public static class PageLink
    {
        public const string Problem = "could not open the link.";

        public static EventHandler WhenPressed(string page, Action<string> showProblem)
        {
            return (_, __) => Open(page, OpenInBrowser, showProblem);
        }

        public static void Open(string page)
        {
            Open(page, OpenInBrowser, _ => { });
        }

        public static void Open(string page, Action<string> openPage, Action<string> showProblem)
        {
            try
            {
                openPage(page);
            }
            catch (Exception)
            {
                // Windows can refuse in many ways, and none of them may take the game down.
                showProblem(Problem);
            }
        }

        private static void OpenInBrowser(string page)
        {
            ProcessStartInfo start = new ProcessStartInfo(page) { UseShellExecute = true };
            using (Process.Start(start))
            {
            }
        }
    }
}
