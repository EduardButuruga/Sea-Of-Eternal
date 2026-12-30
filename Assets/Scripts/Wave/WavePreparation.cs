public sealed class WavePreparation
{
    public const float Duration = 6f;
    public const float SailingTime = 2f;
    public float Elapsed { get; private set; }
    public float Departure { get; private set; }
    public bool Departing => !Active && Elapsed > 0 && Departure < SailingTime;
    public float Remaining { get; private set; }
    public bool Active => Remaining > 0;
    public bool Shopping { get; private set; }
    public int Reward { get; private set; }

    public void Begin(int souls)
    {
        Elapsed = Departure = 0;
        Remaining = Duration;
        Shopping = false;
        Reward = souls;
    }

    public void SetShopping(bool open)
    {
        Shopping = Active && open;
    }

    public void Tick(float elapsed)
    {
        if (Shopping || elapsed <= 0) return;
        if (Active)
        {
            Elapsed += System.Math.Min(Remaining, elapsed);
            Remaining = System.Math.Max(0, Remaining - elapsed);
        }
        else if (Departing)
            Departure = System.Math.Min(SailingTime, Departure + elapsed);
    }

    public bool TryStartNow()
    {
        if (!Active || Shopping) return false;
        Remaining = 0;
        return true;
    }

    public void Reset()
    {
        Elapsed = Departure = 0;
        Remaining = 0;
        Shopping = false;
        Reward = 0;
    }
}
