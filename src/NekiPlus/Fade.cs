using System.Diagnostics;

namespace NekiPlus;

public sealed class Fade : IDisposable
{
    public const int HoverMs = 300;
    public const int EnterMs = 600;

    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 };
    private readonly Stopwatch clock = new Stopwatch();
    private readonly int durationMs;
    private float from;
    private float to;

    public Fade(int durationMs)
    {
        this.durationMs = durationMs;
        timer.Tick += (_, _) => Step();
    }

    public event Action? Changed;

    public float Amount { get; private set; }

    public void To(float target)
    {
        from = Amount;
        to = target;
        clock.Restart();
        timer.Start();
    }

    public void Dispose()
    {
        timer.Dispose();
    }

    private void Step()
    {
        float progress = Math.Min(1f, clock.ElapsedMilliseconds / (float)durationMs);
        Amount = from + (to - from) * EaseOut(progress);
        Changed?.Invoke();
        if (progress >= 1f)
        {
            timer.Stop();
        }
    }

    private static float EaseOut(float progress)
    {
        return 1f - MathF.Pow(1f - progress, 3f);
    }
}
