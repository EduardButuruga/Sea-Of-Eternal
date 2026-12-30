using UnityEngine;
using UnityEngine.UI;

public class UpgradeManager : MonoBehaviour
{
    public PlayerStats playerStats;
    public Prices prices;

    [Header("Upgrade Values")]
    public int artilleryDamageIncrease;
    public float artilleryAttackSpeedIncrease;
    public int artilleryAttackVelocityIncrease;
    public float artilleryCritChanceIncrease;
    public float artilleryCritMultiplierIncrease;

    public int barrelDamageIncrease;
    public float barrelExplosionRadiusIncrease;
    public float barrelCooldownDecrease;

    public int harpoonLaunchSpeedIncrease;
    public int harpoonReturnSpeedIncrease;
    public int harpoonMaxDistanceIncrease;

    public int arsenalDamageIncrease;
    [Min(0.01f)] public float arsenalAttackSpeedIncrease = 0.1f;
    public int arsenalCritChanceIncrease;
    public float arsenalCritMultiplierIncrease;
    public int arsenalBulletsPerSideIncrease;
    public int arsenalAttackVelocityIncrease;

    [Header("New Upgrade Values")]
    public float luckIncrease;
    public int maxHealthIncrease;
    public float armorIncrease;
    public float moveSpeedIncrease;
    public float lifeRegenIncrease;

    public void BuyArtilleryDamage()
    {
        if (CoinManager.instance.TrySpendInPort(prices.artilleryUpgrades.damagePrice))
        {
            playerStats.HandCannonDamage += artilleryDamageIncrease;
            UpdateText(prices.artilleryUpgrades.damagePriceText, playerStats.HandCannonDamage);
            IncreasePrice(ref prices.artilleryUpgrades.damagePrice, prices.artilleryUpgrades.damagePriceIncrease, prices.artilleryUpgrades.isDamagePriceIncreasePercentage);
        }
    }

    public void BuyArtilleryAttackSpeed()
    {
        if (CoinManager.instance.TrySpendInPort(prices.artilleryUpgrades.attackSpeedPrice))
        {
            playerStats.HandCannonAttackSpeed += artilleryAttackSpeedIncrease;
            UpdateText(prices.artilleryUpgrades.attackSpeedPriceText, playerStats.HandCannonAttackSpeed);
            IncreasePrice(ref prices.artilleryUpgrades.attackSpeedPrice, prices.artilleryUpgrades.attackSpeedPriceIncrease, prices.artilleryUpgrades.isAttackSpeedPriceIncreasePercentage);
        }
    }

    public void BuyArtilleryAttackVelocity()
    {
        if (CoinManager.instance.TrySpendInPort(prices.artilleryUpgrades.attackVelocityPrice))
        {
            playerStats.HandCannonCannonballSpeed += artilleryAttackVelocityIncrease;
            UpdateText(prices.artilleryUpgrades.attackVelocityPriceText, playerStats.HandCannonCannonballSpeed);
            IncreasePrice(ref prices.artilleryUpgrades.attackVelocityPrice, prices.artilleryUpgrades.attackVelocityPriceIncrease, prices.artilleryUpgrades.isAttackVelocityPriceIncreasePercentage);
        }
    }

    public void BuyArtilleryCritChance()
    {
        if (CoinManager.instance.TrySpendInPort(prices.artilleryUpgrades.critChancePrice))
        {
            playerStats.HandCannonCriticalStrikeChance += artilleryCritChanceIncrease;
            UpdateText(prices.artilleryUpgrades.critChancePriceText, playerStats.HandCannonCriticalStrikeChance);
            IncreasePrice(ref prices.artilleryUpgrades.critChancePrice, prices.artilleryUpgrades.critChancePriceIncrease, prices.artilleryUpgrades.isCritChancePriceIncreasePercentage);
        }
    }

    public void BuyArtilleryCritMultiplier()
    {
        if (CoinManager.instance.TrySpendInPort(prices.artilleryUpgrades.critMultiplierPrice))
        {
            playerStats.HandCannonCriticalDamageMultiplier += artilleryCritMultiplierIncrease;
            UpdateText(prices.artilleryUpgrades.critMultiplierPriceText, playerStats.HandCannonCriticalDamageMultiplier);
            IncreasePrice(ref prices.artilleryUpgrades.critMultiplierPrice, prices.artilleryUpgrades.critMultiplierPriceIncrease, prices.artilleryUpgrades.isCritMultiplierPriceIncreasePercentage);
        }
    }

    public void BuyBarrelDamage()
    {
        if (CoinManager.instance.TrySpendInPort(prices.barrelFactoryUpgrades.damagePrice))
        {
            playerStats.BarrelDamage += barrelDamageIncrease;
            UpdateText(prices.barrelFactoryUpgrades.damagePriceText, playerStats.BarrelDamage);
            IncreasePrice(ref prices.barrelFactoryUpgrades.damagePrice, prices.barrelFactoryUpgrades.damagePriceIncrease, prices.barrelFactoryUpgrades.isDamagePriceIncreasePercentage);
        }
    }

    public void BuyBarrelExplosionRadius()
    {
        if (CoinManager.instance.TrySpendInPort(prices.barrelFactoryUpgrades.boomRadiusPrice))
        {
            playerStats.BarrelExplosionRadius += barrelExplosionRadiusIncrease;
            UpdateText(prices.barrelFactoryUpgrades.boomRadiusPriceText, playerStats.BarrelExplosionRadius);
            IncreasePrice(ref prices.barrelFactoryUpgrades.boomRadiusPrice, prices.barrelFactoryUpgrades.boomRadiusPriceIncrease, prices.barrelFactoryUpgrades.isBoomRadiusPriceIncreasePercentage);
        }
    }

    public void BuyBarrelCooldown()
    {
        if (playerStats.barrelCooldown > 0.5f && CoinManager.instance.TrySpendInPort(prices.barrelFactoryUpgrades.barrelCooldownPrice))
        {
            playerStats.barrelCooldown = Mathf.Max(0.5f, playerStats.barrelCooldown - barrelCooldownDecrease);
            UpdateText(prices.barrelFactoryUpgrades.barrelCooldownPriceText, playerStats.barrelCooldown);
            IncreasePrice(ref prices.barrelFactoryUpgrades.barrelCooldownPrice, prices.barrelFactoryUpgrades.barrelCooldownPriceIncrease, prices.barrelFactoryUpgrades.isBarrelCooldownPriceIncreasePercentage);
        }
    }

    public void BuyHarpoonLaunchSpeed()
    {
        if (CoinManager.instance.TrySpendInPort(prices.harpoonStationUpgrades.launchSpeedPrice))
        {
            playerStats.launchSpeed += harpoonLaunchSpeedIncrease;
            UpdateText(prices.harpoonStationUpgrades.launchSpeedPriceText, playerStats.launchSpeed);
            IncreasePrice(ref prices.harpoonStationUpgrades.launchSpeedPrice, prices.harpoonStationUpgrades.launchSpeedPriceIncrease, prices.harpoonStationUpgrades.isLaunchSpeedPriceIncreasePercentage);
        }
    }

    public void BuyHarpoonReturnSpeed()
    {
        if (CoinManager.instance.TrySpendInPort(prices.harpoonStationUpgrades.returnSpeedPrice))
        {
            playerStats.returnSpeed += harpoonReturnSpeedIncrease;
            UpdateText(prices.harpoonStationUpgrades.returnSpeedPriceText, playerStats.returnSpeed);
            IncreasePrice(ref prices.harpoonStationUpgrades.returnSpeedPrice, prices.harpoonStationUpgrades.returnSpeedPriceIncrease, prices.harpoonStationUpgrades.isReturnSpeedPriceIncreasePercentage);
        }
    }

    public void BuyHarpoonMaxDistance()
    {
        if (CoinManager.instance.TrySpendInPort(prices.harpoonStationUpgrades.maxDistancePrice))
        {
            playerStats.maxDistance += harpoonMaxDistanceIncrease;
            UpdateText(prices.harpoonStationUpgrades.maxDistancePriceText, playerStats.maxDistance);
            IncreasePrice(ref prices.harpoonStationUpgrades.maxDistancePrice, prices.harpoonStationUpgrades.maxDistancePriceIncrease, prices.harpoonStationUpgrades.isMaxDistancePriceIncreasePercentage);
        }
    }

    public void BuyArsenalDamage()
    {
        if (CoinManager.instance.TrySpendInPort(prices.arsenalHubUpgrades.damagePrice))
        {
            playerStats.damage += arsenalDamageIncrease;
            UpdateText(prices.arsenalHubUpgrades.damagePriceText, playerStats.damage);
            IncreasePrice(ref prices.arsenalHubUpgrades.damagePrice, prices.arsenalHubUpgrades.damagePriceIncrease, prices.arsenalHubUpgrades.isDamagePriceIncreasePercentage);
        }
    }

    public void BuyArsenalAttackSpeed()
    {
        if (arsenalAttackSpeedIncrease > 0f && CoinManager.instance.TrySpendInPort(prices.arsenalHubUpgrades.attackSpeedPrice))
        {
            playerStats.attackSpeed += arsenalAttackSpeedIncrease;
            UpdateText(prices.arsenalHubUpgrades.attackSpeedPriceText, playerStats.attackSpeed);
            IncreasePrice(ref prices.arsenalHubUpgrades.attackSpeedPrice, prices.arsenalHubUpgrades.attackSpeedPriceIncrease, prices.arsenalHubUpgrades.isAttackSpeedPriceIncreasePercentage);
        }
    }

    public void BuyArsenalCritChance()
    {
        if (CoinManager.instance.TrySpendInPort(prices.arsenalHubUpgrades.critChancePrice))
        {
            playerStats.criticalStrikeChance += arsenalCritChanceIncrease;
            UpdateText(prices.arsenalHubUpgrades.critChancePriceText, playerStats.criticalStrikeChance);
            IncreasePrice(ref prices.arsenalHubUpgrades.critChancePrice, prices.arsenalHubUpgrades.critChancePriceIncrease, prices.arsenalHubUpgrades.isCritChancePriceIncreasePercentage);
        }
    }

    public void BuyArsenalCritMultiplier()
    {
        if (CoinManager.instance.TrySpendInPort(prices.arsenalHubUpgrades.critMultiplierPrice))
        {
            playerStats.criticalDamageMultiplier += arsenalCritMultiplierIncrease;
            UpdateText(prices.arsenalHubUpgrades.critMultiplierPriceText, playerStats.criticalDamageMultiplier);
            IncreasePrice(ref prices.arsenalHubUpgrades.critMultiplierPrice, prices.arsenalHubUpgrades.critMultiplierPriceIncrease, prices.arsenalHubUpgrades.isCritMultiplierPriceIncreasePercentage);
        }
    }

    public void BuyArsenalBulletsPerSide()
    {
        if (CoinManager.instance.TrySpendInPort(prices.arsenalHubUpgrades.bulletsPerSidePrice))
        {
            playerStats.bulletsPerSide += arsenalBulletsPerSideIncrease;
            UpdateText(prices.arsenalHubUpgrades.bulletsPerSidePriceText, playerStats.bulletsPerSide);
            IncreasePrice(ref prices.arsenalHubUpgrades.bulletsPerSidePrice, prices.arsenalHubUpgrades.bulletsPerSidePriceIncrease, prices.arsenalHubUpgrades.isBulletsPerSidePriceIncreasePercentage);
        }
    }

    public void BuyArsenalAttackVelocity()
    {
        if (CoinManager.instance.TrySpendInPort(prices.arsenalHubUpgrades.attackVelocityPrice))
        {
            playerStats.cannonballSpeed += arsenalAttackVelocityIncrease;
            UpdateText(prices.arsenalHubUpgrades.attackVelocityPriceText, playerStats.cannonballSpeed);
            IncreasePrice(ref prices.arsenalHubUpgrades.attackVelocityPrice, prices.arsenalHubUpgrades.attackVelocityPriceIncrease, prices.arsenalHubUpgrades.isAttackVelocityPriceIncreasePercentage);
        }
    }

    public void BuyLuck()
    {
        if (CoinManager.instance.TrySpendInPort(prices.statsUpgradePrices.luckPrice))
        {
            playerStats.luck += luckIncrease;
            UpdateText(prices.statsUpgradePrices.luckPriceText, playerStats.luck);
            IncreasePrice(ref prices.statsUpgradePrices.luckPrice, prices.statsUpgradePrices.luckPriceIncrease, prices.statsUpgradePrices.isLuckPriceIncreasePercentage);
        }
    }

    public void BuyMaxHealth()
    {
        if (CoinManager.instance.TrySpendInPort(prices.statsUpgradePrices.maxHealthPrice))
        {
            playerStats.maxHealth += maxHealthIncrease;
            playerStats.currentHealth += maxHealthIncrease; // Opțional: Ajustează și sănătatea curentă
            UpdateText(prices.statsUpgradePrices.maxHealthPriceText, playerStats.maxHealth);
            IncreasePrice(ref prices.statsUpgradePrices.maxHealthPrice, prices.statsUpgradePrices.maxHealthPriceIncrease, prices.statsUpgradePrices.isMaxHealthPriceIncreasePercentage);
        }
    }

    public void BuyArmor()
    {
        if (CoinManager.instance.TrySpendInPort(prices.statsUpgradePrices.armorPrice))
        {
            playerStats.armor += armorIncrease;
            UpdateText(prices.statsUpgradePrices.armorPriceText, playerStats.armor);
            IncreasePrice(ref prices.statsUpgradePrices.armorPrice, prices.statsUpgradePrices.armorPriceIncrease, prices.statsUpgradePrices.isArmorPriceIncreasePercentage);
        }
    }

    public void BuyMoveSpeed()
    {
        if (CoinManager.instance.TrySpendInPort(prices.statsUpgradePrices.moveSpeedPrice))
        {
            playerStats.moveSpeed += moveSpeedIncrease;
            UpdateText(prices.statsUpgradePrices.moveSpeedPriceText, playerStats.moveSpeed);
            IncreasePrice(ref prices.statsUpgradePrices.moveSpeedPrice, prices.statsUpgradePrices.moveSpeedPriceIncrease, prices.statsUpgradePrices.isMoveSpeedPriceIncreasePercentage);
        }
    }

    public void BuyLifeRegen()
    {
        if (CoinManager.instance.TrySpendInPort(prices.statsUpgradePrices.lifeRegenPrice))
        {
            playerStats.lifeRegen += lifeRegenIncrease;
            UpdateText(prices.statsUpgradePrices.lifeRegenPriceText, playerStats.lifeRegen);
            IncreasePrice(ref prices.statsUpgradePrices.lifeRegenPrice, prices.statsUpgradePrices.lifeRegenPriceIncrease, prices.statsUpgradePrices.isLifeRegenPriceIncreasePercentage);
        }
    }

    private void IncreasePrice(ref int price, float increase, bool isPercentage)
    {
        if (isPercentage)
        {
            price = Mathf.RoundToInt(price * (1 + increase / 100));
        }
        else
        {
            price += Mathf.RoundToInt(increase);
        }
    }

    private void UpdateText(Text textComponent, float value)
    {
        textComponent.text = value.ToString();
    }

    private void UpdateText(Text textComponent, int value)
    {
        textComponent.text = value.ToString();
    }
}
