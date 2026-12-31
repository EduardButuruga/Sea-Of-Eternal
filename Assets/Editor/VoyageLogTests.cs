using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class VoyageLogTests
{
    [Test]
    public void DpsUsesOnlyTheLastFiveGameSecondsAndKeepsReportTotals()
    {
        var log = new WaveManager.VoyageTotals(new SoulWallet()).Log;
        log.RecordDamage(WeaponKind.HandCannon, 50, 1);
        log.RecordDamage(WeaponKind.Harpoon, 75, 4);
        Assert.AreEqual(25, log.Dps(5));
        Assert.AreEqual(25, log.Dps(5));
        Assert.AreEqual(15, log.Dps(6));
        Assert.AreEqual(0, log.Dps(9));
        Assert.AreEqual(125, log.Damage.Sum());
    }

    [Test]
    public void MapCountsPendingBossAndBountyButSkipsTreasures()
    {
        var unit = new GameObject("Enemy");
        var treasure = new GameObject("Loot") { tag = "Treasure" };
        try
        {
            var plan = new WaveManager.WaveConfig
            {
                bossPrefab = unit,
                enemyConfigs = new()
                {
                    new() { enemyPrefab = treasure, count = 9 },
                    new() { enemyPrefab = unit, count = 400, bounty = true }
                }
            };
            Assert.AreEqual(401, WaveManager.CountPlannedEnemies(plan));
            Assert.AreEqual(Vector2.zero, VoyageMap.Project(Vector2.zero));
            var far = VoyageMap.Project(new Vector2(100, -100));
            Assert.Less(far.magnitude, 130);
            Assert.AreEqual(-far.y, far.x);
        }
        finally
        {
            Object.DestroyImmediate(unit);
            Object.DestroyImmediate(treasure);
        }
    }

    private static bool Combat(WeaponEvolution state, Ammo flags, int index)
    {
        var h = new CannonBuild(state, flags);
        var d = new BroadsideBuild(state, flags);
        var b = new BarrelBuild(state, flags);
        var a = new HarpoonBuild(state, flags);
        var m = new MusketeerBuild(state, flags);
        bool[] active = state.Primary switch
        {
            WeaponKind.HandCannon => new[] { h.BlastWave, h.Minigun, h.RailShot, h.Wildfire, h.FragmentationCombo,
                h.Vortex, h.Aftershock, h.Eruption, h.PowderTrail, h.FirestormShards },
            WeaponKind.DoubleCannon => new[] { d.IronWall, d.CrossPattern, d.Brittle, d.Echo(3), d.LongWatch,
                d.ColdSnap, d.Heavy(2), d.Spiral(2), d.PolarTide, d.Cyclone },
            WeaponKind.Barrels => new[] { b.Tripwire, b.OilSlick, b.Sticky, b.Mines == 4, b.Flashover,
                b.Breach, b.FinalFuse, b.Molten, b.RedPlague, b.Ring },
            WeaponKind.Harpoon => new[] { a.Boarding, a.LiveWire, a.Tangle, a.Sweep, a.LongArc,
                a.Rebound, a.LifeLine, a.StormEye, a.DeepGrip, a.Net },
            _ => new[] { m.FirstBlood, m.Cover, m.Haunted, m.Spotter, m.SecondRank,
                m.Pierce, m.Order, m.Thunder, m.Broadside, m.Watch }
        };
        return active[index];
    }

    [Test]
    public void FocusedVisitHonorsReservationsAndDoesNotRequireRerolls()
    {
        var ship = new GameObject("Focused visit");
        try
        {
            var stats = ship.AddComponent<PlayerStats>();
            stats.permanentStats = ship.AddComponent<PlayerStatsPort>();
            stats.BeginVoyage();
            var unlocks = ship.AddComponent<WeaponUnlocks>();
            var run = new WaveManager.VoyageTotals(new SoulWallet());
            var market = run.Market;
            Assert.True(run.Evolution.TryChoose(WeaponKind.HandCannon, 5, 0));
            market.Prepare(11, false, stats, unlocks);
            var held = market.Item(1);
            Assert.True(market.TryReserve(1));
            market.Prepare(12, false, stats, unlocks);
            Assert.AreSame(held, market.Item(1));
            Assert.True(Enumerable.Range(0, 3).Any(i => market.Item(i).Modifier == Ammo.Gunpowder));
            run.Gold.TryCredit(45);
            for (int i = 0; i < 3; i++) Assert.True(market.TryReroll(stats, unlocks, run.Gold));
            Assert.AreEqual(35, market.RerollCost);
            market.Prepare(28, false, stats, unlocks);
            Assert.AreEqual(Ammo.Gunpowder, market.Item(1).Modifier);
            Assert.AreEqual(10, market.RerollCost);
        }
        finally { Object.DestroyImmediate(ship); }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EveryRecipeMatchesCombatInBothOrdersAndSurvivesResale(bool itemsFirst)
    {
        var ship = new GameObject("Voyage log test");
        try
        {
            var stats = ship.AddComponent<PlayerStats>();
            stats.permanentStats = ship.AddComponent<PlayerStatsPort>();
            var unlocks = ship.AddComponent<WeaponUnlocks>();
            foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind)))
            for (int i = 0; i < 10; i++)
            {
                stats.BeginVoyage();
                var run = new WaveManager.VoyageTotals(new SoulWallet());
                var recipe = ComboTestSelection.For(kind, i);
                var parts = MerchantItem.Catalog.Where(item => (recipe.Items & item.Modifier) != 0).ToArray();
                Assert.AreEqual(i == 9 ? 2 : 1, parts.Length, recipe.Id);
                if (itemsFirst) System.Array.Reverse(parts);
                var state = run.Evolution;
                var market = run.Market;
                var stock = (MerchantItem[])typeof(VoyageMarket).GetField("stock",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(market);
                int wave = 2;
                void Buy(MerchantItem item)
                {
                    market.Prepare(wave++, false, stats, unlocks);
                    stock[0] = item;
                    run.Gold.TryCredit(item.Price);
                    Assert.True(market.TryBuy(0, stats, run.Gold), recipe.Id);
                }
                void Choose()
                {
                    for (int tier = 0; tier <= recipe.Slot / 3; tier++)
                        Assert.True(state.TryChoose(kind, 5 + tier * 10, recipe.Slot / 3 == tier ? recipe.Slot % 3 : 0));
                }
                void Check(bool expected)
                {
                    Assert.AreEqual(expected, run.Log.Active(i, market.Ammunition), recipe.Id);
                    Assert.AreEqual(expected, Combat(state, market.Ammunition, i), recipe.Id);
                }
                if (!itemsFirst) Choose();
                foreach (var part in parts)
                {
                    Check(false);
                    if (!itemsFirst && i < 9)
                        StringAssert.Contains(recipe.Name, run.Log.Preview(market.Ammunition | part.Modifier));
                    Buy(part);
                }
                if (itemsFirst) { Check(false); Choose(); }
                Check(true);
                if (i == 9) Assert.AreEqual(recipe.Name, run.Log.Secret);
                foreach (var part in parts)
                {
                    int slot = Enumerable.Range(0, market.OwnedCount).First(n => market.Owned(n) == part);
                    if (i < 9) StringAssert.Contains(recipe.Name, run.Log.Preview(market.Without(slot)));
                    Assert.True(market.TrySell(slot, stats, run.Gold));
                    Check(false);
                    Assert.True(run.Log.Discovered().Any(r => r.Id == recipe.Id));
                    Buy(part);
                    Check(true);
                }
                Assert.AreEqual(1, run.Log.Discovered().Count(r => r.Id == recipe.Id));
                stats.CopyStatsFromPermanent();
            }
        }
        finally { Object.DestroyImmediate(ship); }
    }

    [Test]
    public void AllPathsReachExactlyOneLegendaryWithoutItems()
    {
        foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind)))
        for (int path = 0; path < 27; path++)
        {
            var run = new WaveManager.VoyageTotals(new SoulWallet());
            var state = run.Evolution;
            Assert.True(state.TryChoose(kind, 5, path % 3));
            Assert.True(state.TryChoose(kind, 15, path / 3 % 3));
            Assert.True(state.TryChoose(kind, 25, path / 9));
            foreach (WeaponKind other in System.Enum.GetValues(typeof(WeaponKind)))
                Assert.False(state.TryChoose(other, 25, 0));
            Assert.AreEqual("Legendary", run.Log.Tier);
            Assert.AreEqual(3, run.Log.Choices.Split('/').Length);
            Assert.IsEmpty(run.Log.Discovered());
            Assert.Null(run.Log.Secret);
        }
    }
}
