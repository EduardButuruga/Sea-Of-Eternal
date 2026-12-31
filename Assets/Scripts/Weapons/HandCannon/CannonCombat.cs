using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Mutable counters and status effects are shared only within the current voyage.
public sealed class CannonCombat
{
    private readonly WaveManager.VoyageTotals voyage;
    private readonly HashSet<IFlatDamageTarget> bleeding = new();
    private int meteorShots;
    private float nextHotStreak;
    public CannonBuild Build => new(voyage.Evolution, voyage.Market.Ammunition);
    public CannonCombat(WaveManager.VoyageTotals voyage) => this.voyage = voyage;

    public bool CountMeteor(bool enabled) => enabled && ++meteorShots % 5 == 0;
    public bool SkipCooldown(bool triggered, float now)
    {
        if (!triggered || now < nextHotStreak) return false;
        nextHotStreak = now + 2;
        return true;
    }

    public static bool ExtraShot(Ammo items) => (items & Ammo.LuckyBullet) != 0 && Random.value < .1f;
    public bool IsBleeding(IFlatDamageTarget target) => bleeding.Contains(target);
    public void Bleed(IFlatDamageTarget target, float damage)
    {
        if (!target.Alive || !bleeding.Add(target)) return;
        WaveManager.Instance.StartCoroutine(BleedTicks(target, damage));
    }

    private IEnumerator BleedTicks(IFlatDamageTarget target, float damage)
    {
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(1);
            if (WaveManager.Instance.Run != voyage || !(target as Component) || !target.Alive) break;
            CannonballEffects.Current?.Embers(((Component)target).transform.position, .5f, Color.red);
            target.StrikeFrom(WeaponKind.HandCannon, damage);
        }
        bleeding.Remove(target);
    }
}

// One trigger pull owns its splash, shards and delayed effects. Secondary hits cannot spawn another volley.
public sealed class CannonAttack
{
    public readonly CannonBuild Build;
    private readonly CannonCombat combat;
    private readonly GameObject prefab;
    private readonly CannonStats stats;
    private readonly int wave;
    private readonly HashSet<IFlatDamageTarget> propagated = new();
    private bool spreadFire;
    private WaveManager Manager => WaveManager.Instance;
    public bool Active => Manager && Manager.Run?.Cannon == combat && Manager.currentWave == wave;

    public CannonAttack(CannonCombat combat, GameObject prefab, CannonStats stats)
    {
        this.combat = combat;
        Build = combat.Build;
        this.prefab = prefab;
        this.stats = stats;
        wave = Manager.currentWave;
    }

    public void Launch(Vector2 point, Vector2 direction, Vector2 velocity, bool critical, Vector2 aim)
    {
        Bullet.Launch(prefab, point, direction, velocity, stats, critical, this);
        if (CannonCombat.ExtraShot(Build.Items))
        {
            Bullet.Launch(prefab, point, Rotate(direction, 6), velocity, stats, critical, this);
            FreeReload = combat.SkipCooldown(Build.HotStreak, Time.time);
        }
        if (combat.CountMeteor(Build.Meteor)) Manager.StartCoroutine(Meteor(aim));
    }

    public bool FreeReload { get; private set; }

    private static Vector2 Rotate(Vector2 direction, float degrees) =>
        Quaternion.Euler(0, 0, degrees) * direction;

    private static IEnumerable<IFlatDamageTarget> Nearby(Vector2 p, float radius)
    {
        var seen = new HashSet<IFlatDamageTarget>();
        foreach (var hit in Physics2D.OverlapCircleAll(p, radius, LayerMask.GetMask("Enemy")))
        {
            var target = hit.GetComponentInParent<IFlatDamageTarget>();
            if (target != null && target.Alive && seen.Add(target)) yield return target;
        }
    }

    private static Vector2 Position(IFlatDamageTarget target) => ((Component)target).transform.position;

    public static IFlatDamageTarget Nearest(Vector2 p, float radius, IFlatDamageTarget except)
    {
        IFlatDamageTarget best = null;
        float limit = radius * radius;
        foreach (var target in Nearby(p, radius))
        {
            float distance = (Position(target) - p).sqrMagnitude;
            if (target == except || distance >= limit) continue;
            best = target;
            limit = distance;
        }
        return best;
    }

    public bool AllowSecondary(IFlatDamageTarget target) =>
        propagated.Contains(target) || (propagated.Count < 8 && propagated.Add(target));

    public void Impact(Vector2 p, IFlatDamageTarget victim, bool first, bool killed, float damage)
    {
        if (Build.Explosive) Blast(p, 2.4f, damage * .65f, victim, Build.BlastWave);
        if (Build.Incendiary) Ignite(p, 1.8f, 3, .15f, true);
        if (Build.Fragmentation && first) Scatter(p, Build.Shards, victim, true);
        if (Build.Vortex)
        {
            if (Manager.CombatActive) Manager.StartCoroutine(Vortex(p));
        }
        else if (Build.Implosion)
        {
            CannonballEffects.Current?.Burst(p, 4, true);
            foreach (var target in Nearby(p, 4)) Displace(target, p, -1.45f);
        }
        if (Build.Volcanic || (Build.Apocalypse && killed))
            LegendaryEffects.Strike(WeaponKind.HandCannon, p);
        if (Build.Volcanic) Ignite(p, 2.4f, 4, .22f, false, Build.Eruption);
        if (Build.Apocalypse && killed)
        {
            Blast(p, 3, damage, victim, false);
            if (Build.PowderTrail && combat.IsBleeding(victim))
            {
                var next = Nearest(p, 8, victim);
                if (next != null)
                {
                    Vector2 end = Position(next);
                    for (int i = 0; i < 5; i++) Ignite(Vector2.Lerp(p, end, i / 4f), .95f, 2, .08f);
                }
            }
        }
        if (Build.Explosive && Build.Has(Ammo.BloodPowder)) combat.Bleed(victim, stats.Damage * .12f);
    }

    private void Blast(Vector2 p, float radius, float damage, IFlatDamageTarget except, bool push)
    {
        radius *= Build.Radius;
        CannonballEffects.Current?.Burst(p, radius, false);
        if (push) CannonballEffects.Current?.BlastWave(p, radius);
        foreach (var target in Nearby(p, radius))
        {
            if (target == except) continue;
            target.StrikeFrom(WeaponKind.HandCannon, damage);
            if (!target.Alive) continue;
            if (Build.Has(Ammo.BloodPowder)) combat.Bleed(target, stats.Damage * .12f);
            if (push && Vector2.Distance(Position(target), p) >= radius * .6f)
                Displace(target, p, 1.1f);
        }
    }

    private static void Displace(IFlatDamageTarget target, Vector2 center, float amount)
    {
        if (target is not maxHealth enemy || !enemy.TryGetComponent(out Rigidbody2D rb)) return;
        Vector2 delta = rb.position - center;
        float distance = amount < 0 ? Mathf.Min(-amount, Mathf.Max(0, delta.magnitude - .55f)) : amount;
        rb.position += delta.normalized * (amount < 0 ? -distance : distance);
    }

    private IEnumerator Vortex(Vector2 center)
    {
        const float radius = 4f, interval = .5f;
        const int ticks = 6;
        CannonballEffects.Current?.Whirlpool(center, radius, ticks * interval);
        var colliders = new List<Collider2D>(32);
        var seen = new HashSet<IFlatDamageTarget>();
        var filter = new ContactFilter2D();
        filter.SetLayerMask(LayerMask.GetMask("Enemy"));
        filter.useTriggers = Physics2D.queriesHitTriggers;
        var step = new WaitForFixedUpdate();
        int applied = 0;
        float elapsed = 0;
        while (applied < ticks)
        {
            yield return step;
            if (!Active || !Manager.CombatActive) yield break;
            elapsed += Time.fixedDeltaTime;
            bool hit = elapsed + .0001f >= (applied + 1) * interval;
            if (hit) applied++;
            Physics2D.OverlapCircle(center, radius, filter, colliders);
            seen.Clear();
            foreach (var collider in colliders)
            {
                if (!collider) continue;
                var target = collider.GetComponentInParent<IFlatDamageTarget>();
                if (target == null || !target.Alive || !seen.Add(target)) continue;
                Displace(target, center, -3f * Build.Pull * Time.fixedDeltaTime);
                if (hit) target.StrikeFrom(WeaponKind.HandCannon, stats.Damage * .15f);
            }
        }
    }

    private IEnumerator Meteor(Vector2 p)
    {
        var start = p + new Vector2(5, 10);
        for (float t = 0; t < .55f && Active; t += Time.deltaTime)
        {
            if (Time.deltaTime > 0) CannonballEffects.Current?.Embers(Vector2.Lerp(start, p, t * t / .3025f), .84f, Color.yellow);
            yield return null;
        }
        if (!Active) yield break;
        LegendaryEffects.Strike(WeaponKind.HandCannon, p);
        Blast(p, 4, stats.Damage * 3, null, false);
        if (!Build.Aftershock) yield break;
        yield return new WaitForSeconds(.45f);
        if (Active) Blast(p, 4, stats.Damage * 1.2f, null, false);
    }

    private void Scatter(Vector2 p, int count, IFlatDamageTarget origin, bool shards)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Rotate(Vector2.right, 360f * i / count + 15);
            Bullet.Launch(prefab, p + dir * .32f, dir, Vector2.zero, stats, false, this,
                shards ? ShotKind.Shard : ShotKind.Lava, origin);
        }
    }

    public void Ignite(Vector2 p, float radius, int seconds, float fraction, bool spread = false, bool eruption = false)
    {
        Manager.StartCoroutine(FireZone(p, radius, seconds, stats.Damage * fraction * Build.FireDamage, spread, eruption));
    }

    private IEnumerator FireZone(Vector2 p, float radius, int seconds, float damage, bool spread, bool eruption)
    {
        for (int i = 0; i < seconds * 2 && Active; i++)
        {
            CannonballEffects.Current?.FirePool(p, radius);
            foreach (var target in Nearby(p, radius))
            {
                if (spread && Build.Wildfire && !spreadFire)
                {
                    spreadFire = true;
                    var other = Nearest(Position(target), 4, target);
                    if (other != null && AllowSecondary(other)) Ignite(Position(other), 1, 2, .1f);
                }
                if (target.Alive) target.StrikeFrom(WeaponKind.HandCannon, damage);
            }
            yield return new WaitForSeconds(.5f);
        }
        if (eruption && Active) Scatter(p, 3, null, false);
    }
}

public enum ShotKind { Main, Shard, Lava }
