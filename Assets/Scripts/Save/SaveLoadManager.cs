using System.IO;
using System;
using UnityEngine;

public class SaveLoadManager : MonoBehaviour
{
    private string filePath;

    private void Start()
    {
        filePath = Path.Combine(Application.persistentDataPath, "gamedata.json");
    }

    public bool SaveGame(PlayerStats playerStats, UnlockManager unlockManager, Prices prices, CoinManager coinManager)
    {
        ShipStats permanent = playerStats.PermanentValues;
        GameData gameData = new GameData
        {
            luck = permanent.luck,
            armor = permanent.armor,
            lifeRegen = permanent.lifeRegen,
            xpMultiplier = permanent.xpMultiplier,
            dmgMultiplier = permanent.dmgMultiplier,
            pickupRadius = permanent.pickupRadius,
            maxHealth = permanent.maxHealth,
            currentHealth = permanent.currentHealth,
            moveSpeed = permanent.moveSpeed,
            damage = permanent.damage,
            attackSpeed = permanent.attackSpeed,
            criticalStrikeChance = permanent.criticalStrikeChance,
            criticalDamageMultiplier = permanent.criticalDamageMultiplier,
            bulletsPerSide = permanent.bulletsPerSide,
            cannonballSpeed = permanent.cannonballSpeed,
            HandCannonDamage = permanent.HandCannonDamage,
            HandCannonAttackSpeed = permanent.HandCannonAttackSpeed,
            HandCannonCannonballSpeed = permanent.HandCannonCannonballSpeed,
            HandCannonCriticalStrikeChance = permanent.HandCannonCriticalStrikeChance,
            HandCannonCriticalDamageMultiplier = permanent.HandCannonCriticalDamageMultiplier,
            BarrelDamage = permanent.BarrelDamage,
            BarrelExplosionRadius = permanent.BarrelExplosionRadius,
            barrelCooldown = permanent.barrelCooldown,
            launchSpeed = permanent.launchSpeed,
            returnSpeed = permanent.returnSpeed,
            maxDistance = permanent.maxDistance,
            economyVersion = GameData.CurrentEconomyVersion,
            Souls = coinManager.Souls.Balance,
            usesSoulPrices = true,
            luckPrice = prices.statsUpgradePrices.luckPrice,
            maxHealthPrice = prices.statsUpgradePrices.maxHealthPrice,
            armorPrice = prices.statsUpgradePrices.armorPrice,
            moveSpeedPrice = prices.statsUpgradePrices.moveSpeedPrice,
            lifeRegenPrice = prices.statsUpgradePrices.lifeRegenPrice,
            artilleryUpgradesData = new ArtilleryUpgradesData
            {
                damagePrice = prices.artilleryUpgrades.damagePrice,
                attackSpeedPrice = prices.artilleryUpgrades.attackSpeedPrice,
                attackVelocityPrice = prices.artilleryUpgrades.attackVelocityPrice,
                critChancePrice = prices.artilleryUpgrades.critChancePrice,
                critMultiplierPrice = prices.artilleryUpgrades.critMultiplierPrice
            },
            barrelFactoryUpgradesData = new BarrelFactoryUpgradesData
            {
                damagePrice = prices.barrelFactoryUpgrades.damagePrice,
                boomRadiusPrice = prices.barrelFactoryUpgrades.boomRadiusPrice,
                barrelCooldownPrice = prices.barrelFactoryUpgrades.barrelCooldownPrice
            },
            harpoonStationUpgradesData = new HarpoonStationUpgradesData
            {
                launchSpeedPrice = prices.harpoonStationUpgrades.launchSpeedPrice,
                returnSpeedPrice = prices.harpoonStationUpgrades.returnSpeedPrice,
                maxDistancePrice = prices.harpoonStationUpgrades.maxDistancePrice
            },
            arsenalHubUpgradesData = new ArsenalHubUpgradesData
            {
                damagePrice = prices.arsenalHubUpgrades.damagePrice,
                attackSpeedPrice = prices.arsenalHubUpgrades.attackSpeedPrice,
                critChancePrice = prices.arsenalHubUpgrades.critChancePrice,
                critMultiplierPrice = prices.arsenalHubUpgrades.critMultiplierPrice,
                bulletsPerSidePrice = prices.arsenalHubUpgrades.bulletsPerSidePrice,
                attackVelocityPrice = prices.arsenalHubUpgrades.attackVelocityPrice
            }
        };

        if (unlockManager.weaponUnlocks.isMusketeersUnlocked)
        {
            gameData.unlockedWeapons.Add(UnlockManager.CrewName);
            gameData.crewDisabled = !unlockManager.weaponUnlocks.equipMusketeers;
        }
        foreach (var weapon in unlockManager.weapons)
        {
            if (!weapon.buyButton.gameObject.activeSelf)
            {
                gameData.unlockedWeapons.Add(weapon.name);
            }
        }

        try
        {
            // Keep the original file intact until a complete replacement is ready.
            bool exists = File.Exists(filePath);
            string backup = null;
            if (exists && ReadSave().economyVersion == 0)
            {
                backup = filePath + ".pre-souls.bak";
                if (File.Exists(backup)) backup = filePath + "." + Guid.NewGuid().ToString("N") + ".pre-souls.bak";
            }

            string pending = filePath + ".tmp";
            File.WriteAllText(pending, JsonUtility.ToJson(gameData, true));
            if (exists) File.Replace(pending, filePath, backup);
            else File.Move(pending, filePath);
            return true;
        }
        catch (Exception error) when (IsSaveError(error))
        {
            Debug.LogWarning("Cannot replace save: " + error.GetType().Name);
            return false;
        }
    }

    private static bool IsSaveError(Exception error) =>
        error is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException;

    private GameData ReadSave()
    {
        var data = JsonUtility.FromJson<GameData>(File.ReadAllText(filePath));
        if (data == null || data.economyVersion < 0 || data.economyVersion > GameData.CurrentEconomyVersion ||
            data.maxHealth <= 0 || data.unlockedWeapons == null || data.artilleryUpgradesData == null ||
            data.barrelFactoryUpgradesData == null || data.harpoonStationUpgradesData == null ||
            data.arsenalHubUpgradesData == null)
            throw new InvalidDataException("Incomplete or unsupported save.");
        return data;
    }

    public bool LoadGame(PlayerStats playerStats, UnlockManager unlockManager, Prices prices, CoinManager coinManager)
    {
        if (playerStats.InVoyage) return false;
        GameData gameData;
        try
        {
            gameData = ReadSave();
        }
        catch (Exception error) when (IsSaveError(error))
        {
            Debug.LogWarning("Cannot load save: " + error.GetType().Name);
            return false;
        }

        // Loading is read-only. Replaying a legacy save restores the same balance.
        gameData.MigrateBalance();
        gameData.PrepareSoulPrices();
        playerStats.luck = gameData.luck;
        playerStats.armor = gameData.armor;
        playerStats.lifeRegen = gameData.lifeRegen;
        playerStats.xpMultiplier = gameData.xpMultiplier;
        playerStats.dmgMultiplier = gameData.dmgMultiplier;
        playerStats.pickupRadius = gameData.pickupRadius;
        playerStats.maxHealth = gameData.maxHealth;
        playerStats.currentHealth = gameData.currentHealth;
        playerStats.moveSpeed = gameData.moveSpeed;
        playerStats.damage = gameData.damage;
        playerStats.attackSpeed = gameData.attackSpeed;
        playerStats.criticalStrikeChance = gameData.criticalStrikeChance;
        playerStats.criticalDamageMultiplier = gameData.criticalDamageMultiplier;
        playerStats.bulletsPerSide = gameData.bulletsPerSide;
        playerStats.cannonballSpeed = gameData.cannonballSpeed;
        playerStats.HandCannonDamage = gameData.HandCannonDamage;
        playerStats.HandCannonAttackSpeed = gameData.HandCannonAttackSpeed;
        playerStats.HandCannonCannonballSpeed = gameData.HandCannonCannonballSpeed;
        playerStats.HandCannonCriticalStrikeChance = gameData.HandCannonCriticalStrikeChance;
        playerStats.HandCannonCriticalDamageMultiplier = gameData.HandCannonCriticalDamageMultiplier;
        playerStats.BarrelDamage = gameData.BarrelDamage;
        playerStats.BarrelExplosionRadius = gameData.BarrelExplosionRadius;
        playerStats.barrelCooldown = gameData.barrelCooldown;
        playerStats.launchSpeed = gameData.launchSpeed;
        playerStats.returnSpeed = gameData.returnSpeed;
        playerStats.maxDistance = gameData.maxDistance;
        coinManager.Souls.Restore(gameData.Souls);

        prices.statsUpgradePrices.luckPrice = gameData.luckPrice;
        prices.statsUpgradePrices.maxHealthPrice = gameData.maxHealthPrice;
        prices.statsUpgradePrices.armorPrice = gameData.armorPrice;
        prices.statsUpgradePrices.moveSpeedPrice = gameData.moveSpeedPrice;
        prices.statsUpgradePrices.lifeRegenPrice = gameData.lifeRegenPrice;
        prices.artilleryUpgrades.damagePrice = gameData.artilleryUpgradesData.damagePrice;
        prices.artilleryUpgrades.attackSpeedPrice = gameData.artilleryUpgradesData.attackSpeedPrice;
        prices.artilleryUpgrades.attackVelocityPrice = gameData.artilleryUpgradesData.attackVelocityPrice;
        prices.artilleryUpgrades.critChancePrice = gameData.artilleryUpgradesData.critChancePrice;
        prices.artilleryUpgrades.critMultiplierPrice = gameData.artilleryUpgradesData.critMultiplierPrice;

        prices.barrelFactoryUpgrades.damagePrice = gameData.barrelFactoryUpgradesData.damagePrice;
        prices.barrelFactoryUpgrades.boomRadiusPrice = gameData.barrelFactoryUpgradesData.boomRadiusPrice;
        prices.barrelFactoryUpgrades.barrelCooldownPrice = gameData.barrelFactoryUpgradesData.barrelCooldownPrice;

        prices.harpoonStationUpgrades.launchSpeedPrice = gameData.harpoonStationUpgradesData.launchSpeedPrice;
        prices.harpoonStationUpgrades.returnSpeedPrice = gameData.harpoonStationUpgradesData.returnSpeedPrice;
        prices.harpoonStationUpgrades.maxDistancePrice = gameData.harpoonStationUpgradesData.maxDistancePrice;

        prices.arsenalHubUpgrades.damagePrice = gameData.arsenalHubUpgradesData.damagePrice;
        prices.arsenalHubUpgrades.attackSpeedPrice = gameData.arsenalHubUpgradesData.attackSpeedPrice;
        prices.arsenalHubUpgrades.critChancePrice = gameData.arsenalHubUpgradesData.critChancePrice;
        prices.arsenalHubUpgrades.critMultiplierPrice = gameData.arsenalHubUpgradesData.critMultiplierPrice;
        prices.arsenalHubUpgrades.bulletsPerSidePrice = gameData.arsenalHubUpgradesData.bulletsPerSidePrice;
        prices.arsenalHubUpgrades.attackVelocityPrice = gameData.arsenalHubUpgradesData.attackVelocityPrice;

        unlockManager.UpdateWeaponStates(gameData.unlockedWeapons, gameData.crewDisabled);
        return true;
    }
}
