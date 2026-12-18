using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    public static class Sections
    {
        public static IEnumerable<TSection> WithLast<TSection>(IEnumerable<TSection> sections, TSection last)
        {
            List<TSection> all = new List<TSection>(sections);
            all.Add(last);
            return all;
        }
    }
}
