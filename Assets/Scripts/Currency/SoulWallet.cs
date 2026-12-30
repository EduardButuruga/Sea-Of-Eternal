public sealed class SoulWallet
{
    public int Balance { get; private set; }

    public bool TryCredit(int amount)
    {
        if (amount <= 0 || amount > int.MaxValue - Balance) return false;
        Balance += amount;
        return true;
    }

    public bool TrySpend(int cost)
    {
        if (cost <= 0 || cost > Balance) return false;
        Balance -= cost;
        return true;
    }

    // Loading replaces the balance, even when the previous profile had more Souls.
    internal void Restore(int savedBalance)
    {
        Balance = System.Math.Max(0, savedBalance);
    }
}
