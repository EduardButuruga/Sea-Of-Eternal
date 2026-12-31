using UnityEngine;

public enum CardRarity { Common, Rare, Epic, Legendary }
public enum CardCategory { HandCannon, DoubleCannon, Barrel, OverallStats, Musketeers }

[CreateAssetMenu(fileName = "NewCard", menuName = "Card")]
public class Card : ScriptableObject
{
    public string cardName;
    public string description;
    public float effect;
    public CardRarity rarity;
    public bool IsDemonic => name == "demonic";
    public string RarityLabel => IsDemonic ? "Demonic" : rarity.ToString();
    public Sprite icon;
    public CardCategory category;

    public string Target => category switch
    {
        CardCategory.HandCannon => "Hand cannon",
        CardCategory.DoubleCannon => "Side cannons",
        CardCategory.Musketeers => "Musketeers",
        CardCategory.Barrel => "Barrels",
        _ => "Ship"
    };

    // The preview and the applied bonuses share the same amounts, including demonic costs.
    private readonly struct Change
    {
        public readonly ShipStat Stat;
        public readonly float Amount;
        private readonly string label;
        private readonly float before;

        public Change(ShipStat stat, string label, float before, float amount)
        {
            Stat = stat;
            this.label = label;
            this.before = before;
            Amount = amount;
        }

        public override string ToString()
        {
            float after = before + Amount;
            return Stat switch
            {
                ShipStat.DoubleCannonCriticalStrikeChance or ShipStat.HandCannonCriticalStrikeChance or ShipStat.MusketCrit
                    => $"{label}  {before * 100:0.#}% to {Mathf.Min(1, after) * 100:0.#}%",
                ShipStat.MaxHealth => $"{label}  {before} to {Mathf.Max(1, after)}",
                ShipStat.MoveSpeed => $"{label}  {before:0.##} to {Mathf.Max(3, after):0.##}",
                ShipStat.MusketReload => $"{label}  {before:0.##}s to {Mathf.Max(.45f, after):0.##}s",
                ShipStat.BarrelCooldown => $"{label}  {before:0.##}s to {Mathf.Max(.5f, after):0.##}s",
                _ => $"{label}  {before:0.##} to {after:0.##}"
            };
        }
    }

    private Change Primary(PlayerStats p) => cardName switch
    {
        "Rifle Drill" => new(ShipStat.MusketDamage, "Damage", p.musketDamage, effect),
        "Quick Hands" => new(ShipStat.MusketReload, "Reload", p.musketReload, -effect),
        "Sharpshooter" => new(ShipStat.MusketCrit, "Crit chance", p.musketCrit, effect),
        "Reinforcements" => new(ShipStat.MusketCount, "Crew", p.musketCount, effect),
        "Stone Skin" or "Painful Tastes" => new(ShipStat.Armor, "Armor", p.armor, effect),
        "Barrel Mania" => new(ShipStat.BarrelCooldown, "Cooldown", p.barrelCooldown, -effect),
        "Barrel DMG" => new(ShipStat.BarrelDamage, "Damage", p.BarrelDamage, effect),
        "Bomba Range" => new(ShipStat.BarrelExplosionRadius, "Blast radius", p.BarrelExplosionRadius, effect),
        "Huge Cannons" or "Hell Cannons" => new(ShipStat.DmgMultiplier, "Damage multiplier", p.dmgMultiplier, effect),
        "Polished pipe" => new(ShipStat.DoubleCannonAttackSpeed, "Fire rate", p.attackSpeed, effect),
        "Ball Speed" => new(ShipStat.DoubleCannonCannonballSpeed, "Shot speed", p.cannonballSpeed, effect),
        "Multi Cannon" => new(ShipStat.DoubleCannonBulletsPerSide, "Shots per side", p.bulletsPerSide, (int)effect),
        "Fine pipe" => new(ShipStat.DoubleCannonCriticalStrikeChance, "Crit chance", p.criticalStrikeChance, effect),
        "Ship Destroyer" => new(ShipStat.DoubleCannonCriticalDamageMultiplier, "Crit multiplier", p.criticalDamageMultiplier, effect),
        "Sharp Eyes" => new(ShipStat.DoubleCannonDamage, "Damage", p.damage, effect),
        "FASTERRR" => new(ShipStat.HandCannonAttackSpeed, "Fire rate", p.HandCannonAttackSpeed, effect),
        "XLR8" => new(ShipStat.HandCannonCannonballSpeed, "Shot speed", p.HandCannonCannonballSpeed, effect),
        "Fire balls" => new(ShipStat.HandCannonCriticalStrikeChance, "Crit chance", p.HandCannonCriticalStrikeChance, effect),
        "Heavy Balls" => new(ShipStat.HandCannonCriticalDamageMultiplier, "Crit multiplier", p.HandCannonCriticalDamageMultiplier, effect),
        "OneManArmy" => new(ShipStat.HandCannonDamage, "Damage", p.HandCannonDamage, effect),
        "Scorbut Imunity" or "Hell Gambler" => new(ShipStat.MaxHealth, "Max HP", p.maxHealth, (int)effect),
        "Quicksilver" or "Blood Bag" => new(ShipStat.LifeRegen, "HP per second", p.lifeRegen, (int)effect),
        "Rabbit's Paw" or "Lucky Pact" => new(ShipStat.Luck, "Luck", p.luck, effect),
        "HyperEngine" or "IShowSpeed" => new(ShipStat.MoveSpeed, "Speed", p.moveSpeed, effect),
        "Fast Learner" or "Black Magic" => new(ShipStat.XpMultiplier, "XP multiplier", p.xpMultiplier, effect),
        _ => default
    };

    private System.Collections.Generic.IEnumerable<Change> Changes(PlayerStats p)
    {
        yield return Primary(p);
        if (cardName is "Painful Tastes" or "Hell Cannons" or "Lucky Pact" or "IShowSpeed" or "Black Magic")
            yield return new Change(ShipStat.MaxHealth, "Max HP", p.maxHealth, cardName == "Black Magic" ? -40 : -20);
        if (cardName is "Hell Cannons" or "Blood Bag" or "Black Magic")
            yield return new Change(ShipStat.MoveSpeed, "Speed", p.moveSpeed, -40);
        if (cardName == "Hell Gambler")
            yield return new Change(ShipStat.Luck, "Luck", p.luck, -150);
    }

    public string Preview(PlayerStats stats) => string.Join("\n", Changes(stats));

    public bool CanApply(PlayerStats stats)
    {
        if (!stats || !stats.InVoyage || stats.currentHealth <= 0) return false;
        var change = Primary(stats);
        if (change.Amount == 0) return false;
        return change.Stat switch
        {
            ShipStat.MusketCrit => stats.musketCrit < 1,
            ShipStat.MusketReload => stats.musketReload > .45f,
            ShipStat.MusketCount => stats.musketCount < 10,
            ShipStat.Luck => stats.luck < 1000,
            ShipStat.HandCannonCriticalDamageMultiplier => stats.HandCannonCriticalStrikeChance > 0,
            ShipStat.HandCannonCriticalStrikeChance => stats.HandCannonCriticalStrikeChance < 1,
            ShipStat.DoubleCannonCriticalDamageMultiplier => stats.criticalStrikeChance > 0,
            ShipStat.DoubleCannonCriticalStrikeChance => stats.criticalStrikeChance < 1,
            ShipStat.BarrelCooldown => stats.barrelCooldown > .5f,
            _ => true
        };
    }

    public bool ApplyEffect(PlayerStats stats)
    {
        if (!CanApply(stats)) return false;
        foreach (var change in Changes(stats))
            stats.AddBonus(change.Stat, change.Amount, BonusSource.Card);
        return true;
    }
}
