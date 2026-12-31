using UnityEngine;

// Keep the serialized field names on both scene components.
public abstract class ShipStats : MonoBehaviour
{
    [Header("Player Stats")]
    public float luck = 0f;
    public float armor = 0f;
    public float lifeRegen = 0f;
    public float xpMultiplier = 1.0f;
    public float dmgMultiplier = 1.0f;
    public float pickupRadius = 5.0f;
    public int maxHealth = 10;
    public int currentHealth;
    public float moveSpeed = 2f;

    [Header("Double Cannon Stats")]
    public float damage = 10f;
    public float attackSpeed = 1f;
    public float criticalStrikeChance = 0.1f;
    public float criticalDamageMultiplier = 2f;
    public int bulletsPerSide = 1;
    public float cannonballSpeed = 10f;

    [Header("Cannon Stats")]
    public float HandCannonDamage = 10f;
    public float HandCannonAttackSpeed = 1f;
    public float HandCannonCannonballSpeed = 10f;
    public float HandCannonCriticalStrikeChance = 0.1f;
    public float HandCannonCriticalDamageMultiplier = 2f;

    [Header("Barrel Stats")]
    public float BarrelDamage = 50f;
    public float BarrelExplosionRadius = 2f;
    public float barrelCooldown = 10f;


    [Header("Harpon Stats")]
    public float launchSpeed = 10f;
    public float returnSpeed = 5f;
    public float maxDistance = 10f;

    // Voyage bonuses are rebuilt from these defaults, including for legacy saves.
    [System.NonSerialized] public float musketDamage = 12f;
    [System.NonSerialized] public float musketRange = 14f;
    [System.NonSerialized] public float musketDetection = 16f;
    [System.NonSerialized] public float musketReload = 1.8f;
    [System.NonSerialized] public float musketRate = 4f;
    [System.NonSerialized] public float musketCrit = 0.08f;
    [System.NonSerialized] public float musketMultiplier = 2f;
    [System.NonSerialized] public float musketFinish = 0f;
    [System.NonSerialized] public float musketClose = 0f;
    [System.NonSerialized] public float musketBoss = 0f;
    [System.NonSerialized] public int musketCount = 3;

    internal void CopyFrom(ShipStats source)
    {
        musketDamage = source.musketDamage;
        musketRange = source.musketRange;
        musketDetection = source.musketDetection;
        musketReload = source.musketReload;
        musketRate = source.musketRate;
        musketCrit = source.musketCrit;
        musketMultiplier = source.musketMultiplier;
        musketFinish = source.musketFinish;
        musketClose = source.musketClose;
        musketBoss = source.musketBoss;
        musketCount = source.musketCount;
        luck = source.luck;
        armor = source.armor;
        lifeRegen = source.lifeRegen;
        xpMultiplier = source.xpMultiplier;
        dmgMultiplier = source.dmgMultiplier;
        pickupRadius = source.pickupRadius;
        maxHealth = source.maxHealth;
        currentHealth = source.currentHealth;
        moveSpeed = source.moveSpeed;
        damage = source.damage;
        attackSpeed = source.attackSpeed;
        criticalStrikeChance = source.criticalStrikeChance;
        criticalDamageMultiplier = source.criticalDamageMultiplier;
        bulletsPerSide = source.bulletsPerSide;
        cannonballSpeed = source.cannonballSpeed;
        HandCannonDamage = source.HandCannonDamage;
        HandCannonAttackSpeed = source.HandCannonAttackSpeed;
        HandCannonCannonballSpeed = source.HandCannonCannonballSpeed;
        HandCannonCriticalStrikeChance = source.HandCannonCriticalStrikeChance;
        HandCannonCriticalDamageMultiplier = source.HandCannonCriticalDamageMultiplier;
        BarrelDamage = source.BarrelDamage;
        BarrelExplosionRadius = source.BarrelExplosionRadius;
        barrelCooldown = source.barrelCooldown;
        launchSpeed = source.launchSpeed;
        returnSpeed = source.returnSpeed;
        maxDistance = source.maxDistance;
    }
}
