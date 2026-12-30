using UnityEngine;
using UnityEngine.UI;

public class StatsUIManager : MonoBehaviour
{
    public PlayerStats playerStats;

    [Header("Hand Cannon UI Elements")]
    public GameObject handCannonPanel;
    public Text handCannonDamageText;
    public Text handCannonAttackSpeedText;
    public Text handCannonCannonballSpeedText;
    public Text handCannonCriticalStrikeChanceText;
    public Text handCannonCriticalDamageMultiplierText;

    [Header("Double Cannon UI Elements")]
    public GameObject doubleCannonPanel;
    public Text doubleCannonDamageText;
    public Text doubleCannonAttackSpeedText;
    public Text doubleCannonCannonballSpeedText;
    public Text doubleCannonCriticalStrikeChanceText;
    public Text doubleCannonCriticalDamageMultiplierText;
    public Text doubleCannonBulletsPerSideText;

    [Header("Barrel UI Elements")]
    public GameObject barrelPanel;
    public Text barrelDamageText;
    public Text barrelExplosionRadiusText;
    public Text barrelCooldownText;

    [Header("Harpoon UI Elements")]
    public GameObject harpoonPanel;
    public Text harpoonLaunchSpeedText;
    public Text harpoonReturnSpeedText;
    public Text harpoonMaxDistanceText;

    [Header("General UI Elements")]
    public GameObject generalPanel;
    public Text luckText;
    public Text armorText;
    public Text lifeRegenText;
    public Text xpMultiplierText;
    public Text dmgMultiplierText;
    public Text pickupRadiusText;
    public Text maxHealthText;
    public Text currentHealthText;
    public Text moveSpeedText;

    private GameObject activePanel;

    void Update()
    {
        UpdateAllStats();
    }

    public void UpdateAllStats()
    {
        UpdateHandCannonStats();
        UpdateDoubleCannonStats();
        UpdateBarrelStats();
        UpdateHarpoonStats();
        UpdateGeneralStats();
    }

    private void UpdateHandCannonStats()
    {
        handCannonDamageText.text = $"{playerStats.HandCannonDamage:0.##}";
        handCannonAttackSpeedText.text = $"{playerStats.HandCannonAttackSpeed:0.##}";
        handCannonCannonballSpeedText.text = $"{playerStats.HandCannonCannonballSpeed:0.##}";
        handCannonCriticalStrikeChanceText.text = $"{playerStats.HandCannonCriticalStrikeChance * 100:0.##}%";
        handCannonCriticalDamageMultiplierText.text = $"{playerStats.HandCannonCriticalDamageMultiplier:0.##}";
    }

    private void UpdateDoubleCannonStats()
    {
        doubleCannonDamageText.text = $"{playerStats.damage:0.##}";
        doubleCannonAttackSpeedText.text = $"{playerStats.attackSpeed:0.##}";
        doubleCannonCannonballSpeedText.text = $"{playerStats.cannonballSpeed:0.##}";
        doubleCannonCriticalStrikeChanceText.text = $"{playerStats.criticalStrikeChance * 100:0.##}%";
        doubleCannonCriticalDamageMultiplierText.text = $"{playerStats.criticalDamageMultiplier:0.##}";
        doubleCannonBulletsPerSideText.text = $"{playerStats.bulletsPerSide:0.##}";
    }

    private void UpdateBarrelStats()
    {
        barrelDamageText.text = $"{playerStats.BarrelDamage:0.##}";
        barrelExplosionRadiusText.text = $"{playerStats.BarrelExplosionRadius:0.##}";
        barrelCooldownText.text = $"{playerStats.barrelCooldown:0.##}";
    }

    private void UpdateHarpoonStats()
    {
        harpoonLaunchSpeedText.text = $"{playerStats.launchSpeed:0.##}";
        harpoonReturnSpeedText.text = $"{playerStats.returnSpeed:0.##}";
        harpoonMaxDistanceText.text = $"{playerStats.maxDistance:0.##}";
    }

    private void UpdateGeneralStats()
    {
        luckText.text = $"{playerStats.luck:0.##}";
        armorText.text = $"{playerStats.armor:0.##}";
        lifeRegenText.text = $"{playerStats.lifeRegen:0.##}";
        xpMultiplierText.text = $"{playerStats.xpMultiplier:0.##}";
        dmgMultiplierText.text = $"{playerStats.dmgMultiplier:0.##}";
        pickupRadiusText.text = $"{playerStats.pickupRadius:0.##}";
        maxHealthText.text = $"{playerStats.maxHealth:0.##}";
        currentHealthText.text = $"{playerStats.currentHealth:0.##}";
        moveSpeedText.text = $"{playerStats.moveSpeed:0.##}";
    }

    public void ToggleHandCannonStats()
    {
        TogglePanel(handCannonPanel);
    }

    public void ToggleDoubleCannonStats()
    {
        TogglePanel(doubleCannonPanel);
    }

    public void ToggleBarrelStats()
    {
        TogglePanel(barrelPanel);
    }

    public void ToggleHarpoonStats()
    {
        TogglePanel(harpoonPanel);
    }

    public void ToggleGeneralStats()
    {
        TogglePanel(generalPanel);
    }

    private void TogglePanel(GameObject panel)
    {
        if (activePanel == panel)
        {
            panel.SetActive(!panel.activeSelf);
        }
        else
        {
            if (activePanel != null)
            {
                activePanel.SetActive(false);
            }
            panel.SetActive(true);
            activePanel = panel;
        }
    }
}