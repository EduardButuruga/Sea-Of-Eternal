using UnityEngine;

public static class LevelBonuses
{
    public static void Apply(PlayerStats stats, int level, ShipStat? primary)
    {
        var basis = stats.PermanentValues;
        float DamageRate(ShipStat weapon) => level % 5 == 0 && weapon == primary ? .08f : .03f;
        stats.IncreaseHandCannonDamage(basis.HandCannonDamage * DamageRate(ShipStat.HandCannonDamage));
        stats.IncreaseDoubleCannonDamage(basis.damage * DamageRate(ShipStat.DoubleCannonDamage));
        stats.IncreaseBarrelDamage(basis.BarrelDamage * DamageRate(ShipStat.BarrelDamage));
        stats.IncreaseHandCannonAttackSpeed(basis.HandCannonAttackSpeed * .01f);
        stats.IncreaseDoubleCannonAttackSpeed(basis.attackSpeed * .01f);

        // Convert the cumulative rate increase into seconds between barrel launches.
        float Rate(int gained) => 1f + .01f * gained;
        if (basis.barrelCooldown > .5f)
            stats.IncreaseBarrelCooldown(basis.barrelCooldown * (1f / Rate(level - 1) - 1f / Rate(level - 2)));

        // Round the cumulative bonus so fractional hull points carry across levels.
        int Hull(int gained) => Mathf.RoundToInt(basis.maxHealth * .02f * gained);
        int health = stats.currentHealth;
        int extra = Hull(level - 1) - Hull(level - 2);
        if (extra > 0) stats.IncreaseMaxHealth(extra);
        int heal = Mathf.RoundToInt(stats.maxHealth * .05f);
        stats.currentHealth = Mathf.Min(stats.maxHealth, health + heal);
    }
}
