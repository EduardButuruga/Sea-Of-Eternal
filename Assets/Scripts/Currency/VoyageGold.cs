// Owned by one voyage. Only the earned total survives in the final report.
public sealed class VoyageGold
{
    public int Earned { get; private set; }
    public int Balance { get; private set; }
    private bool closed;

    public bool TryCredit(int amount)
    {
        if (closed || amount <= 0 || amount > int.MaxValue - Earned) return false;
        Earned += amount;
        Balance += amount;
        return true;
    }

    public bool TrySpend(int cost)
    {
        if (closed || cost <= 0 || cost > Balance) return false;
        Balance -= cost;
        return true;
    }

    // Reselling returns spent gold without inflating the voyage report.
    internal bool TryRefund(int amount)
    {
        if (closed || amount <= 0 || amount > Earned - Balance) return false;
        Balance += amount;
        return true;
    }

    public void Close()
    {
        closed = true;
        Balance = 0;
    }
}
