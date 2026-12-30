using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class LevelBonusesTests
{
    private PlayerStats stats;

    [SetUp]
    public void SetUp()
    {
        stats = new GameObject("Level bonuses").AddComponent<PlayerStats>();
        stats.permanentStats = stats.gameObject.AddComponent<PlayerStatsPort>();
        stats.maxHealth = 50;
        stats.currentHealth = 20;
        stats.BeginVoyage();
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(stats.gameObject);

    [Test]
    public void OneRewardCrossesMultipleThresholdsWithoutOpeningCards()
    {
        var xp = stats.gameObject.AddComponent<PlayerXp>();
        xp.playerStats = stats;
        xp.xpSlider = new GameObject("XP", typeof(RectTransform)).AddComponent<Slider>();
        xp.xpSlider.transform.SetParent(stats.transform);
        xp.levelText = new GameObject("Level", typeof(RectTransform)).AddComponent<Text>();
        xp.levelText.transform.SetParent(stats.transform);
        xp.AddXP(599);
        Assert.AreEqual(1, xp.currentLevel);
        xp.AddXP(800);
        Assert.AreEqual(3, xp.currentLevel);
        Assert.AreEqual(38, xp.currentXP);
        Assert.AreEqual(944, xp.xpToNextLevel);
        Assert.AreEqual(52, stats.maxHealth);
        Assert.AreEqual(26, stats.currentHealth);
        Assert.AreEqual(10.6f, stats.damage, .001f);
        Assert.AreEqual(1.02f, stats.attackSpeed, .001f);
        Assert.AreEqual(10f / 1.02f, stats.barrelCooldown, .001f);
    }

    [TestCase(ShipStat.HandCannonDamage, 11.7f, 11.2f, 56f)]
    [TestCase(ShipStat.DoubleCannonDamage, 11.2f, 11.7f, 56f)]
    [TestCase(ShipStat.BarrelDamage, 11.2f, 11.2f, 58.5f)]
    public void MilestoneOnlyBoostsThePrimaryWeapon(ShipStat primary, float hand, float side, float barrel)
    {
        stats.currentHealth = 50;
        for (int level = 2; level <= 5; level++) LevelBonuses.Apply(stats, level, primary);
        Assert.AreEqual(hand, stats.HandCannonDamage, .001f);
        Assert.AreEqual(side, stats.damage, .001f);
        Assert.AreEqual(barrel, stats.BarrelDamage, .001f);
        Assert.AreEqual(54, stats.currentHealth);
        Assert.AreEqual(10, stats.PermanentValues.damage);
        stats.CopyStatsFromPermanent();
        Assert.AreEqual(50, stats.maxHealth);
        Assert.AreEqual(10, stats.HandCannonDamage);
        Assert.AreEqual(50, stats.BarrelDamage);
    }

    [Test]
    public void SummaryCombinesLevelsAndReportsOnlyActualHealing()
    {
        stats.currentHealth = 49;
        var gain = new LevelBonuses.Summary();
        LevelBonuses.Apply(stats, 2, null, ref gain);
        Assert.AreEqual(2, gain.Restored);
        Assert.IsNull(gain.Weapon);
        for (int level = 3; level <= 5; level++)
            LevelBonuses.Apply(stats, level, ShipStat.HandCannonDamage, ref gain);
        Assert.AreEqual(4, gain.Levels);
        Assert.AreEqual(4, gain.ExtraHealth);
        Assert.AreEqual(5, gain.Restored);
        Assert.AreEqual(ShipStat.HandCannonDamage, gain.Weapon);
        Assert.AreEqual(5, gain.PrimaryDamage);
    }
}
