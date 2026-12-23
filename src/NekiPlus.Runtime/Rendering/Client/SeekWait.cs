namespace NekiPlus.Runtime.Rendering.Client
{
    // The hidden neki needs a moment to jump. Until its pictures are there,
    // the time the player asked for is shown.
    public sealed class SeekWait
    {
        private const int MostBehindMs = 20;
        private const int MostAheadMs = 150;
        private const long PatienceMs = 2500;

        private int? wantedMs;
        private long askedAt;

        public void Start(int songMs, long now)
        {
            wantedMs = songMs;
            askedAt = now;
        }

        public int Shown(int pictureMs, long now)
        {
            if (wantedMs is not int wanted)
            {
                return pictureMs;
            }
            bool isThere = pictureMs >= wanted - MostBehindMs
                && pictureMs <= wanted + MostAheadMs;
            if (isThere || now - askedAt > PatienceMs)
            {
                wantedMs = null;
                return pictureMs;
            }
            return wanted;
        }
    }
}
