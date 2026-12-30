using NUnit.Framework;

public class VoyageGoldTests
{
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
