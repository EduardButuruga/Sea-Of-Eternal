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
        int earned = ExperienceCurve.Reward(xp, playerStats.xpMultiplier);
        currentXP += earned;
        if (WaveManager.Instance?.Run is { } run)
            run.Experience += earned;

        if (currentXP >= xpToNextLevel)
        {
            LevelUp();
        }

        UpdateXPUI();
    }

    private void LevelUp()
    {
        currentXP -= xpToNextLevel;
        currentLevel++;
        xpToNextLevel = ExperienceCurve.RequiredForNextLevel(currentLevel);

        levelText.text = "Level: " + currentLevel;

        if (VoyageSounds.Current)
            VoyageSounds.Current.LevelUp();
        else if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound);
        }

        rewardSelection.ShowRewardSelection();
    }

    private void UpdateXPUI()
    {
        xpSlider.value = (float)currentXP / xpToNextLevel;
    }

    public void ResetLevel()
    {
        currentXP = 0;
        currentLevel = 1;
        xpToNextLevel = ExperienceCurve.FirstThreshold;

        UpdateXPUI();

        // Actualizează UI-ul pentru nivel
        levelText.text = "Level: " + currentLevel;
    }
}
