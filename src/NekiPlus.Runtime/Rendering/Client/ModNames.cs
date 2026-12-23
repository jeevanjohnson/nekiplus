using System.Text;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class ModNames
    {
        private const int Nightcore = 512;
        private const int DoubleTime = 64;
        private const int HalfTime = 256;
        private const int Perfect = 16384;
        private const int SuddenDeath = 32;

        private static readonly (int Flag, string Name)[] Names =
        {
            (2, "EZ"), (1, "NF"), (HalfTime, "HT"), (8, "HD"), (Nightcore, "NC"),
            (DoubleTime, "DT"), (16, "HR"), (Perfect, "PF"),
            (SuddenDeath, "SD"), (1024, "FL"), (4, "TD"), (128, "RX"),
            (8192, "AP"), (4096, "SO"), (2048, "AT"), (536870912, "V2"),
        };

        public static double Speed(int mods)
        {
            const double faster = 1.5;
            const double slower = 0.75;
            if ((mods & (DoubleTime | Nightcore)) != 0)
            {
                return faster;
            }
            return (mods & HalfTime) != 0 ? slower : 1.0;
        }

        public static string Short(int mods)
        {
            int shown = mods;
            if ((mods & Nightcore) != 0)
            {
                shown &= ~DoubleTime;
            }
            if ((mods & Perfect) != 0)
            {
                shown &= ~SuddenDeath;
            }
            StringBuilder text = new StringBuilder();
            foreach ((int flag, string name) in Names)
            {
                if ((shown & flag) != 0)
                {
                    text.Append(name);
                }
            }
            return text.ToString();
        }
    }
}
