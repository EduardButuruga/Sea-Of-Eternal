using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A field owns all timers, mines and damage zones for one wave.
public sealed class BarrelField : MonoBehaviour
{
    public const int ZoneLimit = 24, ChainLimit = 8;
    private readonly List<ExplosiveBarrel> barrels = new();
    private readonly Dictionary<IFlatDamageTarget, Affliction> effects = new();
    private float nextScan;
    public int Zones { get; private set; }
    private static readonly Color Amber = new(1,.55f,.08f);
    private WaveManager.VoyageTotals Run => WaveManager.Instance.Run;
    private BarrelBuild Build => new(Run.Evolution, Run.Market.Ammunition);

    public void Clear()
    {
        enabled = false;
        StopAllCoroutines();
        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        barrels.Clear();
        effects.Clear();
        Zones = 0;
    }

    internal void Register(ExplosiveBarrel barrel)
    {
        barrel.transform.SetParent(transform, true);
        barrels.Add(barrel);
    }
    internal void Remove(ExplosiveBarrel barrel) => barrels.Remove(barrel);

    private static Vector2 Position(IFlatDamageTarget target) => ((Component)target).transform.position;
    private static bool Live(IFlatDamageTarget target) => (target as Component) && target.Alive;

    private static IEnumerable<IFlatDamageTarget> Nearby(Vector2 p, float radius)
    {
        var seen = new HashSet<IFlatDamageTarget>();
        foreach (var hit in Physics2D.OverlapCircleAll(p, radius, LayerMask.GetMask("Enemy")))
        {
            var target = hit.GetComponentInParent<IFlatDamageTarget>();
            if (Live(target) && seen.Add(target)) yield return target;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0 || Time.time < nextScan) return;
        nextScan = Time.time + .1f;
        var build = Build;
        for (int i = barrels.Count-1; i >= 0; i--)
        {
            var mine = barrels[i];
            if (!mine || !mine.Ready || (!mine.Small && !build.Minefield)) continue;
            var p = mine.Point;
            float radius = mine.Small ? 1 : 1.65f;
            CannonballEffects.Current?.Fuse(p + Vector2.up * .45f, Amber);
            foreach (var target in Nearby(p, radius))
            {
                Trigger(mine);
                return;
            }
            if (!build.Tripwire || mine.Small) continue;
            for (int j = i-1; j >= 0; j--)
            {
                var other = barrels[j];
                if (!other || !other.Ready || other.Small) continue;
                float length = Vector2.Distance(p, other.Point);
                if (length > 8) continue;
                for (int n = 1; n < length * 2; n++)
                    CannonballEffects.Current?.Fuse(Vector2.Lerp(p, other.Point, n / (length * 2)), Amber);
                var contact = Physics2D.Linecast(p, other.Point, LayerMask.GetMask("Enemy"));
                if (contact && Live(contact.collider.GetComponentInParent<IFlatDamageTarget>()))
                {
                    Trigger(mine);
                    if (other.Ready) Trigger(other);
                    return;
                }
                break;
            }
        }
    }

    internal void Trigger(ExplosiveBarrel barrel)
    {
        if (!enabled || !barrel.Ready) return;
        var stats = new BarrelStats(barrel.playerStats);
        float radius = stats.Radius * Run.Cannon.Build.Radius;
        var p = barrel.Point;
        var build = Build;
        Blast(barrel, radius, stats.Damage, !barrel.Small);
        if (barrel.Small) return;
        LegendaryEffects.Strike(WeaponKind.Barrels, p);

        if (build.Napalm || build.Plague)
            Pool(p, radius, stats.Damage, build.Plague, build.OilSlick, build.Sticky);
        if (build.Firebreak && Zones < ZoneLimit)
            StartCoroutine(Ring(p, radius * 1.6f, stats.Damage * build.Heat, build.Flashover));

        var queue = new List<ExplosiveBarrel>();
        for (int i = 0; i < build.Mines; i++)
        {
            Vector2 offset = i == 3 ? Vector2.zero :
                (Vector2)(Quaternion.Euler(0,0,i*120+15) * Vector2.right) * radius * (build.Ring ? 1 : .75f);
            var prefab = barrel.playerStats.GetComponent<PlayerCtrl>().explosiveBarrelPrefab;
            var mine = Instantiate(prefab, p + offset, Quaternion.identity).GetComponent<ExplosiveBarrel>();
            mine.MakeMine(build.Ring);
            if (build.Ring) queue.Add(mine);
        }
        if (build.DeathField)
        {
            Collect(p, queue);
            int first = queue.Count;
            for (int i = 0; i < first && queue.Count < ChainLimit; i++) Collect(queue[i].Point, queue);
        }
        if (queue.Count > 0 || build.FinalFuse)
            StartCoroutine(Chain(queue, p, radius, stats.Damage, build.FinalFuse));
    }

    private void Collect(Vector2 center, List<ExplosiveBarrel> queue)
    {
        foreach (var other in barrels)
        {
            if (queue.Count >= ChainLimit) return;
            if (!other || other.Scheduled || Vector2.Distance(other.Point, center) > 6) continue;
            other.Scheduled = true;
            queue.Add(other);
        }
    }

    private IEnumerator Chain(List<ExplosiveBarrel> queue, Vector2 p, float radius, float damage, bool final)
    {
        foreach (var other in queue)
        {
            yield return new WaitForSeconds(.23f);
            if (!other) continue;
            p = other.Point;
            Blast(other, radius, damage, false);
        }
        if (!final) yield break;
        yield return new WaitForSeconds(.24f);
        CannonballEffects.Current?.Burst(p, radius, false);
        foreach (var target in Nearby(p, radius)) target.StrikeFrom(WeaponKind.Barrels, damage * .5f);
    }

    private void Blast(ExplosiveBarrel barrel, float radius, float damage, bool primary)
    {
        barrels.Remove(barrel);
        barrel.Detonate();
        Vector2 p = barrel.Point;
        if (barrel.Small) { radius *= .58f; damage *= .45f; }
        var build = Build;
        if (build.Minefield || build.Napalm || build.Plague)
            CannonballEffects.Current?.Burst(p, radius, false);
        var infection = primary && build.BlackDeath ? new Infection(damage, build.RedPlague) : null;
        foreach (var target in Nearby(p, radius))
        {
            var actor = (Component)target;
            if (damage > 0 && actor.TryGetComponent(out Collider2D collider))
                EnemyImpact.Apply(actor, collider, p, Position(target) - p, true);
            if (infection != null) Infect(target, infection, 0);
            target.StrikeFrom(WeaponKind.Barrels, damage);
            if (!Live(target)) continue;
            if (Run.Cannon.Build.Has(Ammo.BloodPowder)) Run.Cannon.Bleed(target, damage * .12f);
            if (primary && build.Corrosion)
            {
                var status = Status(target);
                status.corroded = Time.time + 3;
                status.breach = build.Breach;
            }
            if (primary && build.Hellwater) Trail(target, damage, build.Molten, true);
        }
    }

    private IEnumerator Ring(Vector2 p, float radius, float damage, bool flashover)
    {
        Zones++;
        for (int pass = 0; pass < (flashover ? 2 : 1); pass++)
        {
            var hit = new HashSet<IFlatDamageTarget>();
            for (int i = 1; i <= 12; i++)
            {
                float r = radius * (pass == 0 ? i : 13-i) / 12;
                CannonballEffects.Current?.BarrelRing(p, r, Amber);
                foreach (var target in Nearby(p, r + .35f))
                    if (Mathf.Abs(Vector2.Distance(Position(target), p) - r) <= radius/12+.65f && hit.Add(target))
                        target.StrikeFrom(WeaponKind.Barrels, damage * (pass == 0 ? .5f : .15f));
                yield return new WaitForSeconds(.06f);
            }
        }
        Zones--;
    }

    private void Pool(Vector2 p, float radius, float damage, bool toxic, bool oil, bool sticky, bool wake = false, bool slow = false)
    {
        if (Zones >= ZoneLimit) return;
        StartCoroutine(PoolTicks(p, radius, damage * (toxic ? 1 : Build.Heat), toxic, oil, sticky, wake, slow));
    }

    private IEnumerator PoolTicks(Vector2 p, float radius, float damage, bool toxic, bool oil, bool sticky, bool wake, bool slow)
    {
        Zones++;
        var previous = new HashSet<IFlatDamageTarget>();
        for (int i = 0; i < (wake ? 4 : 8); i++)
        {
            if (toxic) CannonballEffects.Current?.PoisonPool(p, radius);
            else CannonballEffects.Current?.FirePool(p, radius);
            if (i == 0 && !wake) yield return new WaitForSeconds(.25f);
            var inside = new HashSet<IFlatDamageTarget>();
            foreach (var target in Nearby(p, radius))
            {
                inside.Add(target);
                if (slow) Status(target).slowed = Time.time + .6f;
                target.StrikeFrom(WeaponKind.Barrels, damage * (wake ? .055f : .12f));
            }
            if (sticky || oil)
            {
                foreach (var old in previous)
                {
                    if (inside.Contains(old) || !Live(old)) continue;
                    if (sticky) StartCoroutine(Poison(old, damage, 4));
                    if (oil) { Trail(old, damage / Build.Heat, false, false); oil = false; }
                }
                previous = inside;
            }
            yield return new WaitForSeconds(!wake && i == 7 ? .25f : .5f);
        }
        Zones--;
    }

    private void Trail(IFlatDamageTarget target, float damage, bool slow, bool ignite)
    {
        var status = Status(target);
        if (ignite && status.burning) return;
        if (ignite) status.burning = true;
        StartCoroutine(Wake(target, status, damage, slow, ignite));
    }

    private IEnumerator Wake(IFlatDamageTarget target, Affliction status, float damage, bool slow, bool ignite)
    {
        Vector2 last = Position(target);
        for (int i = 0; i < 6 && Live(target); i++)
        {
            var p = Position(target);
            CannonballEffects.Current?.Embers(p, .65f, Amber);
            if (i % 3 == 0 || Vector2.Distance(last, p) >= .9f)
            {
                Pool(p, 1, damage, false, false, false, true, slow);
                last = p;
            }
            if (ignite) target.StrikeFrom(WeaponKind.Barrels, damage * .07f * Build.Heat);
            yield return new WaitForSeconds(.4f);
        }
        if (ignite) status.burning = false;
    }

    private sealed class Affliction
    {
        public float corroded, slowed;
        public bool breach, burning;
        public Infection infection;
        public int generation;
    }

    private Affliction Status(IFlatDamageTarget target)
    {
        if (!effects.TryGetValue(target, out var status)) effects.Add(target, status = new Affliction());
        return status;
    }

    public static float Modify(IFlatDamageTarget target, float amount)
    {
        var field = WaveManager.Instance?.Barrels;
        if (!field || amount <= 0 || !field.effects.TryGetValue(target, out var status) || Time.time >= status.corroded)
            return amount;
        float multiplier = status.breach ? 1.4f : 1.2f;
        status.breach = false;
        return amount * multiplier;
    }

    public static float Speed(Component actor)
    {
        var field = WaveManager.Instance?.Barrels;
        return field && field.effects.Count > 0 && actor.TryGetComponent(out IFlatDamageTarget target)
            && field.effects.TryGetValue(target, out var status) && Time.time < status.slowed ? .8f : 1;
    }

    private sealed class Infection
    {
        public readonly float damage;
        public bool red;
        public int remaining = ChainLimit;
        public Infection(float damage, bool red) { this.damage = damage; this.red = red; }
    }

    private void Infect(IFlatDamageTarget target, Infection infection, int generation)
    {
        var status = Status(target);
        if (status.infection != null) return;
        status.infection = infection;
        status.generation = generation;
        StartCoroutine(Poison(target, infection.damage, 8, status));
    }

    private IEnumerator Poison(IFlatDamageTarget target, float damage, int ticks, Affliction status = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            yield return new WaitForSeconds(.5f);
            if (!Live(target)) break;
            CannonballEffects.Current?.PoisonPool(Position(target), .65f);
            target.StrikeFrom(WeaponKind.Barrels, damage * .1f);
        }
        if (status != null) status.infection = null;
    }

    public void OnKill(IFlatDamageTarget target)
    {
        if (!effects.Remove(target, out var status) || status.infection == null || status.generation >= 2) return;
        var infection = status.infection;
        int count = infection.red ? 3 : 1;
        foreach (var next in Nearby(Position(target), 4))
        {
            if (infection.remaining == 0 || count == 0) break;
            if (effects.TryGetValue(next, out var other) && other.infection != null) continue;
            infection.red = false;
            infection.remaining--;
            count--;
            Infect(next, infection, status.generation + 1);
            CannonballEffects.Current?.PoisonPool(Position(next), 1.2f);
        }
    }
}
