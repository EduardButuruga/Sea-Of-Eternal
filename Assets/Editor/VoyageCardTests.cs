using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class VoyageCardTests
{
    private PlayerStats stats;
    private CardDatabase catalog;
    private WeaponUnlocks unlocks;
    private checkboxCtrl equipped;

    [SetUp]
    public void SetUp()
    {
        catalog = AssetDatabase.LoadAssetAtPath<CardDatabase>("Assets/Cards/CardDatabase.asset");
        var ship = new GameObject("Test ship");
        stats = ship.AddComponent<PlayerStats>();
        stats.permanentStats = ship.AddComponent<PlayerStatsPort>();
        stats.currentHealth = stats.maxHealth = 50;
        stats.moveSpeed = 30;
        unlocks = ship.AddComponent<WeaponUnlocks>();
        equipped = ship.AddComponent<checkboxCtrl>();
        equipped.HandCannon = Slot("Hand cannon");
        equipped.DoubleCannon = Slot("Side cannons");
        equipped.Barrel = Slot("Barrels");
    }

    private Toggle Slot(string title)
    {
        var slot = new GameObject(title, typeof(RectTransform), typeof(Toggle)).GetComponent<Toggle>();
        slot.transform.SetParent(stats.transform);
        slot.isOn = true;
        return slot;
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(stats.gameObject);

    [Test]
    public void EvolutionRequiresAnEquippedWeaponWithACompleteCatalog()
    {
        var state = new WeaponEvolution();
        unlocks.isDoubleCannonUnlocked = true;
        equipped.DoubleCannon.SetIsOnWithoutNotify(false);
        unlocks.isHandCannonUnlocked = false;
        Assert.IsEmpty(EvolutionOffer.Available(state, 5, unlocks, equipped));
        unlocks.isHandCannonUnlocked = true;
        equipped.HandCannon.SetIsOnWithoutNotify(false);
        Assert.IsEmpty(EvolutionOffer.Available(state, 5, unlocks, equipped));
        equipped.HandCannon.SetIsOnWithoutNotify(true);
        Assert.IsEmpty(EvolutionOffer.Available(state, 15, unlocks, equipped));
        Assert.IsEmpty(EvolutionOffer.Available(state, 25, unlocks, equipped));
        var offer = EvolutionOffer.Available(state, 5, unlocks, equipped).Single();
        Assert.AreEqual(WeaponKind.HandCannon, offer.Weapon);
        Assert.IsNull(state.Primary);
        Assert.IsTrue(state.TryChoose(offer.Weapon, 5, 0));
        Assert.IsEmpty(EvolutionOffer.Available(state, 5, unlocks, equipped));
        equipped.HandCannon.SetIsOnWithoutNotify(false);
        Assert.IsEmpty(EvolutionOffer.Available(state, 15, unlocks, equipped));
    }

    [Test]
    public void MusketeersRequireOwnershipAndEquipment()
    {
        stats.BeginVoyage();
        var cards = catalog.allCards.Where(c => c.category == CardCategory.Musketeers).ToList();
        Assert.AreEqual(4, cards.Select(c => c.rarity).Distinct().Count());
        Assert.False(CardDatabase.IsAvailable(cards[0], unlocks, equipped, stats));
        unlocks.isMusketeersUnlocked = true;
        Assert.True(cards.All(c => CardDatabase.IsAvailable(c, unlocks, equipped, stats)));
        Assert.AreEqual(WeaponKind.Musketeers, EvolutionOffer.Available(new WeaponEvolution(), 5, unlocks, equipped).Single().Weapon);
        unlocks.equipMusketeers = false;
        Assert.IsEmpty(EvolutionOffer.Available(new WeaponEvolution(), 5, unlocks, equipped));
        Assert.False(cards.Any(c => CardDatabase.IsAvailable(c, unlocks, equipped, stats)));
    }

    [Test]
    public void AllFiveWeaponsOfferedAndEveryMusketeerPathWorks()
    {
        unlocks.isDoubleCannonUnlocked = unlocks.isHandCannonUnlocked = unlocks.isBarrelUnlocked = true;
        unlocks.isHarpoonUnlocked = unlocks.isMusketeersUnlocked = true;
        var items = MerchantItem.Catalog.Aggregate(Ammo.None, (sum, item) => sum | item.Modifier);
        for (int path = 0; path < 27; path++)
        {
            var state = new WeaponEvolution();
            int digits = path;
            foreach (int wave in new[] {5, 15, 25})
            {
                var offers = EvolutionOffer.Available(state, wave, unlocks, equipped);
                Assert.AreEqual(wave == 5 ? 5 : 1, offers.Select(o => o.Weapon).Distinct().Count());
                Assert.AreEqual(3, offers.Single(o => o.Weapon == WeaponKind.Musketeers).Choices.Count);
                Assert.True(state.TryChoose(WeaponKind.Musketeers, wave, digits % 3));
                digits /= 3;
            }
            var full = new MusketeerBuild(state, items);
            var bare = new MusketeerBuild(state, Ammo.None);
            Assert.AreEqual(3, new[] { full.FirstBlood, full.Cover, full.Haunted, full.Spotter, full.SecondRank,
                full.Pierce, full.Order, full.Thunder, full.Broadside }.Count(x => x));
            Assert.AreEqual(state.Branch == 2, full.Watch);
            Assert.False(bare.FirstBlood || bare.Cover || bare.Haunted || bare.Spotter || bare.SecondRank ||
                bare.Pierce || bare.Order || bare.Thunder || bare.Broadside || bare.Watch);
            Assert.AreEqual(state.Legendary == 1 ? 10 : state.Branch == 1 ? 5 : 3, full.Size(3));
        }
    }

    [Test]
    public void HarpoonIsAvailableWhenUnlockedAndSupportsEveryPath()
    {
        unlocks.isDoubleCannonUnlocked = unlocks.isHandCannonUnlocked = unlocks.isBarrelUnlocked = true;
        Assert.AreEqual(3, EvolutionOffer.Available(new WeaponEvolution(), 5, unlocks, equipped).Length);
        unlocks.isHarpoonUnlocked = true;
        var items = MerchantItem.Catalog.Aggregate(Ammo.None, (sum, item) => sum | item.Modifier);
        for (int path = 0; path < 27; path++)
        {
            var state = new WeaponEvolution();
            int digits = path;
            foreach (int wave in new[] {5, 15, 25})
            {
                var offers = EvolutionOffer.Available(state, wave, unlocks, equipped);
                Assert.AreEqual(wave == 5 ? 4 : 1, offers.Length);
                var offer = offers.Single(x => x.Weapon == WeaponKind.Harpoon);
                Assert.AreEqual(3, offer.Choices.Select(x => x.Name).Distinct().Count());
                Assert.IsTrue(state.TryChoose(offer.Weapon, wave, digits % 3));
                digits /= 3;
            }
            var b = new HarpoonBuild(state, items);
            Assert.AreEqual(path % 3 == 0, b.Boarding);
            Assert.AreEqual(path % 3 == 1, b.LiveWire && b.Net);
            Assert.AreEqual(path % 3 == 2, b.Tangle);
            Assert.AreEqual(path / 3 % 3 == 0, b.Sweep);
            Assert.AreEqual(path / 3 % 3 == 1, b.LongArc);
            Assert.AreEqual(path / 3 % 3 == 2, b.Rebound);
            Assert.AreEqual(path / 9 == 0, b.LifeLine);
            Assert.AreEqual(path / 9 == 1, b.StormEye);
            Assert.AreEqual(path / 9 == 2, b.DeepGrip);
            Assert.False(new HarpoonBuild(state, items & ~Ammo.SteelCable).Net);
            Assert.False(new HarpoonBuild(state, items & ~Ammo.CopperSpool).Net);
            Assert.LessOrEqual(b.Jumps, 7);
        }
    }

    [Test]
    public void BarrelPrefabAndAllEvolutionPathsArePlayable()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scripts/Weapons/Barrel/Barrel.prefab");
        Assert.IsNotNull(prefab.GetComponent<ExplosiveBarrel>());
        unlocks.isDoubleCannonUnlocked = unlocks.isHandCannonUnlocked = unlocks.isBarrelUnlocked = true;
        var items = MerchantItem.Catalog.Aggregate(Ammo.None, (sum, item) => sum | item.Modifier);
        for (int path = 0; path < 27; path++)
        {
            var state = new WeaponEvolution();
            int digits = path;
            foreach (int wave in new[] {5, 15, 25})
            {
                var offers = EvolutionOffer.Available(state, wave, unlocks, equipped);
                Assert.AreEqual(wave == 5 ? 3 : 1, offers.Length);
                var offer = offers.Single(x => x.Weapon == WeaponKind.Barrels);
                Assert.AreEqual(3, offer.Choices.Select(x => x.Name).Distinct().Count());
                Assert.IsTrue(state.TryChoose(offer.Weapon, wave, digits % 3));
                digits /= 3;
            }
            var b = new BarrelBuild(state, items);
            Assert.AreEqual(path % 3 == 0, b.Tripwire);
            Assert.AreEqual(path % 3 == 1, b.OilSlick);
            Assert.AreEqual(path % 3 == 2, b.Sticky);
            Assert.AreEqual(path / 3 % 3 == 0, b.Ring && b.Mines == 4);
            Assert.AreEqual(path / 3 % 3 == 1, b.Flashover);
            Assert.AreEqual(path / 3 % 3 == 2, b.Breach);
            Assert.AreEqual(path / 9 == 0, b.FinalFuse);
            Assert.AreEqual(path / 9 == 1, b.Molten);
            Assert.AreEqual(path / 9 == 2, b.RedPlague);
            Assert.False(new BarrelBuild(state, items & ~Ammo.ShortWick).Ring);
            Assert.False(new BarrelBuild(state, items & ~Ammo.BlastRings).Ring);
            Assert.AreEqual(b.Fire, CannonBuild.Compatible(Ammo.BurningOil, state, true));
        }
    }

    [Test]
    public void DoubleCannonOffersAndRecipesCoverAllPaths()
    {
        unlocks.isDoubleCannonUnlocked = unlocks.isHandCannonUnlocked = true;
        var items = MerchantItem.Catalog.Aggregate(Ammo.None, (sum, item) => sum | item.Modifier);
        for (int path = 0; path < 27; path++)
        {
            var state = new WeaponEvolution();
            int digits = path;
            foreach (int wave in new[] {5, 15, 25})
            {
                var offers = EvolutionOffer.Available(state, wave, unlocks, equipped);
                Assert.AreEqual(wave == 5 ? 2 : 1, offers.Length);
                var offer = offers.Single(x => x.Weapon == WeaponKind.DoubleCannon);
                Assert.AreEqual(3, offer.Choices.Select(x => x.Name).Distinct().Count());
                Assert.IsTrue(state.TryChoose(offer.Weapon, wave, digits % 3));
                digits /= 3;
            }
            var b = new BroadsideBuild(state, items);
            Assert.AreEqual(path % 3 == 0, b.IronWall);
            Assert.AreEqual(path % 3 == 1, b.CrossPattern);
            Assert.AreEqual(path % 3 == 2, b.Brittle);
            Assert.AreEqual(path / 3 % 3 == 0, b.Echo(3));
            Assert.AreEqual(path / 3 % 3 == 1, b.LongWatch);
            Assert.AreEqual(path / 3 % 3 == 2, b.ColdSnap && b.Freeze(3));
            Assert.AreEqual(path / 9 == 0, b.Heavy(2));
            Assert.AreEqual(path / 9 == 1, b.Spiral(2) && b.Cyclone);
            Assert.AreEqual(path / 9 == 2, b.PolarTide);
            Assert.False(new BroadsideBuild(state, items & ~Ammo.Crossfire).Cyclone);
            Assert.False(b.Spiral(1) || b.Heavy(1) || b.Freeze(2) || b.Echo(2));
            Assert.AreEqual(b.Sync ? .5f : .6f, b.Interval(.6f), .0001f);
            int guns = b.Guns(2);
            if (b.War) Assert.AreEqual(8, guns);
            float arc = b.Angle(guns-1, guns, 2, false) - b.Angle(0, guns, 2, false);
            Assert.AreEqual(b.Hurricane ? 180f - 180f/guns : 60f, arc, .001f);
        }
    }

    [Test]
    public void EveryHandCannonPathHasThreeDistinctChoicesAtEachMilestone()
    {
        unlocks.isHandCannonUnlocked = true;
        var atlas = Resources.Load<Texture2D>("Merchant/Evolution");
        Assert.AreEqual(9 * atlas.height, atlas.width);
        for (int path = 0; path < 27; path++)
        {
            var state = new WeaponEvolution();
            int digits = path;
            string history = "";
            for (int wave = 1; wave <= 30; wave++)
            {
                var offers = EvolutionOffer.Available(state, wave, unlocks, equipped);
                if (wave != 5 && wave != 15 && wave != 25)
                {
                    Assert.IsEmpty(offers);
                    continue;
                }
                var offer = offers.Single();
                Assert.AreEqual(history, offer.PreviousChoices);
                Assert.AreEqual(3, offer.Choices.Count);
                Assert.AreEqual(3, offer.Choices.Select(choice => choice.Name).Distinct().Count());
                int index = digits % 3;
                digits /= 3;
                Assert.AreEqual((wave - 5) / 10 * 3 + index, offer.Choices[index].Icon);
                history += (history == "" ? "" : "   /   ") + offer.Choices[index].Name;
                Assert.True(state.TryChoose(offer.Weapon, wave, index));
                Assert.False(state.TryChoose(offer.Weapon, wave, index));
            }
            Assert.IsTrue(state.Legendary.HasValue);
        }
    }

    private Card Find(string title) => catalog.allCards.First(c => c.cardName == title);

    [Test]
    public void AllCatalogEffectsApplyOnlyAtSeaAndResetInPort()
    {
        Assert.AreEqual(80, catalog.allCards.Count);
        var fields = typeof(ShipStats).GetFields();
        var initial = fields.Select(f => f.GetValue(stats)).ToArray();
        foreach (var card in catalog.allCards)
        {
            Assert.False(card.ApplyEffect(stats));
            stats.BeginVoyage();
            StringAssert.Contains(" to ", card.Preview(stats));
            Assert.True(card.ApplyEffect(stats), card.cardName);
            Assert.False(initial.SequenceEqual(fields.Select(f => f.GetValue(stats))), card.cardName);
            Assert.True(initial.SequenceEqual(fields.Select(f => f.GetValue(stats.permanentStats))), card.cardName);
            stats.CopyStatsFromPermanent();
            Assert.True(initial.SequenceEqual(fields.Select(f => f.GetValue(stats))), card.cardName);
        }
    }

    [Test]
    public void LegendaryChestExcludesAllDemonicCardsEvenAtMaximumLuck()
    {
        stats.BeginVoyage();
        var demonic = catalog.allCards.Where(card => card.IsDemonic).ToList();
        Assert.AreEqual(7, demonic.Count);
        foreach (var card in demonic)
        {
            Assert.True(CardDatabase.IsAvailable(card, unlocks, equipped, stats, VoyageChest.Gold.Minimum));
            Assert.False(CardDatabase.IsAvailable(card, unlocks, equipped, stats, VoyageChest.Legendary.Minimum));
        }
        var offer = catalog.GetRandomCards(catalog.allCards.Count, 1000, unlocks, equipped, stats,
            VoyageChest.Legendary.Minimum);
        Assert.IsNotEmpty(offer);
        Assert.True(offer.All(card => card.rarity == CardRarity.Legendary && !card.IsDemonic));
    }

    [Test]
    public void DemonicPenaltiesRespectFloorsAndSurviveEquipmentRemoval()
    {
        stats.BeginVoyage();
        var equipment = stats.AddBonus(ShipStat.Armor, 4, BonusSource.Equipment);
        var magic = Find("Black Magic");
        StringAssert.Contains("Max HP  50 to 10", magic.Preview(stats));
        StringAssert.Contains("Speed  30 to 3", magic.Preview(stats));
        Assert.True(magic.ApplyEffect(stats));
        Assert.True(Find("Painful Tastes").ApplyEffect(stats));
        stats.RemoveBonus(equipment);
        Assert.AreEqual(45, stats.armor);
        Assert.AreEqual(1, stats.maxHealth);
        Assert.AreEqual(1, stats.currentHealth);
        Assert.AreEqual(3, stats.moveSpeed);
        Assert.AreEqual(4.5f, stats.xpMultiplier);
        stats.rerolls--;
        stats.CopyStatsFromPermanent();
        Assert.AreEqual(2, stats.rerolls);
    }

    [Test]
    public void LockedOrUncheckedWeaponsAreExcludedAndMixedOffersHaveDistinctNames()
    {
        stats.BeginVoyage();
        unlocks.isHandCannonUnlocked = unlocks.isDoubleCannonUnlocked = true;
        equipped.DoubleCannon.isOn = false;
        Assert.False(CardDatabase.IsAvailable(Find("Sharp Eyes"), unlocks, equipped, stats));
        Assert.False(CardDatabase.IsAvailable(Find("Barrel DMG"), unlocks, equipped, stats));
        Assert.True(CardDatabase.IsAvailable(Find("OneManArmy"), unlocks, equipped, stats));
        equipped.DoubleCannon.isOn = true;
        for (int i = 0; i < 50; i++)
        {
            var cards = catalog.GetRandomCards(3, i * 20, unlocks, equipped, stats);
            Assert.AreEqual(3, cards.Select(c => c.cardName).Distinct().Count());
            Assert.True(cards.Any(c => c.category == CardCategory.OverallStats));
            Assert.True(cards.Any(c => c.category != CardCategory.OverallStats));
            Assert.False(cards.Any(c => c.category == CardCategory.Barrel));
        }
    }

    [Test]
    public void FloatingChestScheduleUsesAllTiersAndDoesNotExceedThirtyWaves()
    {
        var waves = Enumerable.Range(1, 30).Where(w => VoyageChest.FloatingReward(w) != null);
        CollectionAssert.AreEqual(new[] { 1, 4, 7, 10, 13, 16, 19, 22, 25, 28 }, waves);
        CollectionAssert.AreEqual(new[]
        {
            VoyageChest.Wood, VoyageChest.Wood, VoyageChest.Wood,
            VoyageChest.Iron, VoyageChest.Iron, VoyageChest.Iron,
            VoyageChest.Gold, VoyageChest.Gold, VoyageChest.Gold, VoyageChest.Legendary
        }, waves.Select(VoyageChest.FloatingReward));
        Assert.Null(VoyageChest.FloatingReward(0));
        Assert.Null(VoyageChest.FloatingReward(31));
    }

    [Test]
    public void ItemAtlasHasOneDistinctIllustrationForEverySlot()
    {
        var atlas = Resources.Load<Texture2D>("Merchant/ItemIcons");
        Assert.NotNull(atlas);
        Assert.AreEqual(FilterMode.Point, atlas.filterMode);
        Assert.AreEqual(13 * 40, atlas.width);
        Assert.AreEqual(9 * 40, atlas.height);
        Assert.AreEqual(97, MerchantItem.Catalog.Length);
        Assert.AreEqual(10, BountyScroll.All.Length);
        Assert.AreEqual(4, VoyageSupplies.Catalog.Length);
        var relics = new VoyageRelics();
        CollectionAssert.AreEquivalent(Enumerable.Range(0, 6),
            relics.Offer(10).Concat(relics.Offer(20)).Select(r => r.Icon));
        var pixels = new Texture2D(2, 2);
        try
        {
            Assert.True(pixels.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(atlas))));
            var images = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 117; i++)
            {
                var cell = pixels.GetPixels(i % 13 * 40, (8 - i / 13) * 40, 40, 40);
                Assert.True(cell.Any(c => c.a > 0) && cell.Any(c => c.a == 0));
                Assert.True(images.Add(string.Join("", cell.Select(c => ColorUtility.ToHtmlStringRGBA(c)))), $"Duplicate icon {i}");
            }
        }
        finally { Object.DestroyImmediate(pixels); }
    }

    [Test]
    public void ChestPricesAndRarityFloorsIncreaseTogether()
    {
        var tiers = new[] { VoyageChest.Wood, VoyageChest.Iron, VoyageChest.Gold, VoyageChest.Legendary };
        CollectionAssert.AreEqual(new[] { 60, 140, 300, 600 }, tiers.Select(t => t.PriceAt(2)));
        CollectionAssert.AreEqual(new[] { 110, 265, 400, 750 }, tiers.Select(t => t.PriceAt(30)));
        for (int wave = 2; wave <= 30; wave++)
        {
            foreach (var tier in tiers)
                Assert.AreEqual(wave % 5 == 1, tier.PriceAt(wave) > tier.PriceAt(wave - 1));
            for (int i = 1; i < tiers.Length; i++)
                Assert.Greater(tiers[i].PriceAt(wave), tiers[i - 1].PriceAt(wave));
        }
        CollectionAssert.AreEqual(System.Enum.GetValues(typeof(CardRarity)), tiers.Select(t => t.Minimum));
        Assert.AreEqual(4, tiers.Select(t => t.Icon).Distinct().Count());
        Assert.NotNull(Resources.Load<Texture2D>("Merchant/Chests"));
        Assert.NotNull(Resources.Load<Shader>("Merchant/Waterline"));
        Assert.NotNull(Resources.Load<Shader>("Merchant/CardBurn"));
        Assert.NotNull(Resources.Load<AudioClip>("Voyage/ChestOpen"));
        Assert.NotNull(Resources.Load<AudioClip>("Voyage/CardBurn"));
    }

    [Test]
    public void ChestGuaranteesApplyToEverySlotWithAnyLuckAndLoadout()
    {
        stats.BeginVoyage();
        unlocks.isHandCannonUnlocked = unlocks.isDoubleCannonUnlocked = true;
        foreach (var tier in new[] { VoyageChest.Wood, VoyageChest.Iron, VoyageChest.Gold, VoyageChest.Legendary })
        foreach (int luck in new[] { 0, 500, 1000 })
        foreach (bool armed in new[] { true, false })
        {
            stats.luck = luck;
            equipped.HandCannon.isOn = equipped.DoubleCannon.isOn = armed;
            for (int i = 0; i < 50; i++)
            {
                var cards = catalog.GetRandomCards(3, luck, unlocks, equipped, stats, tier.Minimum);
                Assert.AreEqual(3, cards.Select(c => c.cardName).Distinct().Count());
                Assert.True(cards.All(c => c.rarity >= tier.Minimum), tier.Name);
                Assert.True(cards.All(c => CardDatabase.IsAvailable(c, unlocks, equipped, stats)));
                Assert.True(cards.Any(c => c.category == CardCategory.OverallStats));
                Assert.AreEqual(armed, cards.Any(c => c.category != CardCategory.OverallStats));
            }
        }
    }

    [Test]
    public void OddsScaleWithLuckAndRemainNormalized()
    {
        stats.BeginVoyage();
        unlocks.isHandCannonUnlocked = true;
        var saved = Random.state;
        try
        {
            Random.InitState(1800);
            foreach (var chest in new[] { VoyageChest.Wood, VoyageChest.Iron, VoyageChest.Gold, VoyageChest.Legendary })
            {
                float previous = 0;
                foreach (int luck in new[] { -150, 0, 100, 500, 1000 })
                {
                    stats.luck = luck;
                    var odds = VoyageLuck.CardWeights(chest.Minimum, luck);
                    Assert.AreEqual(100f, odds.x + odds.y + odds.z + odds.w, .001f);
                    float rank = odds.y + 2 * odds.z + 3 * odds.w;
                    Assert.GreaterOrEqual(rank, previous);
                    previous = rank;
                    const int samples = 3000;
                    int[] counts = new int[4];
                    for (int i = 0; i < samples; i++)
                    {
                        var card = catalog.GetRandomCards(1, luck, unlocks, equipped, stats, chest.Minimum).Single();
                        counts[(int)card.rarity]++;
                    }
                    for (int i = 0; i < 4; i++)
                        Assert.AreEqual(odds[i], 100f * counts[i] / samples, odds[i] == 0 ? 0f : 4f,
                            $"{chest.Name} at {luck} Luck, rarity {(CardRarity)i}");
                }
            }
        }
        finally { Random.state = saved; }
    }

    [Test]
    public void MissingRaritiesRedistributeWeightWithoutFavoringLargerPools()
    {
        stats.BeginVoyage();
        var sparse = ScriptableObject.CreateInstance<CardDatabase>();
        var saved = Random.state;
        try
        {
            sparse.allCards.AddRange(catalog.allCards.Where(c => c.rarity == CardRarity.Legendary));
            sparse.allCards.Add(catalog.allCards.First(c => c.rarity == CardRarity.Rare && c.category == CardCategory.OverallStats));
            Random.InitState(1818);
            int rare = 0;
            for (int i = 0; i < 3000; i++)
                if (sparse.GetRandomCards(1, 0, unlocks, equipped, stats, CardRarity.Rare).Single().rarity == CardRarity.Rare)
                    rare++;
            Assert.AreEqual(78f / (78 + 4), rare / 3000f, .02f);
        }
        finally
        {
            Random.state = saved;
            Object.DestroyImmediate(sparse);
        }
    }

    [Test]
    public void SparseChestsNeverSubstituteLowerCardsOrDuplicateNames()
    {
        stats.BeginVoyage();
        var sparse = ScriptableObject.CreateInstance<CardDatabase>();
        try
        {
            sparse.allCards.AddRange(catalog.allCards.Where(c => c.cardName == "Stone Skin"));
            var cards = sparse.GetRandomCards(3, 0, unlocks, equipped, stats, VoyageChest.Legendary.Minimum);
            Assert.AreEqual(CardRarity.Legendary, cards.Single().rarity);
            sparse.allCards.RemoveAll(c => c.rarity >= CardRarity.Epic);
            Assert.IsEmpty(sparse.GetRandomCards(3, 1000, unlocks, equipped, stats, VoyageChest.Gold.Minimum));
        }
        finally { Object.DestroyImmediate(sparse); }
    }

    [Test]
    public void CritLuckAndCooldownUseLiveLimits()
    {
        stats.BeginVoyage();
        stats.luck = 1000;
        stats.HandCannonCriticalStrikeChance = stats.criticalStrikeChance = 0;
        foreach (string name in new[] { "Lucky Pact", "Rabbit's Paw", "Heavy Balls", "Ship Destroyer" })
            Assert.False(Find(name).CanApply(stats));
        stats.HandCannonCriticalStrikeChance = stats.criticalStrikeChance = .99f;
        stats.barrelCooldown = 1;
        foreach (string name in new[] { "Fire balls", "Fine pipe", "Barrel Mania" })
        {
            Assert.True(Find(name).ApplyEffect(stats));
            Assert.False(Find(name).CanApply(stats));
        }
        Assert.AreEqual(.5f, stats.barrelCooldown);
        Assert.AreEqual(1, stats.HandCannonCriticalStrikeChance);
        Assert.AreEqual(1, stats.criticalStrikeChance);
    }
}
