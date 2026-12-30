using NUnit.Framework;

public class VoyageGoldTests
{
    [TestCase(-500, .75f)]
    [TestCase(-150, .75f)]
    [TestCase(0, 1f)]
    [TestCase(250, 1.3125f)]
    [TestCase(1000, 1.5f)]
    [TestCase(2000, 1.5f)]
    public void EnemyGoldScalesWithoutRoundingBias(int luck, float multiplier)
    {
        Assert.AreEqual(multiplier, VoyageLuck.GoldMultiplier(luck), .00001f);
        Assert.Zero(VoyageLuck.GoldDrop(0, luck, 0));
        foreach (int amount in new[] { 1, 2, 3, 4, 8, 15, 50, 125, 150 })
        {
            int total = 0;
            for (int i = 0; i < 1000; i++)
                total += VoyageLuck.GoldDrop(amount, luck, (i + .5f) / 1000f);
            Assert.AreEqual(System.Math.Max(1f, amount * multiplier), total / 1000f, .001f);
        }
    }

    [Test]
    public void SpendingDoesNotReduceReportedEarnings()
    {
        var gold = new VoyageGold();
        Assert.Zero(gold.Balance);
        Assert.True(gold.TryCredit(12));
        Assert.True(gold.TrySpend(7));
        Assert.False(gold.TrySpend(6));
        Assert.AreEqual(5, gold.Balance);
        Assert.True(gold.TrySpend(5));
        Assert.Zero(gold.Balance);
        Assert.AreEqual(12, gold.Earned);
    }

    [Test]
    public void ClosedVoyageCannotReceiveLatePickupsOrFundAnotherVoyage()
    {
        var first = new VoyageGold();
        first.TryCredit(12);
        first.Close();
        first.Close();
        var second = new VoyageGold();
        Assert.False(first.TryCredit(1));
        Assert.False(first.TrySpend(1));
        Assert.AreEqual(12, first.Earned);
        Assert.Zero(first.Balance);
        Assert.Zero(second.Earned);
        Assert.Zero(second.Balance);
        Assert.True(second.TryCredit(1));
    }

    [Test]
    public void InvalidTransactionsCannotOverflowTheReport()
    {
        var gold = new VoyageGold();
        Assert.False(gold.TryCredit(-1));
        Assert.False(gold.TryCredit(0));
        Assert.True(gold.TryCredit(int.MaxValue));
        Assert.False(gold.TrySpend(int.MinValue));
        Assert.False(gold.TrySpend(0));
        Assert.True(gold.TrySpend(1));
        Assert.False(gold.TryCredit(1));
        Assert.AreEqual(int.MaxValue, gold.Earned);
        Assert.AreEqual(int.MaxValue - 1, gold.Balance);
    }
}
