using NUnit.Framework;
using UnityEngine;

public class PlayerStatsTests
{
    private PlayerStats stats;

    [SetUp]
    public void SetUp()
    {
        stats = new GameObject("Stats").AddComponent<PlayerStats>();
        stats.permanentStats = stats.gameObject.AddComponent<PlayerStatsPort>();
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(stats.gameObject);

    [Test]
    public void PortValuesSurviveTwoDeparturesAndRepeatedClicks()
    {
        var fields = typeof(ShipStats).GetFields(System.Reflection.BindingFlags.Instance |
                                                System.Reflection.BindingFlags.Public);
        Assert.AreEqual(37, fields.Length); // 26 ship fields plus 11 musketeer values.
        int value = 10;
        foreach (var field in fields) field.SetValue(stats, ++value);
        stats.BeginVoyage();
        foreach (var field in fields) field.SetValue(stats, 0);
        stats.BeginVoyage();
        stats.CopyStatsFromPermanent();
        value = 10;
        foreach (var field in fields) Assert.AreEqual(++value, field.GetValue(stats), field.Name);

        stats.armor += 5;
        float purchased = stats.armor;
        stats.BeginVoyage();
        stats.IncreaseArmor(4);
        Assert.AreEqual(purchased, stats.PermanentValues.armor);
        stats.CopyStatsFromPermanent();
        Assert.AreEqual(purchased, stats.armor);
        Assert.AreSame(stats, stats.PermanentValues);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void RemovalReplaysCappedBonusesInOrder(bool equipmentFirst)
    {
        stats.BeginVoyage();
        stats.IncreaseArmor(3);
        var gear = stats.AddBonus(ShipStat.BarrelCooldown, -8, BonusSource.Equipment);
        var potion = stats.AddBonus(ShipStat.BarrelCooldown, -5, BonusSource.Temporary);
        Assert.AreEqual(0.5f, stats.barrelCooldown);
        stats.RemoveBonus(equipmentFirst ? gear : potion);
        Assert.AreEqual(equipmentFirst ? 5f : 2f, stats.barrelCooldown);
        stats.RemoveBonus(equipmentFirst ? potion : gear);
        Assert.AreEqual(10f, stats.barrelCooldown);
        Assert.AreEqual(3f, stats.armor);
        stats.CopyStatsFromPermanent();
        Assert.AreEqual(0f, stats.armor);
    }

    [Test]
    public void ExpiringEffectsPreserveCombatDamageAndOtherSources()
    {
        stats.currentHealth = stats.maxHealth = 50;
        stats.BeginVoyage();
        stats.IncreaseMaxHealth(10);
        stats.AddBonus(ShipStat.MaxHealth, 20, BonusSource.Temporary);
        stats.AddBonus(ShipStat.Armor, 7, BonusSource.Temporary);
        stats.AddBonus(ShipStat.Armor, 2, BonusSource.Equipment);
        stats.currentHealth -= 12;
        stats.RemoveBonuses(BonusSource.Temporary);
        Assert.AreEqual(60, stats.maxHealth);
        Assert.AreEqual(48, stats.currentHealth);
        Assert.AreEqual(2, stats.armor);
        stats.currentHealth = 0;
        stats.RemoveBonuses(BonusSource.Equipment);
        Assert.Zero(stats.currentHealth);
    }

    [Test]
    public void CardLimitsMatchOriginalValues()
    {
        stats.BeginVoyage();
        stats.IncreaseMaxHealth(-40);
        stats.IncreaseMoveSpeed(-40);
        stats.IncreaseHandCannonCriticalStrikeChance(2);
        stats.IncreaseDoubleCannonCriticalStrikeChance(2);
        Assert.AreEqual(1, stats.maxHealth);
        Assert.AreEqual(1, stats.currentHealth);
        Assert.AreEqual(3, stats.moveSpeed);
        Assert.AreEqual(1, stats.HandCannonCriticalStrikeChance);
        Assert.AreEqual(1, stats.criticalStrikeChance);
    }
}
