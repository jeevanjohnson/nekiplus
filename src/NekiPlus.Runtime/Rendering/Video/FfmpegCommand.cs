using System.Globalization;

namespace NekiPlus.Runtime.Rendering.Video
{
    public static class FfmpegCommand
    {
        private const string Colours = " -color_range tv -colorspace bt709"
            + " -color_primaries bt709 -color_trc bt709";

        public static string For(
            Jobs.WorkerJob job, string audioPipe, int audioRate)
        {
            string size = Text(job.Width) + "x" + Text(job.Height);
            return "-hide_banner -loglevel error -y"
                + " -thread_queue_size 32 -f rawvideo -pix_fmt nv12"
                + Colours + " -s " + size
                + " -framerate " + Text(job.FramesPerSecond) + " -i pipe:0"
                + " -thread_queue_size 4096 -f f32le"
                + " -ar " + Text(audioRate) + " -ac 2 -i " + audioPipe
                + " -map 0:v -map 1:a " + job.EncoderArguments + Colours
                + " -c:a aac -b:a 192k -movflags +faststart"
                + " \"" + job.OutputPath + "\"";
        }

        private static string Text(int number)
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
