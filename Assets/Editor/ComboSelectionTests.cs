using NUnit.Framework;
using UnityEngine;

public class ComboSelectionTests
{
    [Test]
    public void EveryRecipeCanBeEquippedAlone()
    {
        var ship = new GameObject("Test ship");
        try
        {
            var stats = ship.AddComponent<PlayerStats>();
            stats.permanentStats = ship.AddComponent<PlayerStatsPort>();
            stats.BeginVoyage();
            for (int weapon = 0; weapon < 5; weapon++)
            for (int index = 0; index < 10; index++)
            {
                var picks = new ComboTestSelection((WeaponKind)weapon);
                picks.Toggle(index);
                var state = new WeaponEvolution();
                var market = new VoyageMarket(state);
                picks.Apply(state, market, stats);
                var recipe = picks.Get(index);
                Assert.IsNotEmpty(recipe.Description, recipe.Id);
                Assert.AreEqual(recipe.Items, market.Ammunition, recipe.Id);
                Assert.AreEqual(index == 9 ? 2 : 1, market.OwnedCount);
                Assert.AreEqual(picks.Weapon, state.Primary);
                var tiers = new[] { state.Branch, state.Specialization, state.Legendary };
                for (int tier = 0; tier < 3; tier++)
                    Assert.AreEqual(tier == recipe.Slot / 3 ? recipe.Slot % 3 : (int?)null, tiers[tier]);
                picks.Toggle(index);
                Assert.AreEqual(Ammo.None, picks.Items);
            }
        }
        finally { Object.DestroyImmediate(ship); }
    }

    [Test]
    public void TestHealthSurvivesEquipmentChangesAndResetsInPort()
    {
        var ship = new GameObject("Test ship");
        try
        {
            var stats = ship.AddComponent<PlayerStats>();
            stats.permanentStats = ship.AddComponent<PlayerStatsPort>();
            stats.maxHealth = 120;
            stats.currentHealth = 90;
            stats.lifeRegen = 3.5f;
            stats.BeginVoyage();
            var picks = new ComboTestSelection(WeaponKind.HandCannon);
            picks.Toggle(6);
            var state = new WeaponEvolution();
            var market = new VoyageMarket(state);
            picks.Apply(state, market, stats);
            Assert.AreEqual(2000, stats.currentHealth);
            // Refunds are limited to the amount already spent during the voyage.
            var gold = new VoyageGold();
            int price = market.Owned(0).Price;
            Assert.True(gold.TryCredit(price));
            Assert.True(gold.TrySpend(price));
            Assert.True(market.TrySell(0, stats, gold));
            Assert.AreEqual(2000, stats.maxHealth);
            Assert.AreEqual(50f, stats.lifeRegen);
            stats.CopyStatsFromPermanent();
            Assert.AreEqual(120, stats.maxHealth);
            Assert.AreEqual(90, stats.currentHealth);
            Assert.AreEqual(3.5f, stats.lifeRegen);
        }
        finally { Object.DestroyImmediate(ship); }
    }

    [Test]
    public void SecretsShareItemsAndFollowTheirEvolution()
    {
        var picks = new ComboTestSelection(WeaponKind.DoubleCannon);
        foreach (int i in new[] { 1, 3, 7, 9 }) picks.Toggle(i);
        Assert.AreEqual(Ammo.SplinterShells | Ammo.DeckDrill | Ammo.ChainLoader | Ammo.Crossfire, picks.Items);
        picks.Toggle(6);
        Assert.False(picks.Active(9));
        Assert.False(picks.Active(7));
        Assert.AreEqual(Ammo.SplinterShells | Ammo.DeckDrill | Ammo.PortsideBattery, picks.Items);

        var hand = new ComboTestSelection(WeaponKind.HandCannon);
        hand.Toggle(9);
        Assert.True(hand.Active(4));
        hand.Toggle(4);
        Assert.AreEqual(Ammo.None, hand.Items);
    }
}
