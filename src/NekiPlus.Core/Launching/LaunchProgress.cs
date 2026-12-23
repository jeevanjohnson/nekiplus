namespace NekiPlus.Core.Launching;

public sealed class LaunchProgress
{
    public const float HighestBeforeOpen = 0.99f;

    // Measured on one PC on 2026-12-22. They only decide how the bar is shared between the steps.
    public static readonly TimeSpan CopyTime = TimeSpan.FromSeconds(17);
    public static readonly TimeSpan PatchTime = TimeSpan.FromSeconds(5);

    // The launch reports from a background thread while the window reads.
    private readonly object gate = new object();
    private readonly TimeProvider clock;
    private readonly TimeSpan openTime;
    private TimeSpan copyTime;
    private TimeSpan patchTime;
    private LaunchStep step = LaunchStep.Starting;
    private long stepStart;
    private float copiedPart;
    private bool open;

    public LaunchProgress(TimeSpan openTime, TimeProvider clock)
    {
        this.openTime = openTime;
        this.clock = clock;
    }

    public void Plan(bool copiesFiles, bool patchesNeki)
    {
        lock (gate)
        {
            copyTime = copiesFiles ? CopyTime : TimeSpan.Zero;
            patchTime = patchesNeki ? PatchTime : TimeSpan.Zero;
        }
    }

    public void Start(LaunchStep nextStep)
    {
        lock (gate)
        {
            step = nextStep;
            stepStart = clock.GetTimestamp();
        }
    }

    public void ReportCopied(float part)
    {
        lock (gate)
        {
            copiedPart = part;
        }
    }

    public void ReportOpen()
    {
        lock (gate)
        {
            open = true;
        }
    }

    public LaunchMoment Read()
    {
        lock (gate)
        {
            float amount = open ? 1f : Math.Min(HighestBeforeOpen, ExpectedAmount());
            return new LaunchMoment(step, amount);
        }
    }

    private float ExpectedAmount()
    {
        TimeSpan total = copyTime + patchTime + openTime;
        TimeSpan done = step switch
        {
            LaunchStep.CopyingFiles => copyTime * copiedPart,
            LaunchStep.PatchingNeki => copyTime + TimeInStep(patchTime),
            LaunchStep.OpeningNeki => copyTime + patchTime + TimeInStep(openTime),
            _ => TimeSpan.Zero,
        };
        return (float)(done / total);
    }

    private TimeSpan TimeInStep(TimeSpan expected)
    {
        TimeSpan elapsed = clock.GetElapsedTime(stepStart);
        return elapsed < expected ? elapsed : expected;
    }
}
