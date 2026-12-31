using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameData
{
    // Player Stats
    public float luck;
    public float armor;
    public float lifeRegen;
    public float xpMultiplier;
    public float dmgMultiplier;
    public float pickupRadius;
    public int maxHealth;
    public int currentHealth;
    public float moveSpeed;

    // Double Cannon Stats
    public float damage;
    public float attackSpeed;
    public float criticalStrikeChance;
    public float criticalDamageMultiplier;
    public int bulletsPerSide;
    public float cannonballSpeed;

    // Cannon Stats
    public float HandCannonDamage;
    public float HandCannonAttackSpeed;
    public float HandCannonCannonballSpeed;
    public float HandCannonCriticalStrikeChance;
    public float HandCannonCriticalDamageMultiplier;

    // Barrel Stats
    public float BarrelDamage;
    public float BarrelExplosionRadius;
    public float barrelCooldown;

    // Harpoon Stats
    public float launchSpeed;
    public float returnSpeed;
    public float maxDistance;

    public bool crewDisabled;

    // Unlocked Weapons
    public List<string> unlockedWeapons = new List<string>();

    // Shop Prices
    public ArtilleryUpgradesData artilleryUpgradesData;
    public BarrelFactoryUpgradesData barrelFactoryUpgradesData;
    public HarpoonStationUpgradesData harpoonStationUpgradesData;
    public ArsenalHubUpgradesData arsenalHubUpgradesData;

    public bool usesSoulPrices;
    public int luckPrice, maxHealthPrice, armorPrice, moveSpeedPrice, lifeRegenPrice;

    // A missing version denotes a legacy save, including profiles with Soul prices.
    public const int CurrentEconomyVersion = 1;
    public int economyVersion;
    public int Coins;
    public int Souls;

    public void MigrateBalance()
    {
        if (economyVersion != 0) return;
        const int coinsPerSoul = 10;
        long converted = (System.Math.Max(0L, Coins) + coinsPerSoul - 1) / coinsPerSoul;
        Souls = (int)System.Math.Min(int.MaxValue, System.Math.Max(0L, Souls) + converted);
        Coins = 0;
        economyVersion = CurrentEconomyVersion;
    }

    // Reconstruct purchased ranks using the original coin schedule. Keep the
    // first Souls schedule fixed here so later tuning cannot change old saves.
    public void PrepareSoulPrices()
    {
        if (usesSoulPrices) return;
        var hand = artilleryUpgradesData;
        hand.damagePrice = Reprice(hand.damagePrice, 25, 20, 8, 40);
        hand.attackSpeedPrice = Reprice(hand.attackSpeedPrice, 50, 50, 10, 45);
        hand.attackVelocityPrice = Reprice(hand.attackVelocityPrice, 100, 200, 8, 35);
        hand.critChancePrice = Reprice(hand.critChancePrice, 50, 50, 9, 35);
        hand.critMultiplierPrice = Reprice(hand.critMultiplierPrice, 100, 25, 10, 35);

        var barrel = barrelFactoryUpgradesData;
        barrel.damagePrice = Reprice(barrel.damagePrice, 75, 25, 10, 40);
        barrel.boomRadiusPrice = Reprice(barrel.boomRadiusPrice, 100, 50, 14, 45);
        barrel.barrelCooldownPrice = Reprice(barrel.barrelCooldownPrice, 100, 1000, 24, 60);

        var hook = harpoonStationUpgradesData;
        hook.launchSpeedPrice = AtRank(8, 35, hook.launchSpeedPrice / 100 - 1);
        hook.returnSpeedPrice = AtRank(8, 35, hook.returnSpeedPrice / 100 - 1);
        hook.maxDistancePrice = AtRank(9, 35, hook.maxDistancePrice / 100 - 1);

        var side = arsenalHubUpgradesData;
        side.damagePrice = Reprice(side.damagePrice, 25, 20, 10, 40);
        side.attackSpeedPrice = Reprice(side.attackSpeedPrice, 25, 50, 12, 45);
        side.critChancePrice = Reprice(side.critChancePrice, 50, 75, 9, 35);
        side.critMultiplierPrice = Reprice(side.critMultiplierPrice, 100, 25, 10, 35);
        side.bulletsPerSidePrice = Reprice(side.bulletsPerSidePrice, 1000, 200, 58, 75);
        side.attackVelocityPrice = Reprice(side.attackVelocityPrice, 25, 30, 8, 35);

        // Older profiles only stored the ship's permanent attributes.
        luckPrice = AtRank(9, 35, Mathf.RoundToInt(luck));
        maxHealthPrice = AtRank(8, 35, maxHealth - 50);
        armorPrice = AtRank(16, 50, Mathf.RoundToInt(armor));
        moveSpeedPrice = AtRank(12, 45, Mathf.RoundToInt((moveSpeed - 40) / 5));
        lifeRegenPrice = AtRank(42, 65, Mathf.RoundToInt(lifeRegen));
        usesSoulPrices = true;
    }

    private static int Reprice(int saved, int coins, int oldGrowth, int start, int growth)
    {
        int rank = 0;
        while (coins < saved)
        {
            int next = Mathf.RoundToInt(coins * (1 + oldGrowth / 100f));
            if (next <= coins || next > saved) break;
            coins = next;
            rank++;
        }
        return AtRank(start, growth, rank);
    }

    private static int AtRank(int price, int growth, int rank)
    {
        for (int i = 0; i < Mathf.Min(rank, 1000); i++)
            price = Prices.NextPrice(price, growth, true);
        return price;
    }
}

[System.Serializable]
public class ArtilleryUpgradesData
{
    public int damagePrice;
    public int attackSpeedPrice;
    public int attackVelocityPrice;
    public int critChancePrice;
    public int critMultiplierPrice;
}

[System.Serializable]
public class BarrelFactoryUpgradesData
{
    public int damagePrice;
    public int boomRadiusPrice;
    public int barrelCooldownPrice;
}

[System.Serializable]
public class HarpoonStationUpgradesData
{
    public int launchSpeedPrice;
    public int returnSpeedPrice;
    public int maxDistancePrice;
}

[System.Serializable]
public class ArsenalHubUpgradesData
{
    public int damagePrice;
    public int attackSpeedPrice;
    public int critChancePrice;
    public int critMultiplierPrice;
    public int bulletsPerSidePrice;
    public int attackVelocityPrice;
}
