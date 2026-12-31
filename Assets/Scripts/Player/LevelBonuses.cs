using UnityEngine;

public static class LevelBonuses
{
    public const int DamagePercent = 3;
    public const int RatePercent = 1;
    public const int PrimaryPercent = 5;

    public struct Summary
    {
        public int Levels, ExtraHealth, Restored, PrimaryDamage;
        public ShipStat? Weapon;

        public void Add(int level, ShipStat? primary, int extra, int restored)
        {
            Levels++;
            ExtraHealth += extra;
            Restored += restored;
            if (level % 5 != 0 || !primary.HasValue) return;
            Weapon = primary;
            PrimaryDamage += PrimaryPercent;
        }
    }

    public static void Apply(PlayerStats stats, int level, ShipStat? primary)
    {
        var summary = new Summary();
        Apply(stats, level, primary, ref summary);
    }

    public static void Apply(PlayerStats stats, int level, ShipStat? primary, ref Summary summary)
    {
        var basis = stats.PermanentValues;
        float DamageRate(ShipStat weapon) =>
            (DamagePercent + (level % 5 == 0 && weapon == primary ? PrimaryPercent : 0)) / 100f;
        stats.IncreaseHandCannonDamage(basis.HandCannonDamage * DamageRate(ShipStat.HandCannonDamage));
        stats.IncreaseDoubleCannonDamage(basis.damage * DamageRate(ShipStat.DoubleCannonDamage));
        stats.IncreaseBarrelDamage(basis.BarrelDamage * DamageRate(ShipStat.BarrelDamage));
        stats.AddBonus(ShipStat.MusketDamage, basis.musketDamage * DamageRate(ShipStat.MusketDamage));
        stats.AddBonus(ShipStat.MusketRate, basis.musketRate * RatePercent / 100f);
        const float rateBonus = RatePercent / 100f;
        stats.IncreaseHandCannonAttackSpeed(basis.HandCannonAttackSpeed * rateBonus);
        stats.IncreaseDoubleCannonAttackSpeed(basis.attackSpeed * rateBonus);

        // Convert the cumulative rate increase into seconds between barrel launches.
        float Rate(int gained) => 1f + rateBonus * gained;
        if (basis.barrelCooldown > .5f)
            stats.IncreaseBarrelCooldown(basis.barrelCooldown * (1f / Rate(level - 1) - 1f / Rate(level - 2)));

        // Round the cumulative bonus so fractional hull points carry across levels.
        int Hull(int gained) => Mathf.RoundToInt(basis.maxHealth * .02f * gained);
        int health = stats.currentHealth;
        int extra = Hull(level - 1) - Hull(level - 2);
        if (extra > 0) stats.IncreaseMaxHealth(extra);
        int heal = Mathf.RoundToInt(stats.maxHealth * .05f);
        stats.currentHealth = Mathf.Min(stats.maxHealth, health + heal);
        summary.Add(level, primary, extra, stats.currentHealth - health);
    }
}
