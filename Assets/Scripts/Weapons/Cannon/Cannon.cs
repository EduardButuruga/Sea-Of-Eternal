using System.Collections;
using UnityEngine;

public class Cannon : MonoBehaviour
{
    public Transform bulletSpawnPoint, bulletSpawnPointR;
    public GameObject bulletPrefab;
    public Animator boatAnimator;
    public AudioSource audioSource;
    public AudioClip shootSound;
    public PlayerStats playerStats;
    public PlayerCtrl playerController;

    private Coroutine timer;
    private WaveManager.VoyageTotals voyage;
    private int number;
    private int? lastTier;
    private readonly int[] sectors = new int[24];

    private void OnEnable()
    {
        if (!playerStats) playerStats = FindAnyObjectByType<PlayerStats>();
        if (!audioSource) audioSource = GetComponent<AudioSource>();
        StartFiring();
    }

    private void OnDisable() => StopFiring();
    public void StartFiring() => timer ??= StartCoroutine(AutoFire());
    public void StopFiring()
    {
        StopAllCoroutines();
        timer = null;
    }

    private bool Ready => playerController && playerController.isActiveAndEnabled &&
        !playerController.isInPort && Time.timeScale > 0 && WaveManager.Instance?.Run != null;

    private IEnumerator AutoFire()
    {
        while (true)
        {
            if (!Ready) { yield return null; continue; }
            var run = WaveManager.Instance.Run;
            var build = new BroadsideBuild(run.Evolution, run.Market.Ammunition);
            int? tier = build.Active ? run.Evolution.Legendary ?? (run.Evolution.Specialization.HasValue ? -1 : -2) : null;
            if (voyage != run || tier != lastTier) number = 0;
            voyage = run;
            lastTier = tier;
            var stats = new CannonStats(playerStats, WeaponKind.DoubleCannon, build.Items);
            float interval = build.Interval(stats.Interval);
            var volley = new BroadsideVolley(run, build, stats, ++number, bulletPrefab);
            float angle = Mathf.Atan2(boatAnimator.GetFloat("Vertical"), boatAnimator.GetFloat("Horizontal")) * Mathf.Rad2Deg + 90;
            float left = angle, right = angle + 180;
            if (build.Tracking) Track(ref left, ref right, build.Hurricane, stats.Speed);
            LegendaryEffects.Strike(WeaponKind.DoubleCannon, playerStats.transform.position);
            Fire(volley, left, right, 1, false);
            if (build.Echo(number)) StartCoroutine(Repeat(volley, left, right, interval, false));
            if (build.Spiral(number)) StartCoroutine(Repeat(volley, left, right, interval, true));
            if (audioSource && shootSound) audioSource.PlayOneShot(shootSound);
            yield return new WaitForSeconds(interval);
        }
    }

    private IEnumerator Repeat(BroadsideVolley volley, float left, float right, float interval, bool reverse)
    {
        yield return new WaitForSeconds(Mathf.Min(.25f, interval * (reverse ? .55f : .32f)));
        if (Ready && volley.Active) Fire(volley, left, right, reverse ? .35f : .4f, reverse);
    }

    // One angular histogram per volley, independent of gun count.
    private void Track(ref float left, ref float right, bool ring, float speed)
    {
        System.Array.Clear(sectors, 0, sectors.Length);
        Vector2 center = transform.position;
        foreach (var hit in Physics2D.OverlapCircleAll(center, Mathf.Min(32, speed * 3), LayerMask.GetMask("Enemy")))
        {
            if (hit.GetComponentInParent<IFlatDamageTarget>()?.Alive != true) continue;
            Vector2 d = (Vector2)hit.transform.position - center;
            int bin = Mathf.RoundToInt((Mathf.Atan2(d.y,d.x) * Mathf.Rad2Deg - left) / 15);
            sectors[(bin + 48) % 24]++;
        }
        int Best(int first, int count)
        {
            int best = 0, score = 0;
            for (int i = first; i < first + count; i++)
            {
                int n = (i + 24) % 24;
                int value = sectors[n] * 2 + sectors[(n+23)%24] + sectors[(n+1)%24];
                if (value > score) { score = value; best = i; }
            }
            return score > 0 ? best : first + count / 2;
        }
        float axis = left;
        left = axis + Best(-6, ring ? 24 : 12) * 15;
        right = ring ? left + 180 : axis + Best(6, 12) * 15;
    }

    private IEnumerator Starboard(BroadsideVolley volley, float axis, float power, bool reverse)
    {
        yield return new WaitForSeconds(Mathf.Min(.14f, volley.Stats.Interval * .2f));
        if (Ready && volley.Active) FireSide(volley, bulletSpawnPointR.position, axis, power, reverse);
    }

    private void Fire(BroadsideVolley volley, float left, float right, float power, bool reverse)
    {
        FireSide(volley, bulletSpawnPoint.position, left, power, reverse);
        if (volley.Build.Active && !volley.Build.Sync && !volley.Build.Hurricane)
            StartCoroutine(Starboard(volley, right, power, reverse));
        else FireSide(volley, bulletSpawnPointR.position, right, power, reverse);
    }

    private void FireSide(BroadsideVolley volley, Vector2 origin, float axis, float power, bool reverse)
    {
        var build = volley.Build;
        int guns = build.Guns(volley.Stats.ShotsPerSide);
        if (build.Heavy(volley.Number) && power == 1) volley.Shoot(origin, axis, 2, 0, true);
        for (int i = 0; i < guns; i++)
        {
            float angle = axis + build.Angle(i, guns, volley.Number, reverse);
            volley.Shoot(origin, angle, power);
            if (build.Scatter)
            {
                volley.Shoot(origin, angle - 12, power * .55f, build.CrossPattern ? 24 : 0);
                volley.Shoot(origin, angle + 12, power * .55f, build.CrossPattern ? -24 : 0);
            }
            if (power == 1 && CannonCombat.ExtraShot(build.Items)) volley.Shoot(origin, angle + 6, power);
        }
    }
}
