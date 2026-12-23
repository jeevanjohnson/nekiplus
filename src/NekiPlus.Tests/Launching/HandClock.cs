namespace NekiPlus.Tests.Launching;

public sealed class HandClock : TimeProvider
{
    private long ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        return ticks;
    }

    public void Move(double seconds)
    {
        ticks += TimeSpan.FromSeconds(seconds).Ticks;
    }
}
