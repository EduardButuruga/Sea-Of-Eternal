using UnityEngine;

public enum GearSlot { Hull, Sails, Anchor, Ammunition }
public enum GearGroup { Ship, HandCannon, Broadside, Barrel, Harpoon, Musketeers }

[System.Flags]
public enum Ammo : long
{
    None = 0, HeavyShot = 1, HotChamber = 2, Gunpowder = 4, BurningOil = 8,
    Splitter = 16, MagneticCore = 32, BloodPowder = 64, LuckyBullet = 128, CursedAmmo = 256,
    IronSalvo = 1 << 9, DeckDrill = 1 << 10, Rangefinder = 1 << 11, Shattershot = 1 << 12,
    Crossfire = 1 << 13, TwinSights = 1 << 14, SplinterShells = 1 << 15, ChainLoader = 1 << 16,
    PortsideBattery = 1 << 17, LeviathanSalvo = 1 << 18,
    WideCask = 1 << 19, FireOil = 1 << 20, PitchSeal = 1 << 21, QuickRack = 1 << 22,
    EmberDrum = 1 << 23, DeepCharge = 1 << 24, DoomsdayKeg = 1 << 25, VolcanicResin = 1 << 26,
    RedTide = 1 << 27, ShortWick = 1 << 28, BlastRings = 1 << 29,
    GrapplingClaw = 1L << 30, CopperSpool = 1L << 31, TwinPulley = 1L << 32, SteelCable = 1L << 33,
    LongLine = 1L << 34, ReturnSpring = 1L << 35, WhalersGear = 1L << 36, PoseidonsFork = 1L << 37,
    AbyssalLine = 1L << 38,
    LongRifle = 1L << 39,
    PowderPouch = 1L << 40,
    HauntedCoin = 1L << 41,
    Spyglass = 1L << 42,
    DrillManual = 1L << 43,
    SilverBullets = 1L << 44,
    RoyalSeal = 1L << 45,
    WarDrum = 1L << 46,
    GhostLantern = 1L << 47
}

public sealed class MerchantItem
{
    public readonly GearGroup Group;
    public readonly string Name;
    public readonly int Price;
    public readonly string Description;
    public readonly Ammo Modifier;
    public GearSlot Slot => Group switch
    {
        GearGroup.Harpoon => GearSlot.Anchor,
        GearGroup.Ship => effects[0].stat switch
        {
            ShipStat.MoveSpeed or ShipStat.XpMultiplier => GearSlot.Sails,
            ShipStat.PickupRadius or ShipStat.Luck => GearSlot.Anchor,
            ShipStat.DmgMultiplier when !Unique => GearSlot.Ammunition,
            _ => GearSlot.Hull
        },
        _ => GearSlot.Ammunition
    };

    // Fitting is optional. Purchase effects and combo flags remain attached to cargo.
    public (ShipStat stat, float amount, string label) Fitting => Slot switch
    {
        GearSlot.Hull when Price >= 70 => (ShipStat.LifeRegen, 1, "+1 HP/s"),
        GearSlot.Hull => (ShipStat.Armor, 1, "+1 armor"),
        GearSlot.Sails when Price >= 50 => (ShipStat.XpMultiplier, .1f, "+0.10 XP multiplier"),
        GearSlot.Sails => (ShipStat.MoveSpeed, 1, "+1 speed"),
        GearSlot.Anchor when Price >= 50 => (ShipStat.Luck, 3, "+3 luck"),
        GearSlot.Anchor => (ShipStat.PickupRadius, 1, "+1 pickup radius"),
        GearSlot.Ammunition when Price >= 60 => (ShipStat.DmgMultiplier, .08f, "+0.08 damage multiplier"),
        _ => (ShipStat.DmgMultiplier, .05f, "+0.05 damage multiplier")
    };

    public bool IsAmmo => effects.Length == 0;
    public bool Unique => effects.Length > 1 && effects[1].stat == ShipStat.DamageTaken;
    private readonly (ShipStat stat, int amount)[] effects;

    public string Category => IsAmmo ? "Ammunition" : Group switch
    {
        GearGroup.HandCannon => "Hand cannon",
        GearGroup.Broadside => "Side cannons",
        _ => Group.ToString()
    };

    private MerchantItem(GearGroup group, string name, int price, ShipStat first, int a,
        ShipStat second = default, int b = 0, ShipStat third = default, int c = 0, Ammo modifier = Ammo.None)
    {
        Group = group;
        Name = name;
        Price = price;
        Modifier = modifier;
        effects = c != 0 ? new[] { (first,a), (second,b), (third,c) } :
                  b != 0 ? new[] { (first,a), (second,b) } : new[] { (first,a) };
        Description = string.Join("   /   ", System.Array.ConvertAll(effects, e => Describe(e.stat, e.amount)));
    }

    private MerchantItem(Ammo modifier, string name, int price, string description)
    {
        Group = GearGroup.HandCannon;
        Modifier = modifier;
        Name = name;
        Price = price;
        Description = description;
        effects = System.Array.Empty<(ShipStat, int)>();
    }

    private static string Describe(ShipStat stat, int value)
    {
        string percent = (value > 0 ? "+" : "") + value + "% ";
        return stat switch
        {
            ShipStat.MusketRange => percent + "firing range",
            ShipStat.MusketReload => percent + "reload time",
            ShipStat.MusketDetection => percent + "detection range",
            ShipStat.MusketFinish => percent + "damage below 30% HP",
            ShipStat.MusketBoss => percent + "boss damage",
            ShipStat.MusketClose => percent + "damage within 5 units",
            ShipStat.MusketCount => "+1 musketeer (max 10)",
            ShipStat.MaxHealth => percent + "max HP",
            ShipStat.DmgMultiplier => percent + "all damage",
            ShipStat.DamageTaken => percent + "damage taken",
            ShipStat.MoveSpeed => percent + "move speed",
            ShipStat.XpMultiplier => percent + "XP",
            ShipStat.PickupRadius => percent + "pickup radius",
            ShipStat.LifeRegen => $"+{value} HP/s",
            ShipStat.Luck => $"+{value} luck",
            ShipStat.Armor => $"+{value} armor",
            ShipStat.HandCannonAttackSpeed or ShipStat.DoubleCannonAttackSpeed or ShipStat.MusketRate => percent + "fire rate",
            ShipStat.HandCannonCannonballSpeed or ShipStat.DoubleCannonCannonballSpeed => percent + "shot speed",
            ShipStat.HandCannonCriticalStrikeChance or ShipStat.DoubleCannonCriticalStrikeChance or ShipStat.MusketCrit => $"+{value}% crit chance",
            ShipStat.HandCannonCriticalDamageMultiplier or ShipStat.DoubleCannonCriticalDamageMultiplier or ShipStat.MusketMultiplier => $"+{value / 100f:0.##}x crit damage",
            ShipStat.DoubleCannonBulletsPerSide => $"+{value} shot per side",
            ShipStat.BarrelExplosionRadius => percent + "blast radius",
            ShipStat.BarrelCooldown => percent + "cooldown",
            ShipStat.LaunchSpeed => percent + "launch speed",
            ShipStat.ReturnSpeed => percent + "return speed",
            ShipStat.MaxDistance => percent + "reach",
            _ => percent + "damage"
        };
    }

    // Convert percentages to fixed deltas at purchase so replay uses the same amounts.
    private static float Delta(PlayerStats p, ShipStat stat, int value)
    {
        float fraction = value / 100f;
        return stat switch
        {
            ShipStat.MusketCount => Mathf.Min(value, 10 - p.musketCount),
            ShipStat.MusketRange => p.musketRange * fraction,
            ShipStat.MusketDetection => p.musketDetection * fraction,
            ShipStat.MusketDamage => p.musketDamage * fraction,
            ShipStat.MusketRate => Mathf.Clamp(p.musketRate * fraction, 1 - p.musketRate, 15 - p.musketRate),
            ShipStat.MusketReload => Mathf.Max(.45f - p.musketReload, p.musketReload * fraction),
            ShipStat.MusketCrit => Mathf.Min(1 - p.musketCrit, fraction),
            ShipStat.MusketMultiplier or ShipStat.MusketBoss or ShipStat.MusketFinish or ShipStat.MusketClose => fraction,
            ShipStat.MaxHealth => Mathf.RoundToInt(p.maxHealth * fraction),
            ShipStat.DmgMultiplier => p.dmgMultiplier * fraction,
            ShipStat.DamageTaken => p.DamageTakenMultiplier * fraction,
            ShipStat.MoveSpeed => p.moveSpeed * fraction,
            ShipStat.XpMultiplier => p.xpMultiplier * fraction,
            ShipStat.PickupRadius => p.pickupRadius * fraction,
            ShipStat.HandCannonDamage => p.HandCannonDamage * fraction,
            ShipStat.HandCannonAttackSpeed => p.HandCannonAttackSpeed * fraction,
            ShipStat.HandCannonCannonballSpeed => p.HandCannonCannonballSpeed * fraction,
            ShipStat.DoubleCannonDamage => p.damage * fraction,
            ShipStat.DoubleCannonAttackSpeed => p.attackSpeed * fraction,
            ShipStat.DoubleCannonCannonballSpeed => p.cannonballSpeed * fraction,
            ShipStat.BarrelDamage => p.BarrelDamage * fraction,
            ShipStat.BarrelExplosionRadius => p.BarrelExplosionRadius * fraction,
            ShipStat.BarrelCooldown => Mathf.Min(0, Mathf.Max(.5f - p.barrelCooldown, p.barrelCooldown * fraction)),
            ShipStat.LaunchSpeed => p.launchSpeed * fraction,
            ShipStat.ReturnSpeed => p.returnSpeed * fraction,
            ShipStat.MaxDistance => p.maxDistance * fraction,
            ShipStat.HandCannonCriticalStrikeChance => Mathf.Min(1 - p.HandCannonCriticalStrikeChance, fraction),
            ShipStat.DoubleCannonCriticalStrikeChance => Mathf.Min(1 - p.criticalStrikeChance, fraction),
            ShipStat.HandCannonCriticalDamageMultiplier or ShipStat.DoubleCannonCriticalDamageMultiplier => fraction,
            _ => value
        };
    }

    public bool CanApply(PlayerStats stats)
    {
        if (Unique && stats.DamageTakenMultiplier > 1) return false;
        foreach (var e in effects)
            if (Delta(stats, e.stat, e.amount) == 0) return false;
        return true;
    }

    public StatBonus[] Apply(PlayerStats stats)
    {
        return System.Array.ConvertAll(effects, e =>
            stats.AddBonus(e.stat, Delta(stats, e.stat, e.amount), BonusSource.Equipment));
    }

    public static readonly MerchantItem[] Catalog =
    {
        // Ship
        new(GearGroup.Ship, "Steel Heart", 45, ShipStat.MaxHealth, 20),
        new(GearGroup.Ship, "Silver Cannons", 60, ShipStat.DmgMultiplier, 20),
        new(GearGroup.Ship, "Glass Ship", 225, ShipStat.DmgMultiplier, 500, ShipStat.DamageTaken, 500),
        new(GearGroup.Ship, "Iron Keel", 50, ShipStat.Armor, 2),
        new(GearGroup.Ship, "Windcatcher", 35, ShipStat.MoveSpeed, 15),
        new(GearGroup.Ship, "Lucky Compass", 40, ShipStat.Luck, 5),
        new(GearGroup.Ship, "Salvage Net", 30, ShipStat.PickupRadius, 25),
        new(GearGroup.Ship, "Captain's Log", 55, ShipStat.XpMultiplier, 15),
        new(GearGroup.Ship, "Ship's Surgeon", 75, ShipStat.LifeRegen, 1),
        new(GearGroup.Ship, "Oak Plating", 52, ShipStat.MaxHealth, 10, ShipStat.Armor, 1),
        new(GearGroup.Ship, "Trade Winds", 40, ShipStat.MoveSpeed, 10, ShipStat.PickupRadius, 15),
        new(GearGroup.Ship, "Corsair Flag", 65, ShipStat.DmgMultiplier, 12, ShipStat.MoveSpeed, 10),
        new(GearGroup.Ship, "Sunken Idol", 60, ShipStat.Luck, 3, ShipStat.XpMultiplier, 10),
        new(GearGroup.Ship, "Fortress Hull", 98, ShipStat.MaxHealth, 30, ShipStat.Armor, 2),
        new(GearGroup.Ship, "Phoenix Figurehead", 120, ShipStat.LifeRegen, 1, ShipStat.MaxHealth, 15),

        // HandCannon
        new(GearGroup.HandCannon, "Heavy Shot", 35, ShipStat.HandCannonDamage, 20, modifier: Ammo.HeavyShot),
        new(GearGroup.HandCannon, "Quick Fuse", 40, ShipStat.HandCannonAttackSpeed, 15),
        new(GearGroup.HandCannon, "Polished Bore", 25, ShipStat.HandCannonCannonballSpeed, 25),
        new(GearGroup.HandCannon, "Eagle Eye", 38, ShipStat.HandCannonCriticalStrikeChance, 6),
        new(GearGroup.HandCannon, "Razor Shot", 40, ShipStat.HandCannonCriticalDamageMultiplier, 30),
        new(GearGroup.HandCannon, "Brass Sight", 45, ShipStat.HandCannonCriticalStrikeChance, 4, ShipStat.HandCannonCannonballSpeed, 15),
        new(GearGroup.HandCannon, "Hot Chamber", 55, ShipStat.HandCannonAttackSpeed, 10, ShipStat.HandCannonDamage, 12, modifier: Ammo.HotChamber),
        new(GearGroup.HandCannon, "Gunner's Gloves", 48, ShipStat.HandCannonAttackSpeed, 12, ShipStat.HandCannonCannonballSpeed, 15),
        new(GearGroup.HandCannon, "Black Powder", 60, ShipStat.HandCannonDamage, 25, ShipStat.HandCannonCannonballSpeed, 10),
        new(GearGroup.HandCannon, "Diamond Core", 65, ShipStat.HandCannonDamage, 15, ShipStat.HandCannonCriticalDamageMultiplier, 35),
        new(GearGroup.HandCannon, "Deadeye", 80, ShipStat.HandCannonCriticalStrikeChance, 9, ShipStat.HandCannonCriticalDamageMultiplier, 30),
        new(GearGroup.HandCannon, "Twin Flint", 85, ShipStat.HandCannonAttackSpeed, 30),
        new(GearGroup.HandCannon, "Storm Barrel", 85, ShipStat.HandCannonDamage, 35, ShipStat.HandCannonCannonballSpeed, 20),
        new(GearGroup.HandCannon, "Royal Primer", 99, ShipStat.HandCannonAttackSpeed, 20, ShipStat.HandCannonCriticalStrikeChance, 7),
        new(GearGroup.HandCannon, "Kraken's Eye", 130, ShipStat.HandCannonDamage, 40, ShipStat.HandCannonCriticalStrikeChance, 10),

        // Broadside
        new(GearGroup.Broadside, "Iron Salvo", 35, ShipStat.DoubleCannonDamage, 18, modifier: Ammo.IronSalvo),
        new(GearGroup.Broadside, "Deck Drill", 35, ShipStat.DoubleCannonAttackSpeed, 15, modifier: Ammo.DeckDrill),
        new(GearGroup.Broadside, "Sea Dart", 24, ShipStat.DoubleCannonCannonballSpeed, 25),
        new(GearGroup.Broadside, "Rangefinder", 40, ShipStat.DoubleCannonCriticalStrikeChance, 6, modifier: Ammo.Rangefinder),
        new(GearGroup.Broadside, "Shattershot", 40, ShipStat.DoubleCannonCriticalDamageMultiplier, 30, modifier: Ammo.Shattershot),
        new(GearGroup.Broadside, "Light Carriage", 47, ShipStat.DoubleCannonCannonballSpeed, 15, ShipStat.DoubleCannonAttackSpeed, 10),
        new(GearGroup.Broadside, "Crossfire", 60, ShipStat.DoubleCannonDamage, 15, ShipStat.DoubleCannonAttackSpeed, 10, modifier: Ammo.Crossfire),
        new(GearGroup.Broadside, "Twin Sights", 54, ShipStat.DoubleCannonCannonballSpeed, 20, ShipStat.DoubleCannonCriticalStrikeChance, 4, modifier: Ammo.TwinSights),
        new(GearGroup.Broadside, "Splinter Shells", 65, ShipStat.DoubleCannonDamage, 15, ShipStat.DoubleCannonCriticalDamageMultiplier, 30, modifier: Ammo.SplinterShells),
        new(GearGroup.Broadside, "Marksman's Bell", 70, ShipStat.DoubleCannonCriticalStrikeChance, 7, ShipStat.DoubleCannonCriticalDamageMultiplier, 30),
        new(GearGroup.Broadside, "Chain Loader", 75, ShipStat.DoubleCannonAttackSpeed, 25, modifier: Ammo.ChainLoader),
        new(GearGroup.Broadside, "Fleet Guns", 85, ShipStat.DoubleCannonDamage, 30, ShipStat.DoubleCannonCannonballSpeed, 15),
        new(GearGroup.Broadside, "Portside Battery", 125, ShipStat.DoubleCannonBulletsPerSide, 1, modifier: Ammo.PortsideBattery),
        new(GearGroup.Broadside, "Admiral's Order", 105, ShipStat.DoubleCannonAttackSpeed, 20, ShipStat.DoubleCannonCriticalStrikeChance, 8),
        new(GearGroup.Broadside, "Leviathan Salvo", 165, ShipStat.DoubleCannonBulletsPerSide, 1, ShipStat.DoubleCannonDamage, 15, modifier: Ammo.LeviathanSalvo),

        // Barrel
        new(GearGroup.Barrel, "Dry Powder", 32, ShipStat.BarrelDamage, 20),
        new(GearGroup.Barrel, "Wide Cask", 35, ShipStat.BarrelExplosionRadius, 15, modifier: Ammo.WideCask),
        new(GearGroup.Barrel, "Short Wick", 38, ShipStat.BarrelCooldown, -10, modifier: Ammo.ShortWick),
        new(GearGroup.Barrel, "Pitch Seal", 44, ShipStat.BarrelDamage, 15, ShipStat.BarrelExplosionRadius, 8, modifier: Ammo.PitchSeal),
        new(GearGroup.Barrel, "Quick Rack", 48, ShipStat.BarrelCooldown, -8, ShipStat.BarrelExplosionRadius, 10, modifier: Ammo.QuickRack),
        new(GearGroup.Barrel, "Spark Wheel", 52, ShipStat.BarrelDamage, 12, ShipStat.BarrelCooldown, -10),
        new(GearGroup.Barrel, "Fire Oil", 56, ShipStat.BarrelDamage, 35, modifier: Ammo.FireOil),
        new(GearGroup.Barrel, "Blast Rings", 62, ShipStat.BarrelExplosionRadius, 25, modifier: Ammo.BlastRings),
        new(GearGroup.Barrel, "Powder Hoist", 65, ShipStat.BarrelCooldown, -18),
        new(GearGroup.Barrel, "Deep Charge", 75, ShipStat.BarrelDamage, 30, ShipStat.BarrelExplosionRadius, 12, modifier: Ammo.DeepCharge),
        new(GearGroup.Barrel, "Ember Drum", 80, ShipStat.BarrelDamage, 25, ShipStat.BarrelCooldown, -15, modifier: Ammo.EmberDrum),
        new(GearGroup.Barrel, "Thunder Cask", 88, ShipStat.BarrelExplosionRadius, 20, ShipStat.BarrelCooldown, -12),
        new(GearGroup.Barrel, "Volcanic Resin", 95, ShipStat.BarrelDamage, 55, modifier: Ammo.VolcanicResin),
        new(GearGroup.Barrel, "Red Tide", 115, ShipStat.BarrelDamage, 40, ShipStat.BarrelExplosionRadius, 20, modifier: Ammo.RedTide),
        new(GearGroup.Barrel, "Doomsday Keg", 140, ShipStat.BarrelDamage, 55, ShipStat.BarrelCooldown, -20, modifier: Ammo.DoomsdayKeg),

        // Harpoon
        new(GearGroup.Harpoon, "Spring Bolt", 24, ShipStat.LaunchSpeed, 20),
        new(GearGroup.Harpoon, "Reel Grease", 25, ShipStat.ReturnSpeed, 20),
        new(GearGroup.Harpoon, "Long Line", 25, ShipStat.MaxDistance, 20, modifier: Ammo.LongLine),
        new(GearGroup.Harpoon, "Whalebone Shaft", 35, ShipStat.LaunchSpeed, 15, ShipStat.MaxDistance, 10),
        new(GearGroup.Harpoon, "Twin Pulley", 36, ShipStat.ReturnSpeed, 15, ShipStat.MaxDistance, 10, modifier: Ammo.TwinPulley),
        new(GearGroup.Harpoon, "Steel Cable", 40, ShipStat.LaunchSpeed, 15, ShipStat.ReturnSpeed, 15, modifier: Ammo.SteelCable),
        new(GearGroup.Harpoon, "Flying Hook", 42, ShipStat.LaunchSpeed, 35),
        new(GearGroup.Harpoon, "Return Spring", 42, ShipStat.ReturnSpeed, 35, modifier: Ammo.ReturnSpring),
        new(GearGroup.Harpoon, "Silk Rope", 45, ShipStat.MaxDistance, 35),
        new(GearGroup.Harpoon, "Grappling Claw", 52, ShipStat.LaunchSpeed, 25, ShipStat.MaxDistance, 15, modifier: Ammo.GrapplingClaw),
        new(GearGroup.Harpoon, "Salvager's Winch", 54, ShipStat.ReturnSpeed, 25, ShipStat.MaxDistance, 15),
        new(GearGroup.Harpoon, "Copper Spool", 60, ShipStat.LaunchSpeed, 25, ShipStat.ReturnSpeed, 25, modifier: Ammo.CopperSpool),
        new(GearGroup.Harpoon, "Abyssal Line", 69, ShipStat.MaxDistance, 40, ShipStat.ReturnSpeed, 20, modifier: Ammo.AbyssalLine),
        new(GearGroup.Harpoon, "Whaler's Gear", 72, ShipStat.LaunchSpeed, 35, ShipStat.ReturnSpeed, 25, modifier: Ammo.WhalersGear),
        new(GearGroup.Harpoon, "Poseidon's Fork", 92, ShipStat.LaunchSpeed, 30, ShipStat.ReturnSpeed, 30, ShipStat.MaxDistance, 25, modifier: Ammo.PoseidonsFork),
        // Musketeers, IDs 76–90
        new(GearGroup.Musketeers, "Long Rifle", 35, ShipStat.MusketRange, 15, modifier: Ammo.LongRifle),
        new(GearGroup.Musketeers, "Powder Pouch", 36, ShipStat.MusketReload, -10, modifier: Ammo.PowderPouch),
        new(GearGroup.Musketeers, "Haunted Coin", 40, ShipStat.MusketCrit, 5, modifier: Ammo.HauntedCoin),
        new(GearGroup.Musketeers, "Spyglass", 32, ShipStat.MusketDetection, 20, modifier: Ammo.Spyglass),
        new(GearGroup.Musketeers, "Drill Manual", 42, ShipStat.MusketRate, 12, modifier: Ammo.DrillManual),
        new(GearGroup.Musketeers, "Silver Bullets", 46, ShipStat.MusketDamage, 15, modifier: Ammo.SilverBullets),
        new(GearGroup.Musketeers, "Royal Seal", 48, ShipStat.MusketMultiplier, 25, modifier: Ammo.RoyalSeal),
        new(GearGroup.Musketeers, "War Drum", 54, ShipStat.MusketRate, 15, modifier: Ammo.WarDrum),
        new(GearGroup.Musketeers, "Ghost Lantern", 50, ShipStat.MusketFinish, 20, modifier: Ammo.GhostLantern),
        new(GearGroup.Musketeers, "Bayonet", 45, ShipStat.MusketClose, 25),
        new(GearGroup.Musketeers, "Lead Ball", 52, ShipStat.MusketDamage, 20, ShipStat.MusketRate, -5),
        new(GearGroup.Musketeers, "Bandolier", 58, ShipStat.MusketReload, -15),
        new(GearGroup.Musketeers, "Crow's Nest", 68, ShipStat.MusketRange, 10, ShipStat.MusketCrit, 5),
        new(GearGroup.Musketeers, "Veteran's Badge", 72, ShipStat.MusketBoss, 20),
        new(GearGroup.Musketeers, "Captain's Whistle", 125, ShipStat.MusketCount, 1),
        // IDs 91–97
        new(Ammo.Gunpowder, "Gunpowder", 45, "+30% explosion radius"),
        new(Ammo.BurningOil, "Burning Oil", 50, "+25% fire damage"),
        new(Ammo.Splitter, "Splitter", 60, "5 shards with impact effects at 30% damage"),
        new(Ammo.MagneticCore, "Magnetic Core", 55, "+40% pull strength"),
        new(Ammo.BloodPowder, "Blood Powder", 65, "3s bleed on explosions and Apocalypse hits"),
        new(Ammo.LuckyBullet, "Lucky Bullet", 55, "10% chance to fire an extra shot"),
        new(Ammo.CursedAmmo, "Cursed Ammo", 85, "+100% projectile damage / -30% fire rate"),
    };
}
