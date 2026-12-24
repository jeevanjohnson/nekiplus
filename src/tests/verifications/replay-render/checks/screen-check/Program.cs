using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;

namespace ScreenCheck
{
    // strip <osu folder>
    // page <osu folder> <game folder> <replay> <map> <pictures> <height>
    // queue <osu folder> <game folder> <replay> <map> <pictures> <ffmpeg>
    // fill, finish <osu folder> <game folder> <replay> <map> <ffmpeg>
    // scores <osu folder> <patched neki.exe> <work folder>
    // fetch <osu folder> <patched neki.exe> <replay that is online> <work folder>
    // friends <osu folder> <pictures> <height>
    // logo <osu folder> <logo picture> <pictures> <height>
    // button <osu folder> <patched neki.exe> <work folder>
    // picture <osu folder> <patched neki.exe> <work folder>, asks osu!
    // new <osu folder> <patched neki.exe> <replay> <work folder>
    public static class Program
    {
        [STAThread]
        public static int Main(string[] arguments)
        {
            const int noSound = 0;
            const int usualRate = 44100;
            SetDllDirectory(arguments[1]);
            BASS_Init(noSound, usualRate, 0, IntPtr.Zero, IntPtr.Zero);
            Report report = new Report();
            switch (arguments[0])
            {
                case "strip":
                    StripCheck.Run(Screen(1080), report);
                    break;
                case "page":
                    int height = int.Parse(arguments[6], CultureInfo.InvariantCulture);
                    new PageCheck(Screen(height), report, Game(arguments), arguments[5]).Run();
                    break;
                case "queue":
                    new QueueLookCheck(Screen(1080), report,
                        Game(arguments), arguments[5]).Run(arguments[6]);
                    break;
                case "fill":
                    new QueueCheck(Game(arguments), report).FillAndDie(arguments[5]);
                    break;
                case "finish":
                    new QueueCheck(Game(arguments), report).Finish();
                    break;
                case "scores":
                    ScoresCheck.Run(arguments[1],
                        arguments[2], arguments[3], report);
                    break;
                case "fetch":
                    FetchCheck.Run(arguments[1], arguments[2],
                        arguments[3], arguments[4], report);
                    break;
                case "friends":
                    int tall = int.Parse(arguments[3], CultureInfo.InvariantCulture);
                    new FriendsCheck(Screen(tall), report, arguments[2]).Run();
                    break;
                case "logo":
                    int high = int.Parse(arguments[4], CultureInfo.InvariantCulture);
                    new LogoCheck(Screen(high), report,
                        arguments[2], arguments[3]).Run();
                    break;
                case "button":
                    ButtonCheck.Run(arguments[1], arguments[2],
                        arguments[3], report);
                    break;
                case "picture":
                    PictureCheck.Run(arguments[1],
                        arguments[2], arguments[3], report);
                    break;
                case "new":
                    NewPlayCheck.Run(arguments[1], arguments[2],
                        arguments[3], arguments[4], report);
                    break;
            }
            Console.WriteLine("failures=" + report.Failures);
            return report.Failures;
        }

        private static HiddenScreen Screen(int height)
        {
            HiddenScreen screen = new HiddenScreen(new Size(height * 16 / 9, height));
            UploadCounter.Start();
            return screen;
        }

        private static GameFolder Game(string[] arguments)
        {
            return new GameFolder(arguments[1], arguments[2], arguments[3], arguments[4]);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetDllDirectory(string folder);

        [DllImport("bass.dll")]
        private static extern bool BASS_Init(
            int device, int rate, int flags, IntPtr window, IntPtr id);
    }
}
