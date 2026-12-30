public sealed class VoyageSouls
{
    private readonly SoulWallet wallet;
    private int kills, lastWave, lastBoss, lastContract;
    private bool closed;

    public int Kills => kills;
    public int Earned { get; private set; }

    public VoyageSouls(SoulWallet wallet)
    {
        this.wallet = wallet;
    }

    public void RecordKill()
    {
        if (closed) return;
        if (++kills % 50 == 0) Credit(1);
    }

    public void RecordBossKill(int wave)
    {
        if (closed || wave <= lastBoss || wave <= lastWave || wave % 5 != 0) return;
        lastBoss = wave;
        RecordKill();
        Credit(System.Math.Min(30, 10 + 4 * (wave / 5 - 1)));
    }

    public void CompleteWave(int wave)
    {
        if (closed || wave <= lastWave) return;
        lastWave = wave;
        Credit(2);
    }

    // One scroll per ordinary wave. The contract system supplies the agreed payout.
    public bool TryCompleteContract(int wave, int reward)
    {
        if (closed || wave <= lastContract || wave % 5 == 0 || reward < 5 || reward > 25)
            return false;
        if (wave != lastWave && wave != lastWave + 1) return false;
        if (!Credit(reward)) return false;
        lastContract = wave;
        return true;
    }

    public void Finish(bool victory)
    {
        if (closed) return;
        if (victory) Credit(100);
        closed = true;
    }

    private bool Credit(int amount)
    {
        if (!wallet.TryCredit(amount)) return false;
        Earned += amount;
        return true;
    }
}
