using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SaveLoadUI : MonoBehaviour
{
    public Button saveButton;
    public Button loadButton;
    public PlayerStats playerStats;
    public UnlockManager unlockManager;
    public Prices prices;
    public SaveLoadManager saveLoadManager;
    public CoinManager coinManager;
    public Text confirmText;
    public float confirmTextDuration = 2f;

    private void OnDisable()
    {
        confirmText.gameObject.SetActive(false);
    }

    private void Start()
    {
        confirmText.gameObject.SetActive(false);
    }
    public void SaveGame()
    {
        bool success = saveLoadManager.SaveGame(playerStats, unlockManager, prices, coinManager);
        confirmText.text = success ? "Game Saved!" : "Save failed";
        StopAllCoroutines();
        StartCoroutine(ShowConfirmText());
    }
    public void LoadGame()
    {
        if (playerStats.InVoyage) return;
        bool success = saveLoadManager.LoadGame(playerStats, unlockManager, prices, coinManager);
        confirmText.text = success ? "Game Loaded!" : "Load failed";
        StopAllCoroutines();
        StartCoroutine(ShowConfirmText());
    }

    private IEnumerator ShowConfirmText()
    {
        confirmText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(confirmTextDuration);
        confirmText.gameObject.SetActive(false);
    }
}
