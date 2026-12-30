using NUnit.Framework;

public class SoulWalletTests
{
    [Test]
    public void LegacySaveKeepsCoinsWithoutConvertingThem()
    {
        var data = UnityEngine.JsonUtility.FromJson<GameData>("{\"Coins\":900}");
        Assert.AreEqual(900, data.Coins);
        Assert.Zero(data.Souls);
        data.Souls = 37;
        var restored = UnityEngine.JsonUtility.FromJson<GameData>(UnityEngine.JsonUtility.ToJson(data));
        Assert.AreEqual(900, restored.Coins);
        Assert.AreEqual(37, restored.Souls);
    }

    [Test]
    public void StartsEmptyAndSpendsOnlyAvailableSouls()
    {
        var wallet = new SoulWallet();
        Assert.Zero(wallet.Balance);
        Assert.IsTrue(wallet.TryCredit(12));
        Assert.IsFalse(wallet.TrySpend(13));
        Assert.AreEqual(12, wallet.Balance);
        Assert.IsTrue(wallet.TrySpend(7));
        Assert.AreEqual(5, wallet.Balance);
        Assert.IsTrue(wallet.TrySpend(5));
        Assert.Zero(wallet.Balance);
    }

    [Test]
    public void InvalidTransactionsDoNotChangeBalance()
    {
        var wallet = new SoulWallet();
        Assert.IsTrue(wallet.TryCredit(1));
        Assert.IsFalse(wallet.TryCredit(int.MaxValue));
        Assert.IsFalse(wallet.TryCredit(-1));
        Assert.IsFalse(wallet.TryCredit(0));
        Assert.IsFalse(wallet.TrySpend(int.MinValue));
        Assert.IsFalse(wallet.TrySpend(0));
        Assert.AreEqual(1, wallet.Balance);
    }
}
