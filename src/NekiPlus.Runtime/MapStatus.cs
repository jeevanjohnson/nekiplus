namespace NekiPlus.Runtime
{
    public static class MapStatus
    {
        private const int Ranked = 4;
        private const int Approved = 5;

        public static bool GivesPp(int status)
        {
            return status == Ranked || status == Approved;
        }
    }
}
