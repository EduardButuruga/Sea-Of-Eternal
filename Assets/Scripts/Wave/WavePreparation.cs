public sealed class WavePreparation
{
    public const float Duration = 6f;
    public float Remaining { get; private set; }
    public bool Active => Remaining > 0;
    public bool Shopping { get; private set; }
    public int Reward { get; private set; }

    public void Begin(int souls)
    {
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
        if (Active && !Shopping && elapsed > 0)
            Remaining = System.Math.Max(0, Remaining - elapsed);
    }

    public bool TryStartNow()
    {
        if (!Active || Shopping) return false;
        Remaining = 0;
        return true;
    }

    public void Reset()
    {
        Remaining = 0;
        Shopping = false;
        Reward = 0;
    }
}
