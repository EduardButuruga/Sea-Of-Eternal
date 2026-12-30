using UnityEngine;
using UnityEngine.UI;

public class PlayerXp : MonoBehaviour
{
    public int currentXP = 0;
    public int currentLevel = 1;
    public int xpToNextLevel = ExperienceCurve.FirstThreshold;
    public Slider xpSlider; // Referință către bara de XP
    public Text levelText; // Referință către textul pentru nivel
    public RewardSelection rewardSelection;
    public PlayerStats playerStats;

    public AudioSource audioSource; // Componenta AudioSource
    public AudioClip shootSound; // Sunetul de împușcare
    private bool burstPending;

    void Start()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        xpToNextLevel = ExperienceCurve.RequiredForNextLevel(currentLevel);
        UpdateXPUI();
    }

    public void AddXP(int xp)
    {
        if (!playerStats.InVoyage || playerStats.currentHealth <= 0 || xp <= 0) return;
        int earned = ExperienceCurve.Reward(xp, playerStats.xpMultiplier);
        currentXP += earned;
        if (WaveManager.Instance?.Run is { } run)
            run.Experience += earned;

        while (currentXP >= xpToNextLevel)
        {
            currentXP -= xpToNextLevel;
            currentLevel++;
            xpToNextLevel = ExperienceCurve.RequiredForNextLevel(currentLevel);
            LevelBonuses.Apply(playerStats, currentLevel, currentLevel % 5 == 0 ? PrimaryWeapon() : null);
            burstPending = true;
        }

        if (burstPending) levelText.text = $"Lv. {currentLevel}";
        UpdateXPUI();
    }

    private ShipStat? PrimaryWeapon()
    {
        if (!rewardSelection) return null;
        var weapons = rewardSelection.weaponUnlocks;
        var equipped = rewardSelection.checkboxCtrl;
        if (!weapons || !equipped) return null;
        if (weapons.isHandCannonUnlocked && equipped.HandCannon.isOn) return ShipStat.HandCannonDamage;
        if (weapons.isDoubleCannonUnlocked && equipped.DoubleCannon.isOn) return ShipStat.DoubleCannonDamage;
        if (weapons.isBarrelUnlocked && equipped.Barrel.isOn) return ShipStat.BarrelDamage;
        return null;
    }

    // Multiple kills in one frame share one burst and sound.
    private void LateUpdate()
    {
        if (!burstPending) return;
        burstPending = false;
        if (CannonballEffects.Current && TryGetComponent(out SpriteRenderer hull))
            CannonballEffects.Current.LevelBurst(hull);

        if (VoyageSounds.Current)
            VoyageSounds.Current.LevelUp();
        else if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound);
        }
    }

    private void UpdateXPUI()
    {
        xpSlider.value = (float)currentXP / xpToNextLevel;
    }

    public void ResetLevel()
    {
        burstPending = false;
        currentXP = 0;
        currentLevel = 1;
        xpToNextLevel = ExperienceCurve.FirstThreshold;

        UpdateXPUI();

        // Actualizează UI-ul pentru nivel
        levelText.text = "Level: " + currentLevel;
    }
}
