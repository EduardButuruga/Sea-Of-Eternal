// A snapshot for one attack. Later sales affect new attacks, never an in-flight shot.
public readonly struct CannonBuild
{
    public readonly Ammo Items;
    public readonly bool Explosive, Rapid, Piercing, Incendiary, Fragmentation, Implosion;
    public readonly bool Meteor, Volcanic, Apocalypse;
    public CannonBuild(WeaponEvolution state, Ammo items)
    {
        Items = items;
        bool main = state?.Primary == WeaponKind.HandCannon;
        Explosive = main && state.Branch == 0;
        Rapid = main && state.Branch == 1;
        Piercing = main && state.Branch == 2;
        Incendiary = main && state.Specialization == 0;
        Fragmentation = main && state.Specialization == 1;
        Implosion = main && state.Specialization == 2;
        Meteor = main && state.Legendary == 0;
        Volcanic = main && state.Legendary == 1;
        Apocalypse = main && state.Legendary == 2;
    }

    public bool Has(Ammo mask) => (Items & mask) == mask;
    public float Radius => Has(Ammo.Gunpowder) ? 1.3f : 1;
    public float FireDamage => Has(Ammo.BurningOil) ? 1.25f : 1;
    public int Shards => Fragmentation ? (FragmentationCombo ? 5 : 4) : 0;
    public float Pull => Vortex ? 1.4f : 1;
    public bool BlastWave => Explosive && Has(Ammo.Gunpowder);
    public bool Minigun => Rapid && Has(Ammo.LuckyBullet);
    public float PrimarySpeed(float speed) => RailShot ? speed * 2.5f : speed;
    public float Damage(float damage) => Minigun ? damage * .5f : RailShot ? damage + 5 : damage;
    public float FireRateMultiplier => Minigun ? 3.5f : Rapid ? 1.25f : 1f;
    public float Interval(float interval) => interval / FireRateMultiplier;
    public float LavaTickMultiplier => Eruption ? .19f : .22f;
    public float ProjectileScale => Minigun ? .5f : 1;
    public float ShardMultiplier => FragmentationCombo ? .3f : .45f;
    public bool StopsAfter(int hits, int normalLimit) => !RailShot && hits >= normalLimit + (Piercing ? 3 : 0);
    public float PierceMultiplier(int previousHits) => Piercing ? 1f + .1f * UnityEngine.Mathf.Clamp(previousHits, 0, 4) : 1f;
    public bool BleedsOnHit => (Explosive || Apocalypse) && Has(Ammo.BloodPowder);
    public bool RailShot => Piercing && Has(Ammo.CursedAmmo);
    public bool Wildfire => Incendiary && Has(Ammo.BurningOil);
    public bool FragmentationCombo => Fragmentation && Has(Ammo.Splitter);
    public bool Vortex => Implosion && Has(Ammo.MagneticCore);
    public bool Aftershock => Meteor && Has(Ammo.HeavyShot);
    public bool Eruption => Volcanic && Has(Ammo.HotChamber);
    public bool PowderTrail => Apocalypse && Has(Ammo.BloodPowder);
    public bool FirestormShards => Fragmentation && Has(Ammo.BurningOil | Ammo.Splitter);

    public static bool Compatible(Ammo item, WeaponEvolution state, bool barrels, bool cannons = true)
    {
        var build = new CannonBuild(state, Ammo.None);
        return item switch
        {
            Ammo.Gunpowder or Ammo.BloodPowder => barrels || build.Explosive || build.Meteor || build.Apocalypse,
            Ammo.BurningOil => (barrels && new BarrelBuild(state, Ammo.None).Fire) || build.Incendiary || build.Volcanic || build.Fragmentation || build.Apocalypse,
            Ammo.CursedAmmo or Ammo.LuckyBullet => cannons,
            Ammo.MagneticCore => build.Implosion,
            Ammo.Splitter => build.Fragmentation,
            _ => true
        };
    }
}
