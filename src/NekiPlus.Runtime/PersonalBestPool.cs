using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace NekiPlus.Runtime
{
    // neki picks the personal best from these local scores; the pool keeps them so a pp board can pick again.
    public static class PersonalBestPool
    {
        private static readonly ConditionalWeakTable<object, List<INekiScore>> PoolOfMap =
            new ConditionalWeakTable<object, List<INekiScore>>();

        public static void Clear(object map)
        {
            List<INekiScore> pool = PoolOfMap.GetOrCreateValue(map);
            lock (pool)
            {
                pool.Clear();
            }
        }

        public static void Add(object map, INekiScore score)
        {
            List<INekiScore> pool = PoolOfMap.GetOrCreateValue(map);
            lock (pool)
            {
                pool.Add(score);
            }
        }

        public static List<TScore> Of<TScore>(object map)
            where TScore : class, INekiScore
        {
            List<INekiScore> pool = PoolOfMap.GetOrCreateValue(map);
            lock (pool)
            {
                return pool.OfType<TScore>().ToList();
            }
        }
    }
}
