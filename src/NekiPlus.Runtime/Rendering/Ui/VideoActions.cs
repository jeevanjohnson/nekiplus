using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class VideoActions
    {
        public static void Play(RenderTask task)
        {
            if (!File.Exists(task.OutputPath))
            {
                OpenFolder(task);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(task.OutputPath)
                {
                    UseShellExecute = true,
                });
            }
            catch (Win32Exception)
            {
                // No program on this PC opens videos.
                OpenFolder(task);
            }
        }

        public static void OpenFolder(RenderTask task)
        {
            Process.Start("explorer.exe",
                "/select,\"" + task.OutputPath + "\"");
        }
    }
}
