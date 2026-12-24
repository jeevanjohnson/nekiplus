namespace NekiPlus.Runtime.Updates
{
    // What the launcher and the game know about each other. The launcher
    // is started again with one of these orders, because neki refuses web
    // requests that are not its own.
    public static class LauncherLink
    {
        public const string ExePathName = "NEKIPLUS_EXE";
        public const string UpdatedToName = "NEKIPLUS_UPDATED_TO";
        public const string FindUpdate = "--find-update";
        public const string GetUpdate = "--get-update";
        public const string RestartAfter = "--restart-after";
        public const string VersionLine = "version ";
        public const string ShareLine = "share ";

        private const string ReleasePages =
            "https://github.com/jeevanjohnson/nekiplus/releases/tag/";

        public static string ReleasePage(string version)
        {
            return ReleasePages + version;
        }
    }
}
