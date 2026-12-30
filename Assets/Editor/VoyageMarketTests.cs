using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class VoyageMarketTests
{
    private PlayerStats stats;
    private WeaponUnlocks unlocks;

    [SetUp]
    public void Start()
    {
        stats = new GameObject("Test ship").AddComponent<PlayerStats>();
        stats.permanentStats = stats.gameObject.AddComponent<PlayerStatsPort>();
        unlocks = stats.gameObject.AddComponent<WeaponUnlocks>();
        stats.currentHealth = stats.maxHealth = 50;
        stats.BeginVoyage();
    }

    [TearDown]
    public void Stop() => Object.DestroyImmediate(stats.gameObject);

    [Test]
    public void CatalogHasFifteenItemsPerGroupAndEveryBonusResets()
    {
        var items = MerchantItem.Catalog;
        Assert.AreEqual(75, items.Select(i => i.Name).Distinct().Count());
        foreach (GearGroup group in System.Enum.GetValues(typeof(GearGroup)))
            Assert.AreEqual(15, items.Count(i => i.Group == group));
        foreach (var item in items)
        {
            Assert.True(item.CanApply(stats), item.Name);
            Assert.Positive(item.Price);
            item.Apply(stats);
            stats.CopyStatsFromPermanent();
            Assert.AreEqual(50, stats.maxHealth);
            Assert.AreEqual(1f, stats.DamageTakenMultiplier);
            Assert.AreEqual(1f, stats.dmgMultiplier);
            stats.BeginVoyage();
        }
    }

    [Test]
    public void SteelSilverAndGlassUseCurrentStats()
    {
        stats.currentHealth = 37;
        MerchantItem.Catalog.Single(i => i.Name == "Steel Heart").Apply(stats);
        Assert.AreEqual(60, stats.maxHealth);
        Assert.AreEqual(47, stats.currentHealth);
        MerchantItem.Catalog.Single(i => i.Name == "Silver Cannons").Apply(stats);
        Assert.AreEqual(1.2f, stats.dmgMultiplier, .001f);
        var glass = MerchantItem.Catalog.Single(i => i.Name == "Glass Ship");
        glass.Apply(stats);
        Assert.AreEqual(7.2f, stats.dmgMultiplier, .001f);
        Assert.AreEqual(6f, stats.DamageTakenMultiplier);
        Assert.False(glass.CanApply(stats));
        stats.RemoveBonus(stats.AddBonus(ShipStat.Armor, 1, BonusSource.Temporary));
        Assert.AreEqual(6f, stats.DamageTakenMultiplier);
    }

    [Test]
    public void RotationIsStableAndOnlyChargesOnce()
    {
        var market = new VoyageMarket();
        var gold = new VoyageGold();
        market.Prepare(2, false, stats, unlocks);
        var first = Enumerable.Range(0, 3).Select(market.Item).ToArray();
        Assert.AreEqual(3, first.Distinct().Count());
        Assert.AreEqual(GearGroup.Ship, first[0].Group);
        Assert.AreEqual(GearGroup.HandCannon, first[1].Group);
        Assert.True(first.All(i => i.Group == GearGroup.Ship || i.Group == GearGroup.HandCannon));
        Assert.False(market.TryBuy(0, stats, gold));
        gold.TryCredit(first[0].Price * 2);
        Assert.True(market.TryBuy(0, stats, gold));
        market.Prepare(2, false, stats, unlocks);
        Assert.False(market.TryBuy(0, stats, gold));
        Assert.AreEqual(first[0].Price, gold.Balance);
        CollectionAssert.AreEqual(first, Enumerable.Range(0, 3).Select(market.Item));
        market.Prepare(3, false, stats, unlocks);
        Assert.False(market.Sold(0));
        Assert.False(first.Intersect(Enumerable.Range(0, 3).Select(market.Item)).Any());
    }

    [Test]
    public void OneBountyPerOrdinaryWave()
    {
        var market = new VoyageMarket();
        market.Prepare(4, false, stats, unlocks);
        Assert.True(market.TryAccept(0));
        Assert.False(market.TryAccept(1));
        Assert.AreEqual(400, market.Contract.Count);
        market.Prepare(5, true, stats, unlocks);
        Assert.Null(market.Contract);
        Assert.False(market.TryAccept(0));
    }

    [TestCase(0, "Rechin/Enemy 3")]
    [TestCase(1, "Pirania/Enemy 2")]
    [TestCase(2, "Orca/Enemy 1")]
    public void MissingBountySlotsRecoverTheTargetFromLaterWaves(int slot, string path)
    {
        var target = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Enemies/{path}.prefab");
        Assert.IsNotNull(target);
        var manager = stats.gameObject.AddComponent<WaveManager>();
        manager.waves = new()
        {
            new() { enemyConfigs = new() },
            new() { enemyConfigs = new() { new() { enemyPrefab = target, count = 7 } } }
        };
        var serialized = new UnityEditor.SerializedObject(manager);
        serialized.FindProperty("bountyEnemies").arraySize = slot;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var market = new VoyageMarket();
        market.Prepare(2, false, stats, unlocks);
        Assert.True(market.TryAccept(slot));
        Assert.AreSame(target, manager.ResolveBountyEnemy(market.Contract));
        Assert.AreEqual(7, manager.waves[1].enemyConfigs[0].count);
    }

    [Test]
    public void MissingTargetsKeepTheShopOpenWithoutContracts()
    {
        var market = new VoyageMarket();
        market.Prepare(2, false, stats, unlocks, targetsAvailable: false);
        Assert.False(market.CanHunt);
        Assert.False(market.TryAccept(0));
        Assert.NotNull(market.Item(0));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void WaveWaitsUntilShipsSailAway(bool skip)
    {
        var window = new WavePreparation();
        window.Begin(2);
        window.Tick(2);
        if (skip) Assert.True(window.TryStartNow());
        else window.Tick(4);
        Assert.True(window.Departing);
        window.Tick(1.9f);
        Assert.True(window.Departing);
        window.Tick(.2f);
        Assert.False(window.Departing);
        Assert.False(window.Active);
    }
}
