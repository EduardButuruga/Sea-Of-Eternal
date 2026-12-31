using System;

// Read the current voyage values without copying them into another mutable stat store.
public readonly struct CannonStats
{
    public readonly float Damage, Interval, Speed, CriticalChance, CriticalMultiplier;
    public readonly int ShotsPerSide;

    public CannonStats(ShipStats ship, WeaponKind kind, Ammo ammo = Ammo.None)
    {
        if (kind != WeaponKind.HandCannon && kind != WeaponKind.DoubleCannon)
            throw new ArgumentOutOfRangeException(nameof(kind));
        bool manual = kind == WeaponKind.HandCannon;
        Damage = (manual ? ship.HandCannonDamage : ship.damage) * ship.dmgMultiplier;
        Interval = 1f / (manual ? ship.HandCannonAttackSpeed : ship.attackSpeed);
        if ((ammo & Ammo.CursedAmmo) != 0)
        {
            Damage *= 2;
            Interval /= .7f;
        }
        Speed = manual ? ship.HandCannonCannonballSpeed : ship.cannonballSpeed;
        CriticalChance = manual ? ship.HandCannonCriticalStrikeChance : ship.criticalStrikeChance;
        CriticalMultiplier = manual ? ship.HandCannonCriticalDamageMultiplier : ship.criticalDamageMultiplier;
        ShotsPerSide = manual ? 1 : ship.bulletsPerSide;
    }

    public float HitDamage(bool critical) => critical ? Damage * CriticalMultiplier : Damage;
    public float Spread(int index) => ShotsPerSide > 1 ? -30f + index * (60f / (ShotsPerSide - 1)) : 0f;
}

public readonly struct BarrelStats
{
    public readonly float Damage, Radius, Cooldown;

    public BarrelStats(ShipStats ship)
    {
        Damage = ship.BarrelDamage * ship.dmgMultiplier;
        Radius = ship.BarrelExplosionRadius;
        Cooldown = ship.barrelCooldown;
    }
}

public readonly struct HarpoonStats
{
    public readonly float LaunchSpeed, ReturnSpeed, Reach;

    public HarpoonStats(ShipStats ship)
    {
        LaunchSpeed = ship.launchSpeed;
        ReturnSpeed = ship.returnSpeed;
        Reach = ship.maxDistance;
    }
}
