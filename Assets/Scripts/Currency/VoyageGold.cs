// Owned by one voyage. Only the earned total survives in the final report.
public sealed class VoyageGold
{
    public int Earned { get; private set; }
    public int Balance { get; private set; }
    private bool closed;
    private readonly int startingGold;

    public VoyageGold(int startingGold = 0)
    {
        if (startingGold < 0) throw new System.ArgumentOutOfRangeException(nameof(startingGold));
        this.startingGold = startingGold;
        Balance = startingGold;
    }

    public bool TryCredit(int amount)
    {
        if (closed || amount <= 0 || amount > int.MaxValue - startingGold - Earned) return false;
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
        if (closed || amount <= 0 || amount > startingGold + Earned - Balance) return false;
        Balance += amount;
        return true;
    }

    public void Close()
    {
        closed = true;
        Balance = 0;
    }
}
