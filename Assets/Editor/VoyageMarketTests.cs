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
    public void RelicsAreDistinctAndAwardedOncePerMilestone()
    {
        var relics = new VoyageRelics();
        Assert.IsEmpty(relics.Offer(5));
        Assert.False(relics.TryChoose(11, 0, stats));
        var first = relics.Offer(10);
        CollectionAssert.AreEqual(first, relics.Offer(10));
        Assert.AreEqual(3, first.Count);
        Assert.False(relics.TryChoose(10, -1, stats));
        Assert.False(relics.TryChoose(10, 3, stats));
        Assert.True(relics.TryChoose(10, 1, stats));
        Assert.IsEmpty(relics.Offer(10));
        Assert.False(relics.TryChoose(10, 0, stats));
        var second = relics.Offer(20);
        Assert.AreEqual(6, first.Concat(second).Select(r => r.Name).Distinct().Count());
        Assert.True(relics.TryChoose(20, 2, stats));
        CollectionAssert.AreEqual(new[] {first[1], second[2]}, relics.Owned);
        Assert.False(relics.TryChoose(20, 2, stats));
        Assert.False(relics.TryChoose(30, 0, stats));
        stats.CopyStatsFromPermanent();
        Assert.AreEqual(stats.permanentStats.luck, stats.luck);
        Assert.AreEqual(stats.permanentStats.lifeRegen, stats.lifeRegen);
        Assert.AreEqual(stats.permanentStats.dmgMultiplier, stats.dmgMultiplier);
        Assert.AreEqual(stats.permanentStats.armor, stats.armor);
        Assert.AreEqual(stats.permanentStats.xpMultiplier, stats.xpMultiplier);
        Assert.AreEqual(stats.permanentStats.pickupRadius, stats.pickupRadius);
        Assert.False(new VoyageRelics().TryChoose(10, 1, stats));
    }

    [Test]
    public void FittingSwapsOnlyItsBonusAndTracksSalesAcrossSlots()
    {
        var market = new VoyageMarket();
        var gold = new VoyageGold();
        gold.TryCredit(2000);
        var stock = (MerchantItem[])typeof(VoyageMarket).GetField("stock",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(market);
        int wave = 2;
        foreach (int id in new[] {1, 14, 5, 6, 76})
        {
            market.Prepare(wave++, false, stats, unlocks);
            stock[0] = MerchantItem.Catalog[id - 1];
            Assert.True(market.TryBuy(0, stats, gold));
        }
        int hp = stats.maxHealth;
        float armor = stats.armor, regen = stats.lifeRegen, damage = stats.dmgMultiplier;
        Assert.False(market.TryEquip(5, stats));
        for (int i = 0; i < 4; i++)
        {
            Assert.True(market.TryEquip(0, stats));
            Assert.False(market.TryEquip(0, stats));
            Assert.AreEqual(armor + 1, stats.armor);
            Assert.AreEqual(regen, stats.lifeRegen);
            Assert.True(market.TryEquip(1, stats));
            Assert.AreEqual(armor, stats.armor);
            Assert.AreEqual(regen + 1, stats.lifeRegen);
            Assert.AreEqual(hp, stats.maxHealth);
        }
        for (int i = 2; i < 5; i++) Assert.True(market.TryEquip(i, stats));
        Assert.AreEqual(4, MerchantItem.Catalog.Select(item => item.Slot).Distinct().Count());
        Assert.True(market.TrySell(0, stats, gold));
        Assert.AreEqual(0, market.EquippedIndex(GearSlot.Hull));
        Assert.AreEqual(3, market.EquippedIndex(GearSlot.Ammunition));
        Assert.AreEqual(Ammo.LongRifle, market.Ammunition);
        Assert.True(market.TrySell(0, stats, gold));
        Assert.AreEqual(-1, market.EquippedIndex(GearSlot.Hull));
        Assert.AreEqual(regen, stats.lifeRegen);
        Assert.True(market.TrySell(2, stats, gold));
        Assert.AreEqual(Ammo.None, market.Ammunition);
        Assert.AreEqual(damage, stats.dmgMultiplier, .001f);
    }

    [Test]
    public void AllCannonPathsGainAndLoseOnlyTheirCompatibleCombos()
    {
        var all = MerchantItem.Catalog.Aggregate(Ammo.None, (flags, item) => flags | item.Modifier);
        for (int path = 0; path < 27; path++)
        {
            var state = new WeaponEvolution();
            int branch = path % 3, specialization = path / 3 % 3, legendary = path / 9;
            Assert.True(state.TryChoose(WeaponKind.HandCannon, 5, branch));
            Assert.True(state.TryChoose(WeaponKind.HandCannon, 15, specialization));
            Assert.True(state.TryChoose(WeaponKind.HandCannon, 25, legendary));
            var build = new CannonBuild(state, all);
            Assert.AreEqual(branch == 0, build.BlastWave);
            Assert.AreEqual(branch == 1, build.Minigun);
            Assert.AreEqual(branch == 1 ? .8f : 1f, new CannonBuild(state, Ammo.None).Interval(1));
            Assert.AreEqual(1f, build.PierceMultiplier(0));
            Assert.AreEqual(branch == 2 ? 1.2f : 1f, build.PierceMultiplier(2));
            Assert.AreEqual(branch == 2 ? 1.4f : 1f, build.PierceMultiplier(9));
            Assert.AreEqual(branch == 0 || legendary == 2, build.BleedsOnHit);
            Assert.False(new CannonBuild(state, Ammo.None).BleedsOnHit);
            Assert.AreEqual(branch == 1 ? 10 : branch == 2 ? 25 : 20, build.Damage(20));
            Assert.AreEqual(branch == 1 ? 1f / 3.5f : 1f, build.Interval(1));
            Assert.AreEqual(branch == 1 ? .5f : 1f, build.ProjectileScale);
            Assert.AreEqual(specialization == 1 ? .3f : .45f, build.ShardMultiplier);
            Assert.AreEqual(branch == 2, build.RailShot);
            Assert.AreEqual(branch == 2 ? 25 : 10, build.PrimarySpeed(10));
            Assert.AreEqual(branch != 2, build.StopsAfter(400, 1));
            if (branch == 2)
            {
                var piercing = new CannonBuild(state, Ammo.None);
                Assert.False(piercing.StopsAfter(6, 4));
                Assert.True(piercing.StopsAfter(7, 4));
                Assert.False(piercing.StopsAfter(10, 8));
                Assert.True(piercing.StopsAfter(11, 8));
                Assert.AreEqual(10, piercing.PrimarySpeed(10));
            }
            Assert.AreEqual(specialization == 0, build.Wildfire);
            Assert.AreEqual(specialization == 1, build.FragmentationCombo);
            Assert.AreEqual(specialization == 2, build.Vortex);
            Assert.AreEqual(legendary == 0, build.Aftershock);
            Assert.AreEqual(legendary == 1, build.Eruption);
            Assert.AreEqual(legendary == 1 ? .19f : .22f, build.LavaTickMultiplier);
            Assert.AreEqual(.22f, new CannonBuild(state, Ammo.None).LavaTickMultiplier);
            Assert.AreEqual(legendary == 2, build.PowderTrail);
            Assert.AreEqual(specialization == 1, build.FirestormShards);
            var bare = new CannonBuild(state, Ammo.None);
            Assert.False(bare.BlastWave || bare.Minigun || bare.RailShot || bare.Wildfire ||
                bare.FragmentationCombo || bare.Vortex || bare.Aftershock || bare.Eruption || bare.PowderTrail || bare.FirestormShards);
            Assert.AreEqual(specialization == 1 ? 4 : 0, bare.Shards);
            Assert.AreEqual(specialization == 1 ? 5 : 0, build.Shards);
        }
    }

    [Test]
    public void FragmentationStockAndSaleRespectTheSecretRecipe()
    {
        var state = new WeaponEvolution();
        var market = new VoyageMarket(state);
        var gold = new VoyageGold();
        gold.TryCredit(2000000);
        Assert.False(CannonBuild.Compatible(Ammo.Splitter, state, false));
        state.TryChoose(WeaponKind.HandCannon, 5, 0);
        state.TryChoose(WeaponKind.HandCannon, 15, 1);
        market.Prepare(16, false, stats, unlocks);
        for (int roll = 0; roll < 500 && market.OwnedCount < 2; roll++)
        {
            for (int slot = 0; slot < VoyageMarket.Slots; slot++)
                if (market.Item(slot).Modifier is Ammo.Splitter or Ammo.BurningOil)
                    Assert.True(market.TryBuy(slot, stats, gold));
            Assert.True(market.TryReroll(stats, unlocks, gold));
        }
        Assert.True(new CannonBuild(state, market.Ammunition).FirestormShards);
        int oil = market.Owned(0).Modifier == Ammo.BurningOil ? 0 : 1;
        Assert.True(market.TrySell(oil, stats, gold));
        var sold = new CannonBuild(state, market.Ammunition);
        Assert.False(sold.FirestormShards);
        Assert.True(sold.FragmentationCombo);
        Assert.True(market.TrySell(0, stats, gold));
        Assert.AreEqual(Ammo.None, market.Ammunition);
    }

    [Test]
    public void CursedAmmoAffectsBothCannonsAndMeteorCountsEnabledShots()
    {
        foreach (var weapon in new[] { WeaponKind.HandCannon, WeaponKind.DoubleCannon })
        {
            var plain = new CannonStats(stats, weapon);
            var cursed = new CannonStats(stats, weapon, Ammo.CursedAmmo);
            Assert.AreEqual(plain.Damage * 2, cursed.Damage);
            Assert.AreEqual(plain.Interval / .7f, cursed.Interval);
        }
        var combat = new CannonCombat(null);
        for (int i = 1; i <= 11; i++)
        {
            Assert.False(combat.CountMeteor(false));
            Assert.AreEqual(i % 5 == 0, combat.CountMeteor(true));
        }
    }

    [Test]
    public void CatalogHasFifteenItemsPerGroupPlusSevenAmmunitionTypes()
    {
        var items = MerchantItem.Catalog;
        Assert.AreEqual(97, items.Select(i => i.Name).Distinct().Count());
        Assert.AreEqual(7, items.Where(i => i.IsAmmo).Select(i => i.Modifier).Distinct().Count());
        foreach (GearGroup group in System.Enum.GetValues(typeof(GearGroup)))
            Assert.AreEqual(15, items.Count(i => i.Group == group && !i.IsAmmo));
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
    public void FireMovesBetweenDistinctDeckPositionsInEveryView()
    {
        foreach (var facing in new[] {"Right","Left","UP","Down","Up Right","Down Right","Up Left","Down Left"})
        for (int count = 3; count <= Musketeers.Limit; count++)
        {
            var points = Enumerable.Range(0, count).Select(i => Musketeers.DeckPoint(facing, i, count)).ToArray();
            Assert.AreEqual(count, points.Distinct().Count());
            Assert.True(points.All(p => Mathf.Abs(p.x) < 1.1f && p.y < 0 && p.y >= -.9f));
            Assert.Greater(Vector2.Distance(points[0], points[1]), 1.2f);
        }
    }

    [Test]
    public void MusketGearRespectsLimitsAndResetsBetweenVoyages()
    {
        var items = MerchantItem.Catalog;
        Assert.AreEqual("Long Rifle", items[75].Name);
        Assert.AreEqual("Captain's Whistle", items[89].Name);
        Assert.AreEqual("Gunpowder", items[90].Name);
        for (int i = 0; i < 7; i++) items[89].Apply(stats);
        Assert.False(items[89].CanApply(stats));
        Assert.AreEqual(10, stats.musketCount);
        items[83].Apply(stats);
        items[84].Apply(stats);
        items[88].Apply(stats);
        Assert.AreEqual(12, Musketeers.Damage(stats, 6, .3f, false, false));
        Assert.AreEqual(39.6f, Musketeers.Damage(stats, 5, .29f, true, true), .001f);
        stats.RemoveBonuses(BonusSource.Equipment);
        Assert.AreEqual(3, stats.musketCount);
        Assert.AreEqual(12, Musketeers.Damage(stats, 5, .29f, true, false));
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
    public void RerollsOnlyChargeOnSuccessAndKeepOneItemUntilNextWave()
    {
        var market = new VoyageMarket();
        var gold = new VoyageGold();
        gold.TryCredit(25);
        market.Prepare(2, false, stats, unlocks);
        Assert.True(market.TryAccept(1));
        Assert.True(market.TryReserve(1));
        Assert.True(market.TryReserve(2));
        var held = market.Item(2);
        var old = market.Item(1);
        Assert.True(market.TryReroll(stats, unlocks, gold));
        Assert.AreEqual(15, gold.Balance);
        Assert.AreEqual(15, market.RerollCost);
        Assert.AreNotSame(old, market.Item(1));
        Assert.AreSame(held, market.Item(2));
        market.Prepare(2, false, stats, unlocks);
        Assert.True(market.TryReroll(stats, unlocks, gold));
        Assert.AreEqual(0, gold.Balance);
        var stock = Enumerable.Range(0, 3).Select(market.Item).ToArray();
        Assert.AreEqual(3, stock.Distinct().Count());
        Assert.False(market.TryReroll(stats, unlocks, gold));
        CollectionAssert.AreEqual(stock, Enumerable.Range(0, 3).Select(market.Item));
        Assert.AreEqual(20, market.RerollCost);
        Assert.AreSame(BountyScroll.All[1], market.Contract);
        market.Prepare(3, false, stats, unlocks);
        Assert.AreEqual(10, market.RerollCost);
        Assert.AreSame(held, market.Item(2));
        Assert.AreEqual(-1, market.Reserved);
        market.Prepare(4, false, stats, unlocks);
        Assert.AreNotSame(held, market.Item(2));
    }

    [Test]
    public void ResaleRemovesOnlyPurchasedEffectsAndNeverCountsAsLoot()
    {
        var market = new VoyageMarket();
        var gold = new VoyageGold();
        gold.TryCredit(500);
        market.Prepare(2, false, stats, unlocks);
        var item = market.Item(0);
        Assert.True(market.TryReserve(0));
        Assert.True(market.TryBuy(0, stats, gold));
        Assert.AreEqual(-1, market.Reserved);
        Assert.False(market.TryReserve(0));
        stats.AddBonus(ShipStat.Armor, 4);
        stats.currentHealth -= 9;
        Assert.True(market.TryBuy(1, stats, gold));
        var weapon = market.Item(1);
        market.Prepare(3, false, stats, unlocks);
        Assert.True(market.TrySell(0, stats, gold));
        Assert.AreEqual(41, stats.currentHealth);
        Assert.AreEqual(50, stats.maxHealth);
        Assert.AreEqual(stats.permanentStats.armor + 4, stats.armor);
        Assert.AreEqual(1, stats.DamageTakenMultiplier);
        Assert.AreSame(weapon, market.Owned(0));
        Assert.True(market.TrySell(0, stats, gold));
        Assert.False(market.TrySell(0, stats, gold));
        Assert.AreEqual(0, market.OwnedCount);
        Assert.AreEqual(500 - item.Price - weapon.Price + item.Price / 2 + weapon.Price / 2, gold.Balance);
        Assert.AreEqual(500, gold.Earned);
    }

    [Test]
    public void RerollRestocksSoldSlotsAndSalesKeepCargoInPurchaseOrder()
    {
        var market = new VoyageMarket();
        var gold = new VoyageGold();
        gold.TryCredit(2000);
        market.Prepare(29, false, stats, unlocks);
        var purchases = new System.Collections.Generic.List<MerchantItem>();
        for (int i = 0; i < 5; i++)
        {
            purchases.Add(market.Item(0));
            Assert.True(market.TryBuy(0, stats, gold));
            Assert.True(market.TryReroll(stats, unlocks, gold));
            Assert.False(market.Sold(0));
        }
        Assert.True(market.TryReserve(1));
        Assert.True(market.TryReserve(1));
        Assert.AreEqual(-1, market.Reserved);
        Assert.True(market.TrySell(3, stats, gold));
        purchases.RemoveAt(3);
        market.Prepare(30, true, stats, unlocks);
        CollectionAssert.AreEqual(purchases, Enumerable.Range(0, market.OwnedCount).Select(market.Owned));
        gold.Close();
        Assert.False(market.TrySell(0, stats, gold));
        Assert.AreEqual(4, market.OwnedCount);
    }

    [Test]
    public void RepairsAreCappedAndChargedOnlyOncePerVisit()
    {
        var supplies = new VoyageSupplies();
        var gold = new VoyageGold();
        gold.TryCredit(30);
        Assert.False(supplies.TryBuy(Supply.Repair, stats, gold));
        stats.currentHealth = 20;
        Assert.True(supplies.TryBuy(Supply.Repair, stats, gold));
        Assert.AreEqual(35, stats.currentHealth);
        Assert.False(supplies.TryBuy(Supply.Repair, stats, gold));
        Assert.AreEqual(15, gold.Balance);
        supplies.StartWave(stats);
        supplies.EndWave();
        stats.currentHealth = 49;
        Assert.True(supplies.TryBuy(Supply.Repair, stats, gold));
        Assert.AreEqual(50, stats.currentHealth);
        Assert.AreEqual(0, gold.Balance);
        Assert.False(supplies.TryBuy(Supply.Shield, stats, gold));
    }

    [Test]
    public void SuppliesStartInCombatAndExpireIndependently()
    {
        var supplies = new VoyageSupplies();
        var gold = new VoyageGold();
        gold.TryCredit(100);
        stats.currentHealth = 10;
        foreach (var kind in new[] { Supply.Regeneration, Supply.Fury, Supply.Shield })
        {
            Assert.True(supplies.TryBuy(kind, stats, gold));
            Assert.False(supplies.TryBuy(kind, stats, gold));
        }
        Assert.AreEqual(25, gold.Balance);
        supplies.Tick(20);
        Assert.False(supplies.Shielded);
        Assert.AreEqual(10, stats.currentHealth);
        stats.AddBonus(ShipStat.DmgMultiplier, 1);
        supplies.StartWave(stats);
        supplies.StartWave(stats);
        supplies.Tick(0);
        Assert.True(supplies.Shielded);
        Assert.AreEqual(3f, stats.dmgMultiplier);
        supplies.Tick(6);
        Assert.False(supplies.Shielded);
        Assert.AreEqual(22, stats.currentHealth);
        supplies.Tick(5);
        Assert.AreEqual(30, stats.currentHealth);
        Assert.AreEqual(3f, stats.dmgMultiplier);
        supplies.Tick(2);
        Assert.AreEqual(2f, stats.dmgMultiplier);
        Assert.AreEqual(30, stats.currentHealth);
    }

    [Test]
    public void ShortWavesRemoveFuryWithoutRemovingOtherBuffs()
    {
        var supplies = new VoyageSupplies();
        var gold = new VoyageGold();
        gold.TryCredit(60);
        Assert.True(supplies.TryBuy(Supply.Fury, stats, gold));
        Assert.True(supplies.TryBuy(Supply.Shield, stats, gold));
        supplies.StartWave(stats);
        stats.AddBonus(ShipStat.DmgMultiplier, .25f, BonusSource.Temporary);
        supplies.EndWave();
        Assert.AreEqual(1.25f, stats.dmgMultiplier);
        Assert.False(supplies.Shielded);
        Assert.False(supplies.Purchased(Supply.Fury));
        Assert.False(supplies.Purchased(Supply.Shield));
    }

    [Test]
    public void SavedScrollSurvivesBossAndExpiresAfterOneMoreHunt()
    {
        var market = new VoyageMarket();
        market.Prepare(4, false, stats, unlocks, available: _ => true);
        var saved = market.Scroll(2);
        Assert.False(market.TryKeep(-1));
        Assert.True(market.TryKeep(2));
        Assert.False(market.TryKeep(1));
        Assert.True(market.TryAccept(0));
        Assert.False(market.TryAccept(2));
        market.CloseOffers();
        market.Prepare(5, true, stats, unlocks);
        Assert.False(market.TryAccept(0));
        Assert.AreSame(saved, market.Saved);
        market.Prepare(6, false, stats, unlocks, available: _ => true);
        Assert.AreSame(saved, market.Scroll(0));
        Assert.AreEqual(3, Enumerable.Range(0, 3).Select(market.Scroll).Distinct().Count());
        market.CloseOffers();
        Assert.Null(market.Saved);
        Assert.False(market.TryAccept(0));
        market.Prepare(29, false, stats, unlocks);
        Assert.False(market.TryKeep(0));
    }

    [Test]
    public void RotationOffersEveryHuntWithStableChoicesAndNoBosses()
    {
        var market = new VoyageMarket();
        var seen = new System.Collections.Generic.HashSet<BountyScroll>();
        for (int wave = 2; wave <= 30; wave++)
        {
            market.Prepare(wave, false, stats, unlocks, available: _ => true);
            Assert.AreEqual(wave % 5 != 0, market.CanHunt);
            if (!market.CanHunt) continue;
            var options = Enumerable.Range(0, 3).Select(market.Scroll).ToArray();
            Assert.AreEqual(3, options.Distinct().Count());
            market.Prepare(wave, false, stats, unlocks);
            CollectionAssert.AreEqual(options, Enumerable.Range(0, 3).Select(market.Scroll));
            seen.UnionWith(options);
            Assert.False(market.TryAccept(3));
            Assert.AreEqual(wave < 29, market.TryKeep(2));
            Assert.True(market.TryAccept(2));
            Assert.Null(market.Saved);
            Assert.AreEqual(2, market.ActiveSlot);
            market.CloseOffers();
        }
        CollectionAssert.AreEquivalent(BountyScroll.All, seen);
    }

    [Test]
    public void PlansCopyGroupsKeepTreasureAndProtectBosses()
    {
        var shark = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Enemies/Rechin/Enemy 3.prefab");
        var chest = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/chest1.prefab");
        var source = new WaveManager.WaveConfig { enemyConfigs = new()
        {
            new() { enemyPrefab = shark, count = 4 }, null, new() { enemyPrefab = chest, count = 1 }
        }};
        foreach (var scroll in BountyScroll.All)
        {
            var plan = BountyScroll.Plan(source, 2, scroll, shark);
            Assert.AreEqual(2, plan.enemyConfigs.Count);
            Assert.AreSame(chest, plan.enemyConfigs[0].enemyPrefab);
            Assert.AreEqual(scroll.Count, plan.enemyConfigs[1].count);
            Assert.That(scroll.Limit, Is.InRange(1, 40));
            Assert.That(scroll.Reward, Is.InRange(5, 25));
            Assert.Greater(scroll.HealthScale(29), scroll.HealthScale(2));
            plan.enemyConfigs[0].count = 9;
            Assert.AreEqual(1, source.enemyConfigs[2].count);
            Assert.AreEqual(4, source.enemyConfigs[0].count);
            Assert.Null(BountyScroll.Plan(source, 5, scroll, shark).contract);
            Assert.Null(BountyScroll.Plan(source, 2, scroll, null).contract);
        }
        source.bossPrefab = shark;
        var boss = BountyScroll.Plan(source, 3, BountyScroll.All[0], shark);
        Assert.AreSame(shark, boss.bossPrefab);
        Assert.Null(boss.contract);
        Assert.AreEqual(4, boss.enemyConfigs[0].count);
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
