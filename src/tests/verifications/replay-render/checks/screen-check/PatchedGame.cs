using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ScreenCheck
{
    // Loads the patched neki without starting it.
    public static class PatchedGame
    {
        private const BindingFlags Any = BindingFlags.Static
            | BindingFlags.Public | BindingFlags.NonPublic;

        public static Assembly Load(string osuFolder, string executable, string workFolder)
        {
            AppDomain.CurrentDomain.AssemblyResolve += (_, request) =>
            {
                string path = Path.Combine(osuFolder, new AssemblyName(request.Name).Name + ".dll");
                return File.Exists(path) ? Assembly.LoadFrom(path) : null;
            };
            Assembly neki = Assembly.LoadFrom(executable);
            UseFolder(neki, workFolder);
            return neki;
        }

        // neki sets these at startup. Its settings go in an empty folder here,
        // so no account is signed in and the real settings are not touched.
        private static void UseFolder(Assembly neki, string folder)
        {
            string[] names =
            {
                "ExecutableDirectory", "InstallDirectory", "DataDirectory"
            };
            Type folders = neki.GetTypes().First(type => type.IsAbstract
                && names.All(name => type.GetProperty(name, Any) != null));
            foreach (string name in names)
            {
                folders.GetProperty(name, Any)!.SetValue(null, folder);
            }
        }
    }
}
