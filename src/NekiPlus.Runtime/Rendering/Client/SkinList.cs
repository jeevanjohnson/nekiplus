using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class SkinList
    {
        public const string Default = "Default";

        public static IReadOnlyList<string> In(string osuFolder)
        {
            string skins = Path.Combine(osuFolder, "Skins");
            IEnumerable<string> names = Directory.Exists(skins)
                ? Directory.GetDirectories(skins)
                    .Select(path => Path.GetFileName(path)!)
                : new string[0];
            return new[] { Default }.Concat(names
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
