using System;
using System.Net;
using System.Reflection;
using System.Threading;
using NekiPlus.Runtime.Rendering;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Asks osu! for one real picture the way the friends page does, while
    // web requests that are not neki's own are refused as in the game.
    public static class PictureCheck
    {
        private const long Player = 2;
        private const int LongestWaitMs = 20000;

        public static void Run(string osuFolder, string executable,
            string workFolder, Report report)
        {
            foreach (string start in new[] { "http://", "https://" })
            {
                WebRequest.RegisterPrefix(start, new Refusal());
            }
            Assembly neki = PatchedGame.Load(osuFolder, executable, workFolder);
            ProfilePictures pictures = FetchCheck.Controls(
                GameMembers.Load(neki), new GameFiles(executable, osuFolder,
                    workFolder, name => name)).ProfilePictures();
            pictures.Of(Player);
            SpinWait.SpinUntil(() => pictures.Loaded > 0, LongestWaitMs);
            report.Check("an osu! picture arrives through neki's own download",
                pictures.Of(Player) != null, "");
            bool refused = false;
            try
            {
                WebRequest.Create("https://a.ppy.sh/2");
            }
            catch (NotSupportedException)
            {
                refused = true;
            }
            report.Check("control: other web requests are refused", refused, "");
        }

        private sealed class Refusal : IWebRequestCreate
        {
            public WebRequest Create(Uri address)
            {
                throw new NotSupportedException(address.Host);
            }
        }
    }
}
