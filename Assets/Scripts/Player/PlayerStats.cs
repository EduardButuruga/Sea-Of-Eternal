using System.Collections.Generic;
using UnityEngine;

public enum BonusSource { Voyage, Equipment, Temporary, Card, Relic }

public enum ShipStat
{
    Luck,
    Armor,
    LifeRegen,
    XpMultiplier,
    DmgMultiplier,
    PickupRadius,
    MaxHealth,
    BarrelCooldownReduction,
    DoubleCannonDamage,
    DoubleCannonAttackSpeed,
    DoubleCannonCriticalStrikeChance,
    DoubleCannonCriticalDamageMultiplier,
    DoubleCannonBulletsPerSide,
    DoubleCannonCannonballSpeed,
    HandCannonDamage,
    HandCannonAttackSpeed,
    HandCannonCannonballSpeed,
    HandCannonCriticalStrikeChance,
    HandCannonCriticalDamageMultiplier,
    BarrelDamage,
    BarrelExplosionRadius,
    BarrelCooldown,
    MoveSpeed,
    LaunchSpeed,
    ReturnSpeed,
    MaxDistance,
    DamageTaken,
    MusketDamage,
    MusketRange,
    MusketDetection,
    MusketReload,
    MusketRate,
    MusketCrit,
    MusketMultiplier,
    MusketFinish,
    MusketClose,
    MusketBoss,
    MusketCount
}

public sealed class StatBonus
{
    public ShipStat Stat { get; }
    public float Amount { get; }
    public BonusSource Source { get; }

    internal StatBonus(ShipStat stat, float amount, BonusSource source)
    {
        Stat = stat;
        Amount = amount;
        Source = source;
    }
}

public class PlayerStats : ShipStats
{
    public PlayerStatsPort permanentStats;
    public int rerolls = 2;
    private int departureRerolls;

    private readonly List<StatBonus> bonuses = new();
    public float DamageTakenMultiplier { get; private set; } = 1f;
    public bool InVoyage { get; private set; }
    public ShipStats PermanentValues => InVoyage ? permanentStats : this;

    public void BeginVoyage()
    {
        if (InVoyage) return;
        permanentStats.CopyFrom(this);
        departureRerolls = rerolls;
        InVoyage = true;
    }

    public void CopyStatsFromPermanent()
    {
        if (!InVoyage) return;
        bonuses.Clear();
        rerolls = departureRerolls;
        DamageTakenMultiplier = 1f;
        CopyFrom(permanentStats);
        InVoyage = false;
    }

    public StatBonus AddBonus(ShipStat stat, float amount, BonusSource source = BonusSource.Voyage)
    {
        if (!InVoyage) throw new System.InvalidOperationException("Bonuses require an active voyage.");
        var bonus = new StatBonus(stat, amount, source);
        Apply(bonus);
        bonuses.Add(bonus);
        return bonus;
    }

    public void RemoveBonus(StatBonus bonus)
    {
        if (!bonuses.Remove(bonus)) return;
        Rebuild();
    }

    public void RemoveBonuses(BonusSource source)
    {
        if (bonuses.RemoveAll(bonus => bonus.Source == source) > 0) Rebuild();
    }

    private void Rebuild()
    {
        // Replay in acquisition order because caps can discard part of a bonus.
        int health = currentHealth;
        int previousMax = maxHealth;
        DamageTakenMultiplier = 1f;
        CopyFrom(permanentStats);
        foreach (var bonus in bonuses) Apply(bonus);
        currentHealth = health <= 0 ? 0 : Mathf.Clamp(health + (maxHealth - previousMax), 1, maxHealth);
    }

    private void Apply(StatBonus bonus)
    {
        float amount = bonus.Amount;
        switch (bonus.Stat)
        {
            case ShipStat.MusketDamage: musketDamage = musketDamage + amount; break;
            case ShipStat.MusketRange: musketRange = musketRange + amount; break;
            case ShipStat.MusketDetection: musketDetection = musketDetection + amount; break;
            case ShipStat.MusketReload: musketReload = Mathf.Max(.45f, musketReload + amount); break;
            case ShipStat.MusketRate: musketRate = Mathf.Clamp(musketRate + amount, 1, 15); break;
            case ShipStat.MusketCrit: musketCrit = Mathf.Clamp01(musketCrit + amount); break;
            case ShipStat.MusketMultiplier: musketMultiplier = musketMultiplier + amount; break;
            case ShipStat.MusketFinish: musketFinish = musketFinish + amount; break;
            case ShipStat.MusketClose: musketClose = musketClose + amount; break;
            case ShipStat.MusketBoss: musketBoss = musketBoss + amount; break;
            case ShipStat.MusketCount: musketCount = Mathf.Min(10, musketCount + (int)amount); break;
            case ShipStat.DamageTaken:
                DamageTakenMultiplier += amount;
                break;
            case ShipStat.Luck:
                luck += amount;
                break;
            case ShipStat.Armor:
                armor += amount;
                break;
            case ShipStat.LifeRegen:
                lifeRegen += amount;
                break;
            case ShipStat.XpMultiplier:
                xpMultiplier += amount;
                break;
            case ShipStat.DmgMultiplier:
                dmgMultiplier += amount;
                break;
            case ShipStat.PickupRadius:
                pickupRadius += amount;
                break;
            case ShipStat.MaxHealth:
                maxHealth = Mathf.Max(1, maxHealth + (int)amount);
                currentHealth = Mathf.Clamp(currentHealth + (int)amount, 1, maxHealth);
                break;
            case ShipStat.BarrelCooldownReduction:
                barrelCooldown = Mathf.Max(0f, barrelCooldown - amount);
                break;
            case ShipStat.DoubleCannonDamage:
                damage += amount;
                break;
            case ShipStat.DoubleCannonAttackSpeed:
                attackSpeed += amount;
                break;
            case ShipStat.DoubleCannonCriticalStrikeChance:
                criticalStrikeChance = Mathf.Min(1f, criticalStrikeChance + amount);
                break;
            case ShipStat.DoubleCannonCriticalDamageMultiplier:
                criticalDamageMultiplier += amount;
                break;
            case ShipStat.DoubleCannonBulletsPerSide:
                bulletsPerSide += (int)amount;
                break;
            case ShipStat.DoubleCannonCannonballSpeed:
                cannonballSpeed += amount;
                break;
            case ShipStat.HandCannonDamage:
                HandCannonDamage += amount;
                break;
            case ShipStat.HandCannonAttackSpeed:
                HandCannonAttackSpeed += amount;
                break;
            case ShipStat.HandCannonCannonballSpeed:
                HandCannonCannonballSpeed += amount;
                break;
            case ShipStat.HandCannonCriticalStrikeChance:
                HandCannonCriticalStrikeChance = Mathf.Min(1f, HandCannonCriticalStrikeChance + amount);
                break;
            case ShipStat.HandCannonCriticalDamageMultiplier:
                HandCannonCriticalDamageMultiplier += amount;
                break;
            case ShipStat.BarrelDamage:
                BarrelDamage += amount;
                break;
            case ShipStat.BarrelExplosionRadius:
                BarrelExplosionRadius += amount;
                break;
            case ShipStat.BarrelCooldown:
                barrelCooldown = Mathf.Max(0.5f, barrelCooldown + amount);
                break;
            case ShipStat.MoveSpeed:
                moveSpeed = Mathf.Max(3f, moveSpeed + amount);
                break;
            case ShipStat.LaunchSpeed:
                launchSpeed += amount;
                break;
            case ShipStat.ReturnSpeed:
                returnSpeed += amount;
                break;
            case ShipStat.MaxDistance:
                maxDistance += amount;
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(bonus));
        }
    }

    public void IncreaseLuck(float amount) => AddBonus(ShipStat.Luck, amount);
    public void IncreaseArmor(float amount) => AddBonus(ShipStat.Armor, amount);
    public void IncreaseLifeRegen(float amount) => AddBonus(ShipStat.LifeRegen, amount);
    public void IncreaseXpMultiplier(float amount) => AddBonus(ShipStat.XpMultiplier, amount);
    public void IncreaseDmgMultiplier(float amount) => AddBonus(ShipStat.DmgMultiplier, amount);
    public void IncreasePickupRadius(float amount) => AddBonus(ShipStat.PickupRadius, amount);
    public void IncreaseMaxHealth(int amount) => AddBonus(ShipStat.MaxHealth, amount);
    public void DecreaseBarrelCooldown(float amount) => AddBonus(ShipStat.BarrelCooldownReduction, amount);
    public void IncreaseDoubleCannonDamage(float amount) => AddBonus(ShipStat.DoubleCannonDamage, amount);
    public void IncreaseDoubleCannonAttackSpeed(float amount) => AddBonus(ShipStat.DoubleCannonAttackSpeed, amount);
    public void IncreaseDoubleCannonCriticalStrikeChance(float amount) => AddBonus(ShipStat.DoubleCannonCriticalStrikeChance, amount);
    public void IncreaseDoubleCannonCriticalDamageMultiplier(float amount) => AddBonus(ShipStat.DoubleCannonCriticalDamageMultiplier, amount);
    public void IncreaseDoubleCannonBulletsPerSide(int amount) => AddBonus(ShipStat.DoubleCannonBulletsPerSide, amount);
    public void IncreaseDoubleCannonCannonballSpeed(float amount) => AddBonus(ShipStat.DoubleCannonCannonballSpeed, amount);
    public void IncreaseHandCannonDamage(float amount) => AddBonus(ShipStat.HandCannonDamage, amount);
    public void IncreaseHandCannonAttackSpeed(float amount) => AddBonus(ShipStat.HandCannonAttackSpeed, amount);
    public void IncreaseHandCannonCannonballSpeed(float amount) => AddBonus(ShipStat.HandCannonCannonballSpeed, amount);
    public void IncreaseHandCannonCriticalStrikeChance(float amount) => AddBonus(ShipStat.HandCannonCriticalStrikeChance, amount);
    public void IncreaseHandCannonCriticalDamageMultiplier(float amount) => AddBonus(ShipStat.HandCannonCriticalDamageMultiplier, amount);
    public void IncreaseBarrelDamage(float amount) => AddBonus(ShipStat.BarrelDamage, amount);
    public void IncreaseBarrelExplosionRadius(float amount) => AddBonus(ShipStat.BarrelExplosionRadius, amount);
    public void IncreaseBarrelCooldown(float amount) => AddBonus(ShipStat.BarrelCooldown, amount);
    public void IncreaseMoveSpeed(float amount) => AddBonus(ShipStat.MoveSpeed, amount);

    public void IncreaseRerolls(int amount)
    {
        rerolls = Mathf.Max(0, rerolls + amount);
    }
}
