using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Cannon : MonoBehaviour
{
    public Transform bulletSpawnPoint;
    public Transform bulletSpawnPointR; // Adaugă referința pentru al doilea punct de spawn

    public GameObject bulletPrefab;

    public Animator boatAnimator; // Referința la Animator-ul bărcii

    private bool isFiring = false;
    public AudioSource audioSource; // Componenta AudioSource
    public AudioClip shootSound; // Sunetul de împușcare
    public PlayerStats playerStats;

    // Adaugă variabilele pentru statusuri


    public PlayerCtrl playerController;


    private void Start()
    {
        if (playerStats == null)
        {
            playerStats = FindAnyObjectByType<PlayerStats>();
        }
        StartFiring();
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void Fire()
    {
        float horizontal = boatAnimator.GetFloat("Horizontal");
        float vertical = boatAnimator.GetFloat("Vertical");

        // Calculează unghiul de bază în funcție de direcția bărcii
        float baseAngle = Mathf.Atan2(vertical, horizontal) * Mathf.Rad2Deg;

        // Dacă direcția nu este definită clar (adică dacă barca nu se mișcă), folosește 0 ca unghi de bază
        if (horizontal == 0 && vertical == 0)
        {
            baseAngle = 0;
        }

        var stats = new CannonStats(playerStats, WeaponKind.DoubleCannon, Ammunition);
        for (int i = 0; i < stats.ShotsPerSide; i++)
        {
            float offset = stats.Spread(i);
            FireBullet(bulletSpawnPoint, baseAngle + offset, stats);
            FireBullet(bulletSpawnPointR, baseAngle + 180f + offset, stats);
        }

        if (audioSource && shootSound) audioSource.PlayOneShot(shootSound);
    }

    private void FireBullet(Transform spawnPoint, float angle, CannonStats stats)
    {
        spawnPoint.rotation = Quaternion.Euler(0, 0, angle);
        Bullet.Launch(bulletPrefab, spawnPoint.position, spawnPoint.up, Vector2.zero,
            stats, Random.value < stats.CriticalChance);
        if (CannonCombat.ExtraShot(Ammunition))
            Bullet.Launch(bulletPrefab, spawnPoint.position, Quaternion.Euler(0, 0, 6) * spawnPoint.up,
                Vector2.zero, stats, Random.value < stats.CriticalChance);
    }

    private Ammo Ammunition => WaveManager.Instance?.Run?.Market.Ammunition ?? Ammo.None;

    private IEnumerator AutoFire()
    {
        while (isFiring)
        {
            if (playerController.isActiveAndEnabled && !playerController.isInPort)
                Fire();
            yield return new WaitForSeconds(new CannonStats(playerStats, WeaponKind.DoubleCannon, Ammunition).Interval);
        }
    }

    public void StartFiring()
    {
        isFiring = true;
        StartCoroutine(AutoFire());
    }

    public void StopFiring()
    {
        isFiring = false;
        StopCoroutine(AutoFire());
    }
}
