using NUnit.Framework;
using UnityEngine;

public class WeaponStructureTests
{
    [Test]
    public void EachLegendaryHasADistinctPlayableSound()
    {
        var clips = new System.Collections.Generic.HashSet<UnityEngine.AudioClip>();
        foreach (WeaponKind weapon in System.Enum.GetValues(typeof(WeaponKind)))
        for (int choice = 0; choice < 3; choice++)
        {
            string cue = LegendaryEffects.Cue(weapon, choice);
            var clip = UnityEngine.Resources.Load<UnityEngine.AudioClip>("Voyage/" + cue);
            Assert.IsNotNull(clip, cue);
            Assert.Greater(clip.length, .3f);
            Assert.True(clips.Add(clip), cue);
        }
        Assert.AreEqual(15, clips.Count);
    }

    [Test]
    public void WeaponValuesFollowBonusesAndReturnToPort()
    {
        var ship = new GameObject("Test ship");
        try
        {
            var stats = ship.AddComponent<PlayerStats>();
            stats.permanentStats = ship.AddComponent<PlayerStatsPort>();
            stats.dmgMultiplier = 1.5f;
            stats.HandCannonDamage = 8;
            stats.HandCannonAttackSpeed = 1.25f;
            stats.HandCannonCannonballSpeed = 7;
            stats.HandCannonCriticalStrikeChance = .35f;
            stats.HandCannonCriticalDamageMultiplier = 3;
            stats.damage = 12;
            stats.attackSpeed = 2;
            stats.cannonballSpeed = 9;
            stats.criticalStrikeChance = .2f;
            stats.criticalDamageMultiplier = 2;
            stats.bulletsPerSide = 3;
            stats.barrelCooldown = 7;
            stats.BarrelDamage = 50;
            stats.BarrelExplosionRadius = 2;
            stats.launchSpeed = 10;
            stats.returnSpeed = 5;
            stats.maxDistance = 11;
            for (int run = 0; run < 2; run++)
            {
                stats.BeginVoyage();
                var manual = new CannonStats(stats, WeaponKind.HandCannon);
                var sides = new CannonStats(stats, WeaponKind.DoubleCannon);
                Assert.AreEqual(.8f, manual.Interval);
                Assert.AreEqual(.5f, sides.Interval);
                Assert.AreEqual(12, manual.HitDamage(false));
                Assert.AreEqual(36, manual.HitDamage(true));
                Assert.AreEqual(18, sides.HitDamage(false));
                Assert.AreEqual(36, sides.HitDamage(true));
                Assert.AreEqual(.35f, manual.CriticalChance);
                Assert.AreEqual(.2f, sides.CriticalChance);
                Assert.AreEqual(7, manual.Speed);
                Assert.AreEqual(9, sides.Speed);
                Assert.AreEqual(3, sides.ShotsPerSide);
                Assert.AreEqual(-30, sides.Spread(0));
                Assert.AreEqual(0, sides.Spread(1));
                Assert.AreEqual(30, sides.Spread(2));
                var barrel = new BarrelStats(stats);
                Assert.AreEqual(75, barrel.Damage);
                Assert.AreEqual(2, barrel.Radius);
                Assert.AreEqual(7, barrel.Cooldown);
                var hook = new HarpoonStats(stats);
                Assert.AreEqual(10, hook.LaunchSpeed);
                Assert.AreEqual(5, hook.ReturnSpeed);
                Assert.AreEqual(11, hook.Reach);
                stats.IncreaseHandCannonAttackSpeed(.75f);
                stats.IncreaseDoubleCannonDamage(4);
                stats.IncreaseBarrelDamage(10);
                stats.AddBonus(ShipStat.MaxDistance, 2);
                Assert.AreEqual(.5f, new CannonStats(stats, WeaponKind.HandCannon).Interval);
                Assert.AreEqual(24, new CannonStats(stats, WeaponKind.DoubleCannon).Damage);
                Assert.AreEqual(90, new BarrelStats(stats).Damage);
                Assert.AreEqual(13, new HarpoonStats(stats).Reach);
                stats.CopyStatsFromPermanent();
            }
        }
        finally { Object.DestroyImmediate(ship); }
    }

    [Test]
    public void OnePrimaryPerVoyageAndThreeOrderedChoices()
    {
        var state = new WeaponEvolution();
        Assert.Null(state.Primary);
        Assert.False(state.TryChoose((WeaponKind)99, 5, 0));
        Assert.False(state.TryChoose(WeaponKind.HandCannon, 5, 3));
        Assert.False(state.TryChoose(WeaponKind.HandCannon, 15, 1));
        Assert.True(state.TryChoose(WeaponKind.HandCannon, 5, 0));
        Assert.False(state.TryChoose(WeaponKind.HandCannon, 5, 2));
        Assert.False(state.TryChoose(WeaponKind.HandCannon, 10, 0));
        Assert.False(state.TryChoose(WeaponKind.Harpoon, 15, 1));
        Assert.False(state.TryChoose(WeaponKind.HandCannon, 25, 2));
        Assert.True(state.TryChoose(WeaponKind.HandCannon, 15, 1));
        Assert.True(state.TryChoose(WeaponKind.HandCannon, 25, 2));
        Assert.False(state.TryChoose(WeaponKind.HandCannon, 25, 1));
        Assert.AreEqual(0, state.Branch);
        Assert.AreEqual(1, state.Specialization);
        Assert.AreEqual(2, state.Legendary);
    }
}
