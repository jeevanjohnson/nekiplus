using System.Globalization;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class SizeText
    {
        private const double Step = 1024.0;

        public static string Of(long bytes)
        {
            double size = bytes / (Step * Step);
            if (size < Step)
            {
                return Text(size, "0") + " MB";
            }
            size /= Step;
            return Text(size, size < 100 ? "0.0" : "0") + " GB";
        }

        private static string Text(double number, string shape)
        {
            return number.ToString(shape, CultureInfo.InvariantCulture);
        }
    }
}
