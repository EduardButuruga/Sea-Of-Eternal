using NUnit.Framework;

public class VoyageSoulsTests
{
    [Test]
    public void SinkingKeepsEarnedSoulsAndTheNextRunStartsAtZero()
    {
        var wallet = new SoulWallet();
        wallet.TryCredit(73);
        var run = new VoyageSouls(wallet);
        for (int i = 0; i < 49; i++) run.RecordKill();
        Assert.Zero(run.Earned);
        run.RecordKill();
        run.CompleteWave(1);
        run.CompleteWave(1);
        run.Finish(false);
        run.RecordBossKill(5);
        run.CompleteWave(2);
        run.Finish(true);
        Assert.AreEqual(3, run.Earned);
        Assert.AreEqual(76, wallet.Balance);
        var next = new VoyageSouls(wallet);
        next.RecordKill();
        Assert.Zero(next.Earned);
    }

    [Test]
    public void BossCountsOnceTowardsKillsAndPaysBeforeWaveCompletion()
    {
        var run = new VoyageSouls(new SoulWallet());
        for (int i = 0; i < 49; i++) run.RecordKill();
        run.RecordBossKill(5);
        run.RecordBossKill(5);
        Assert.AreEqual(11, run.Earned);
        run.Finish(false);
        Assert.AreEqual(11, run.Earned);
    }

    [Test]
    public void FullVoyageCreditsEveryBossWaveAndVictoryOnce()
    {
        var wallet = new SoulWallet();
        var run = new VoyageSouls(wallet);
        for (int wave = 1; wave <= 30; wave++)
        {
            run.RecordBossKill(wave);
            run.CompleteWave(wave);
        }
        Assert.AreEqual(180, run.Earned);
        run.Finish(true);
        run.Finish(true);
        Assert.AreEqual(280, run.Earned);
        Assert.AreEqual(280, wallet.Balance);
    }

    [Test]
    public void ContractRequiresAnOrdinaryWaveAndPaysOnce()
    {
        var run = new VoyageSouls(new SoulWallet());
        Assert.False(run.TryCompleteContract(1, 4));
        Assert.False(run.TryCompleteContract(1, 26));
        Assert.False(run.TryCompleteContract(3, 10));
        Assert.True(run.TryCompleteContract(1, 5));
        run.CompleteWave(1);
        Assert.False(run.TryCompleteContract(1, 5));
        run.CompleteWave(2);
        Assert.True(run.TryCompleteContract(2, 25));
        run.CompleteWave(4);
        Assert.False(run.TryCompleteContract(5, 10));
        run.Finish(false);
        Assert.False(run.TryCompleteContract(4, 10));
        Assert.AreEqual(36, run.Earned);
    }

    [Test]
    public void ReportOnlyCountsSuccessfulCredits()
    {
        var wallet = new SoulWallet();
        wallet.TryCredit(int.MaxValue);
        var run = new VoyageSouls(wallet);
        run.CompleteWave(1);
        run.Finish(true);
        Assert.Zero(run.Earned);
        Assert.AreEqual(int.MaxValue, wallet.Balance);
    }
}
