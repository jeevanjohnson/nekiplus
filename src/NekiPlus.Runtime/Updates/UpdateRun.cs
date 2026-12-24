using System.Globalization;

namespace NekiPlus.Runtime.Updates
{
    // One order the launcher works on. It tells how far it is in lines,
    // which arrive on another thread.
    public sealed class UpdateRun
    {
        private volatile string version = string.Empty;
        private volatile float share;
        private volatile bool isOver;
        private volatile bool isDone;

        // Empty when there is no newer one.
        public string Version => version;

        public double Share => share;

        public bool IsOver => isOver;

        public bool IsDone => isDone;

        public void Read(string line)
        {
            if (line.StartsWith(LauncherLink.VersionLine))
            {
                version = line.Substring(LauncherLink.VersionLine.Length);
            }
            else if (line.StartsWith(LauncherLink.ShareLine)
                && float.TryParse(
                    line.Substring(LauncherLink.ShareLine.Length),
                    NumberStyles.Float, CultureInfo.InvariantCulture,
                    out float part))
            {
                share = part;
            }
        }

        public void End(bool isGood)
        {
            isDone = isGood;
            isOver = true;
        }
    }
}
