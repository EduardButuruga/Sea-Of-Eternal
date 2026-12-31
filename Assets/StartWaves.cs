using UnityEngine;

public class StartWaves : MonoBehaviour
{
    public PlayerStats playerStats;
    public PlayerStatsPort playerStatsPort;
    public WaveManager waveManager;
    public bool Activ = true;
    public WaveTimer waveTimer;
    public PlayerCtrl playerController;
    public GameObject port;
    public float activationDistance = 5f;

    public GameObject player;
    public AudioSource audioSource;
    public AudioClip shootSound;

    void Update()
    {
        if (Vector3.Distance(player.transform.position, transform.position) >= activationDistance)
        {
            TogglePort();
        }
    }

    void TogglePort()
    {
        if (port != null)
        {
            port.SetActive(!port.activeSelf);
        }
    }
    private void OnMouseDown()
    {
        if (VoyageHud.ComboMenuOpen) return;
        Depart(null);
    }

    internal void Depart(WaveManager.VoyageTotals voyage)
    {
        if (!Activ || playerStats.InVoyage) return;
        if (!playerStats.permanentStats) playerStats.permanentStats = playerStatsPort;
        playerStats.BeginVoyage();
        Activ = false;

        if (waveManager != null) waveManager.StartWaves(voyage);
        if (waveTimer != null) waveTimer.StartTimer();
        if (playerController != null) playerController.isInPort = false;
        if (audioSource != null && shootSound != null) audioSource.PlayOneShot(shootSound);
    }

    public void ResetActiv()
    {
        Activ = true;
    }
}
