using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Mutable counters and status effects are shared only within the current voyage.
public sealed class CannonCombat
{
    private readonly WaveManager.VoyageTotals voyage;
    private readonly HashSet<IFlatDamageTarget> bleeding = new();
    private int meteorShots;
    public CannonBuild Build => new(voyage.Evolution, voyage.Market.Ammunition);
    public CannonCombat(WaveManager.VoyageTotals voyage) => this.voyage = voyage;

    public bool CountMeteor(bool enabled) => enabled && ++meteorShots % 5 == 0;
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
    private sealed class Volley
    {
        public readonly HashSet<IFlatDamageTarget> propagated = new();
        public bool spreadFire;
    }

    private readonly Volley volley;
    private ZoneHits embers, lava;

    // Each projectile and its shards share two damage slots per target and fire type.
    private sealed class ZoneHits
    {
        private readonly Dictionary<IFlatDamageTarget, (double first, double second)> next = new();

        public bool Allow(IFlatDamageTarget target)
        {
            double now = Time.timeAsDouble;
            next.TryGetValue(target, out var times);
            if (now + .0001 < times.first) return false;
            next[target] = (times.second, now + .5);
            return true;
        }
    }
    private WaveManager Manager => WaveManager.Instance;
    public bool Active => Manager && Manager.Run?.Cannon == combat && Manager.currentWave == wave;

    public CannonAttack(CannonCombat combat, GameObject prefab, CannonStats stats)
    {
        volley = new Volley();
        this.combat = combat;
        Build = combat.Build;
        this.prefab = prefab;
        this.stats = stats;
        wave = Manager.currentWave;
    }

    private CannonAttack(CannonAttack source)
    {
        combat = source.combat;
        Build = source.Build;
        prefab = source.prefab;
        stats = source.stats;
        wave = source.wave;
        volley = source.volley;
    }

    public void Launch(Vector2 point, Vector2 direction, Vector2 velocity, bool critical, Vector2 aim)
    {
        Bullet.Launch(prefab, point, direction, velocity, stats, critical, this);
        if (CannonCombat.ExtraShot(Build.Items))
            Bullet.Launch(prefab, point, Rotate(direction, 6), velocity, stats, critical, new CannonAttack(this));
        if (combat.CountMeteor(Build.Meteor)) Manager.StartCoroutine(Meteor(aim));
    }

    private float Damage => Build.Damage(stats.Damage);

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

    public static IFlatDamageTarget Nearest(Vector2 p, float radius, IFlatDamageTarget except, IFlatDamageTarget secondExcept = null)
    {
        IFlatDamageTarget best = null;
        float limit = radius * radius;
        foreach (var target in Nearby(p, radius))
        {
            float distance = (Position(target) - p).sqrMagnitude;
            if (target == except || target == secondExcept || distance >= limit) continue;
            best = target;
            limit = distance;
        }
        return best;
    }

    public bool AllowSecondary(IFlatDamageTarget target) =>
        volley.propagated.Contains(target) || (volley.propagated.Count < 8 && volley.propagated.Add(target));

    public void Impact(Vector2 p, IFlatDamageTarget victim, bool first, bool killed, float damage, bool critical = false)
    {
        if (Build.Explosive) Blast(p, 2.4f, damage * .5f, victim, Build.BlastWave);
        if (Build.Incendiary) Ignite(p, 1.8f, 3, .15f, spread: true, hits: embers ??= new ZoneHits());
        if (Build.Fragmentation && first) Scatter(p, Build.Shards, victim, true, critical && Build.FragmentationCombo);
        if (Build.Vortex)
        {
            if (Manager.CombatActive) Manager.StartCoroutine(Vortex(p));
        }
        else if (Build.Implosion)
        {
            CannonballEffects.Current?.Burst(p, 4, true);
            foreach (var target in Nearby(p, 4)) Pull(target, p, 1.45f);
            foreach (var target in Nearby(p, 1.8f))
                target.StrikeFrom(WeaponKind.HandCannon, Damage * .25f);
        }
        if (Build.Volcanic || (Build.Apocalypse && killed))
            LegendaryEffects.Strike(WeaponKind.HandCannon, p);
        if (Build.Volcanic) Ignite(p, 2.4f, 4, Build.LavaTickMultiplier, eruption: Build.Eruption, hits: lava ??= new ZoneHits());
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
        if (Build.BleedsOnHit) combat.Bleed(victim, Damage * .12f);
    }

    private void Blast(Vector2 p, float radius, float damage, IFlatDamageTarget except, bool wave)
    {
        radius *= Build.Radius;
        CannonballEffects.Current?.Burst(p, radius, false);
        if (wave) CannonballEffects.Current?.BlastWave(p, radius);
        foreach (var target in Nearby(p, radius))
        {
            if (target == except) continue;
            target.StrikeFrom(WeaponKind.HandCannon, damage);
            if (!target.Alive) continue;
            if (Build.Has(Ammo.BloodPowder)) combat.Bleed(target, Damage * .12f);
        }
    }

    private static void Pull(IFlatDamageTarget target, Vector2 center, float amount)
    {
        if (target is not maxHealth enemy || !enemy.TryGetComponent(out Rigidbody2D rb)) return;
        float space = Mathf.Max(0, Vector2.Distance(rb.position, center) - .55f);
        rb.position = Vector2.MoveTowards(rb.position, center, Mathf.Min(amount, space));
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
                Pull(target, center, 3f * Build.Pull * Time.fixedDeltaTime);
                if (hit) target.StrikeFrom(WeaponKind.HandCannon, Damage * .15f);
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
        Blast(p, 4, Damage * 4.5f, null, false);
        if (!Build.Aftershock) yield break;
        yield return new WaitForSeconds(.45f);
        if (Active) Blast(p, 4, Damage * 1.2f, null, false);
    }

    private void Scatter(Vector2 p, int count, IFlatDamageTarget origin, bool shards, bool critical = false)
    {
        IFlatDamageTarget first = null;
        for (int i = 0; i < count; i++)
        {
            var target = shards && i < 2 ? Nearest(p, 8, origin, first) : null;
            if (i == 0) first = target;
            Vector2 dir = target != null ? (Position(target) - p).normalized : Vector2.zero;
            if (dir == Vector2.zero) dir = Rotate(Vector2.right, 360f * i / count + 15);
            Bullet.Launch(prefab, p + dir * .32f, dir, Vector2.zero, stats, critical, this,
                shards ? ShotKind.Shard : ShotKind.Lava, origin, homingTarget: target);
        }
    }

    public void Ignite(Vector2 p, float radius, int seconds, float fraction) =>
        Ignite(p, radius, seconds, fraction, null);

    private void Ignite(Vector2 p, float radius, int seconds, float fraction, ZoneHits hits, bool spread = false, bool eruption = false)
    {
        Manager.StartCoroutine(FireZone(p, radius, seconds, Damage * fraction * Build.FireDamage, spread, eruption, hits));
    }

    private IEnumerator FireZone(Vector2 p, float radius, int seconds, float damage, bool spread, bool eruption, ZoneHits hits)
    {
        for (int i = 0; i < seconds * 2 && Active; i++)
        {
            CannonballEffects.Current?.FirePool(p, radius);
            foreach (var target in Nearby(p, radius))
            {
                if (hits != null && !hits.Allow(target)) continue;
                if (spread && Build.Wildfire && !volley.spreadFire)
                {
                    volley.spreadFire = true;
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
