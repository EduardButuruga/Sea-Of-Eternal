using NUnit.Framework;

public class SoulWalletTests
{
    [TestCase(0, 0, 0)]
    [TestCase(1, 0, 1)]
    [TestCase(10, 0, 1)]
    [TestCase(11, 0, 2)]
    [TestCase(1000, 0, 100)]
    [TestCase(900, 37, 127)]
    [TestCase(-1, 37, 37)]
    [TestCase(20, -1, 2)]
    [TestCase(int.MaxValue, 0, 214748365)]
    [TestCase(int.MaxValue, int.MaxValue, int.MaxValue)]
    public void LegacyBalanceConvertsOnlyOnce(int coins, int souls, int expected)
    {
        var data = new GameData { Coins = coins, Souls = souls };
        data.MigrateBalance();
        Assert.Zero(data.Coins);
        Assert.AreEqual(expected, data.Souls);
        Assert.AreEqual(GameData.CurrentEconomyVersion, data.economyVersion);

        var restored = UnityEngine.JsonUtility.FromJson<GameData>(UnityEngine.JsonUtility.ToJson(data));
        restored.Coins = coins; // Even a stale field cannot grant another payout.
        restored.MigrateBalance();
        Assert.AreEqual(expected, restored.Souls);
    }

    [Test]
    public void MissingVersionAndSoulsAreLegacyEvenWithNewPrices()
    {
        const string original = @"{""Coins"":900,""usesSoulPrices"":true,""maxHealthPrice"":15,""unlockedWeapons"":[""Harpoon""]}";
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var data = UnityEngine.JsonUtility.FromJson<GameData>(original);
            data.MigrateBalance();
            data.PrepareSoulPrices();
            Assert.AreEqual(90, data.Souls);
            Assert.AreEqual(15, data.maxHealthPrice);
            CollectionAssert.AreEqual(new[] { "Harpoon" }, data.unlockedWeapons);
        }
    }

    [Test]
    public void LoadingAfterSpendingDoesNotRefundSouls()
    {
        var data = new GameData { Coins = 1000, Souls = 27 };
        data.MigrateBalance();
        data.Souls -= 8;
        var restored = UnityEngine.JsonUtility.FromJson<GameData>(UnityEngine.JsonUtility.ToJson(data));
        restored.MigrateBalance();
        Assert.AreEqual(119, restored.Souls);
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
