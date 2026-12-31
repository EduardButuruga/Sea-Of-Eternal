using NUnit.Framework;

public class WavePreparationTests
{
    [Test]
    public void OpeningDifficultyRampsToNormalAtWaveFive()
    {
        var previous = WaveManager.OpeningDifficulty(1);
        for (int wave = 2; wave <= 5; wave++)
        {
            var next = WaveManager.OpeningDifficulty(wave);
            Assert.Greater(next.healthCap, previous.healthCap);
            Assert.GreaterOrEqual(next.damageCap, previous.damageCap);
            Assert.Less(next.spawnDelay, previous.spawnDelay);
            previous = next;
        }
        for (int wave = 5; wave <= 30; wave++)
            Assert.AreEqual((float.PositiveInfinity, int.MaxValue, 0f), WaveManager.OpeningDifficulty(wave));
    }

    [TestCase(MerchantShip.Role.Merchant, .766f)]
    [TestCase(MerchantShip.Role.Supplies, .766f)]
    [TestCase(MerchantShip.Role.Hunters, .234f)]
    public void VisitorsSailFromRightToTheirBerths(MerchantShip.Role role, float berth)
    {
        var timer = new WavePreparation();
        timer.Begin(0);
        float previous = MerchantShip.ViewportPosition(role, timer).x;
        Assert.Greater(previous, 1f);
        for (int i = 0; i < 32; i++)
        {
            timer.Tick(WavePreparation.SailingTime / 32);
            var point = MerchantShip.ViewportPosition(role, timer);
            Assert.Less(point.x, previous);
            if (role == MerchantShip.Role.Hunters && UnityEngine.Mathf.Abs(point.x - .5f) < .1f)
                Assert.Greater(point.y, .6f);
            previous = point.x;
        }
        Assert.AreEqual(berth, previous, .001f);
    }

    [Test]
    public void StartsAutomaticallyAfterSixSecondsOfPlay()
    {
        var timer = new WavePreparation();
        Assert.False(timer.Active);
        timer.Begin(2);
        timer.Tick(5.75f);
        timer.Tick(0);
        Assert.True(timer.Active);
        Assert.AreEqual(.25f, timer.Remaining);
        timer.Tick(.5f);
        Assert.Zero(timer.Remaining);
        Assert.False(timer.Active);
        Assert.False(timer.TryStartNow());
    }

    [Test]
    public void ShoppingBlocksSkipAndResumesFromSameSecond()
    {
        var timer = new WavePreparation();
        timer.Begin(2);
        timer.Tick(2);
        timer.SetShopping(true);
        timer.Tick(60);
        Assert.False(timer.TryStartNow());
        Assert.AreEqual(4, timer.Remaining);
        timer.SetShopping(false);
        timer.Tick(1);
        Assert.AreEqual(3, timer.Remaining);
        Assert.True(timer.TryStartNow());
        Assert.False(timer.TryStartNow());
        Assert.False(timer.Active);
    }

    [Test]
    public void AbandoningTheVoyageClearsShoppingAndReward()
    {
        var timer = new WavePreparation();
        timer.Begin(2);
        timer.SetShopping(true);
        timer.Reset();
        timer.SetShopping(true);
        Assert.False(timer.Shopping);
        Assert.False(timer.Active);
        Assert.Zero(timer.Reward);
        timer.Begin(2);
        Assert.AreEqual(2, timer.Reward);
        Assert.AreEqual(WavePreparation.Duration, timer.Remaining);
    }
}
