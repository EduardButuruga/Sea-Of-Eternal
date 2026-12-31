using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hooks share their hit lists. A cast can finish reeling while its storm is still active.
public sealed class HarpoonAttack : MonoBehaviour
{
    private HarpoonController owner;
    private HarpoonBuild build;
    private SpriteRenderer model;
    private float damage;
    private int hooks, effects;
    private bool impactTriggered;
    private readonly HashSet<IFlatDamageTarget> pierced = new(), returned = new(), net = new(), rammed = new(), chained = new();
    private readonly List<IFlatDamageTarget> hooked = new();
    private static readonly Color Electric = new(.25f,.93f,1);
    private static readonly Color Teal = new(.11f,.88f,.72f);
    private static readonly Color Gold = new(1,.73f,.22f);
    private Vector2 Ship => owner.boat.position;
    private GameObject Scope => transform.parent.gameObject;
    private static int Enemies => LayerMask.GetMask("Enemy");
    private static Vector2 Pos(IFlatDamageTarget t) => ((Component)t).transform.position;
    private static bool Alive(IFlatDamageTarget t) => (t as Component) && t.Alive;

    public void Launch(HarpoonController controller, Vector2 point, HarpoonBuild choices)
    {
        owner = controller;
        build = choices;
        model = owner.harpoon.GetComponent<SpriteRenderer>();
        damage = 18 * owner.playerStats.dmgMultiplier;
        hooks = build.Kraken ? 3 : 1;
        float reach = owner.playerStats.maxDistance;
        Vector2 direction = (point - Ship).normalized;
        var reserved = new HashSet<IFlatDamageTarget>();
        for (int i = 0; i < hooks; i++)
        {
            var target = Nearest(point, i == 0 ? 1.25f : 6, reserved, reach, i != 0);
            if (target != null) reserved.Add(target);
            Vector2 ray = target != null ? (Pos(target) - Ship).normalized :
                (Vector2)(Quaternion.Euler(0,0,i == 0 ? 0 : i == 1 ? -24 : 24) * direction);
            StartCoroutine(Fly(ray, target));
        }
    }

    private IFlatDamageTarget Nearest(Vector2 point, float radius, HashSet<IFlatDamageTarget> skip, float reach = float.MaxValue, bool spread = false)
    {
        IFlatDamageTarget closest = null;
        float best = float.MaxValue;
        foreach (var hit in Physics2D.OverlapCircleAll(point, radius, Enemies))
        {
            var t = hit.GetComponentInParent<IFlatDamageTarget>();
            if (!Alive(t) || skip.Contains(t) || Vector2.Distance(Pos(t), Ship) > reach) continue;
            float distance = Vector2.Distance(point, Pos(t));
            if (distance > radius) continue;
            // Keep the Kraken's extra ropes apart when several enemies share the same bearing.
            if (spread)
            {
                Vector2 ray = (Pos(t) - Ship).normalized;
                foreach (var other in skip)
                    if (Vector2.Dot(ray, (Pos(other)-Ship).normalized) > .985f) distance += 6;
            }
            if (distance >= best) continue;
            closest = t;
            best = distance;
        }
        return closest;
    }

    private IEnumerator Fly(Vector2 ray, IFlatDamageTarget desired)
    {
        var tip = new GameObject("Hook").AddComponent<SpriteRenderer>();
        tip.transform.SetParent(transform);
        tip.sprite = model.sprite;
        tip.sharedMaterial = model.sharedMaterial;
        tip.sortingLayerID = model.sortingLayerID;
        tip.sortingOrder = 25;
        tip.transform.localScale = owner.harpoon.transform.lossyScale;
        var cable = Line("Cable", build.Thunder ? Electric : build.Kraken ? Teal : Gold, .055f, 2);
        Vector2 start = Ship, point = start;
        IFlatDamageTarget caught = null;
        bool back = false, boarded = false;
        while (true)
        {
            var stats = new HarpoonStats(owner.playerStats);
            Vector2 last = point;
            point = back ? Vector2.MoveTowards(point, Ship, stats.ReturnSpeed * Time.deltaTime) :
                Vector2.MoveTowards(point, start + ray * stats.Reach, stats.LaunchSpeed * Time.deltaTime);
            tip.transform.position = point;
            tip.transform.right = ray;
            cable.SetPosition(0, Ship);
            cable.SetPosition(1, point);
            if (point != last)
            {
                foreach (var contact in Physics2D.CircleCastAll(last, owner.detectionRadius, point-last,
                    Vector2.Distance(last,point), Enemies))
                {
                    var t = contact.collider.GetComponentInParent<IFlatDamageTarget>();
                    if (!Alive(t)) continue;
                    if (!back)
                    {
                        if (pierced.Add(t)) Strike(t);
                        if (!Alive(caught) && Alive(t) && !hooked.Contains(t) && (!Alive(desired) || desired == t))
                        {
                            caught = t;
                            Connect(t);
                        }
                    }
                    else
                    {
                        if (build.Rebound && returned.Add(t)) t.StrikeFrom(WeaponKind.Harpoon, damage * .65f);
                        if (t != caught && Alive(t) && Alive(caught) && caught is maxHealth &&
                            (build.Ram || build.Boarding && !boarded) && rammed.Add(t))
                        {
                            t.StrikeFrom(WeaponKind.Harpoon, damage);
                            boarded = true;
                        }
                    }
                }
                if (build.Net || build.Sweep)
                {
                    foreach (var hit in Physics2D.LinecastAll(Ship, point, Enemies))
                    {
                        var t = hit.collider.GetComponentInParent<IFlatDamageTarget>();
                        if (!Alive(t) || !net.Add(t)) continue;
                        if (build.Sweep) HarpoonStatus.Apply(t, Scope, 1.5f, false);
                        if (build.Net) { Flash(Ship, Pos(t)); t.StrikeFrom(WeaponKind.Harpoon, damage * .45f); }
                    }
                }
            }

            if (back && (build.Reaper || build.Ram) && caught is maxHealth enemy && Alive(caught))
            {
                Vector2 offset = Pos(caught) - Ship;
                if (offset.magnitude > 2 && Vector2.Distance(Ship, point) < offset.magnitude)
                {
                    Vector2 destination = Ship + offset.normalized * Mathf.Max(2, Vector2.Distance(Ship, point));
                    if (enemy.TryGetComponent(out Rigidbody2D rb)) rb.position = destination;
                    else enemy.transform.position = destination;
                }
            }
            if (back && point == Ship) break;
            if (!back && (Vector2.Distance(start, point) >= stats.Reach - .001f ||
                Vector2.Distance(Ship, point) >= stats.Reach || Alive(caught) && caught == desired && (build.Reaper || build.Ram || build.Kraken)))
                back = true;
            yield return null;
        }
        Destroy(tip.gameObject);
        Destroy(cable.gameObject);
        if (--hooks == 0) owner.Returned(this);
        Finish();
    }

    private void Connect(IFlatDamageTarget t)
    {
        hooked.Add(t);
        if (build.Anchor) HarpoonStatus.Apply(t, Scope, 2, true);
        if (build.Tangle && hooked.Count >= 2)
            foreach (var other in hooked)
                if (Alive(other)) HarpoonStatus.Apply(other, Scope, 1, true);
    }

    private void Strike(IFlatDamageTarget t)
    {
        Vector2 p = Pos(t);
        CannonballEffects.Current?.Fuse(p, build.Thunder ? Electric : Gold);
        if (build.Execute && t is maxHealth enemy && enemy.CanExecute)
        {
            LegendaryEffects.Strike(WeaponKind.Harpoon, p);
            enemy.StrikeFrom(WeaponKind.Harpoon, enemy.currentHealth);
            if (build.LifeLine && !t.Alive) owner.Heal();
        }
        else t.StrikeFrom(WeaponKind.Harpoon, damage, false);

        if (impactTriggered) return;
        impactTriggered = true;
        chained.Add(t);
        Vector2 source = p;
        for (int i = 0; i < build.Jumps; i++)
        {
            float range = build.LongArc && i == build.Jumps-1 ? 6 : 4;
            var next = Nearest(source, range, chained);
            if (next == null) break;
            chained.Add(next);
            Flash(source, Pos(next));
            source = Pos(next);
            next.StrikeFrom(WeaponKind.Harpoon, damage * .7f);
        }
        if (build.Storm || build.Grasp) LegendaryEffects.Strike(WeaponKind.Harpoon, p);
        if (build.Storm) StartCoroutine(Storm(p, t));
        if (build.Grasp) StartCoroutine(Grasp(p));
    }

    private LineRenderer Line(string label, Color color, float width, int count)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.transform.SetParent(transform);
        line.sharedMaterial = model.sharedMaterial;
        line.sortingLayerID = model.sortingLayerID;
        line.sortingOrder = 22;
        line.useWorldSpace = true;
        line.startColor = line.endColor = color;
        line.startWidth = line.endWidth = width;
        line.positionCount = count;
        return line;
    }

    private void Flash(Vector2 from, Vector2 to) => StartCoroutine(Bolt(from, to));

    private IEnumerator Bolt(Vector2 from, Vector2 to)
    {
        effects++;
        var arc = Line("Arc", Electric, .125f, 13);
        var core = Line("Lightning", Color.white, .054f, 13);
        core.sortingOrder++;
        Vector2 normal = Vector2.Perpendicular(to-from).normalized;
        for (int step = 0; step < 3; step++)
        {
            for (int i = 0; i <= 12; i++)
            {
                float offset = i == 0 || i == 12 ? 0 : Mathf.Sin(i*23.7f + step*5.2f) * .28f;
                Vector2 p = Vector2.Lerp(from, to, i/12f) + normal * offset;
                arc.SetPosition(i, p);
                core.SetPosition(i, p);
            }
            yield return new WaitForSeconds(.06f);
        }
        Destroy(arc.gameObject);
        Destroy(core.gameObject);
        effects--;
        Finish();
    }

    private IEnumerator Storm(Vector2 center, IFlatDamageTarget first)
    {
        effects++;
        var circle = Line("Storm", Electric, .05f, 48);
        circle.loop = true;
        for (int i = 0; i < 6; i++)
        {
            if (build.StormEye && Alive(first)) center = Pos(first);
            for (int n = 0; n < 48; n++)
                circle.SetPosition(n, center + (Vector2)(Quaternion.Euler(0,0,n * 7.5f) * Vector2.right) * 3);
            CannonballEffects.Current?.Frost(center, 1.4f);
            Flash(center + new Vector2(i%2 == 0 ? -2 : 2, 8), center);
            var seen = new HashSet<IFlatDamageTarget>();
            foreach (var hit in Physics2D.OverlapCircleAll(center, 3, Enemies))
            {
                var t = hit.GetComponentInParent<IFlatDamageTarget>();
                if (!Alive(t) || !seen.Add(t)) continue;
                t.StrikeFrom(WeaponKind.Harpoon, damage * .32f);
            }
            yield return new WaitForSeconds(.5f);
        }
        Destroy(circle.gameObject);
        effects--;
        Finish();
    }

    private IEnumerator Grasp(Vector2 p)
    {
        effects++;
        var victims = new HashSet<IFlatDamageTarget>();
        for (int n = 0; n < (build.DeepGrip ? 4 : 3); n++)
        {
            var next = Nearest(p, 5, victims);
            if (next == null) break;
            victims.Add(next);
            StartCoroutine(Tentacle(next, n));
            yield return new WaitForSeconds(.12f);
        }
        effects--;
        Finish();
    }

    private IEnumerator Tentacle(IFlatDamageTarget victim, int index)
    {
        effects++;
        HarpoonStatus.Apply(victim, Scope, 1.15f, true);
        Vector2 center = Pos(victim);
        var arm = Line("Tentacle", new Color(.15f,.12f,.4f), .68f, 22);
        arm.endWidth = .055f;
        var edge = Line("Tentacle rim", Teal, .13f, 22);
        edge.sortingOrder++;
        edge.endWidth = .035f;
        float side = index % 2 == 0 ? 1 : -1;
        float nextRipple = 0;
        bool crushed = false;
        for (float time = 0; time < 1.15f; time += Time.deltaTime)
        {
            if (Alive(victim)) center = Pos(victim);
            float lift = Mathf.SmoothStep(0, 1, Mathf.Min(time * 3, (1.15f - time) * 3));
            for (int i = 0; i < 22; i++)
            {
                float t = i / 21f * lift;
                float angle = t * 6.4f + time * 1.6f;
                Vector2 point = center + new Vector2(side * Mathf.Cos(angle) * (.85f - .3f*t), t * 3.5f - 1.25f + Mathf.Sin(angle)*.48f);
                if (time >= nextRipple && i % 4 == 2 && i < 17)
                    CannonballEffects.Current?.Fuse(point + Vector2.left * (side * .14f), Teal);
                arm.SetPosition(i, point);
                edge.SetPosition(i, point + Vector2.right * (side * .19f * (1-t)));
            }
            if (time >= nextRipple) nextRipple = time + .15f;
            if (!crushed && time >= .46f && Alive(victim))
            {
                crushed = true;
                CannonballEffects.Current?.Frost(center, 1);
                victim.StrikeFrom(WeaponKind.Harpoon, damage * 1.5f);
            }
            yield return null;
        }
        Destroy(arm.gameObject);
        Destroy(edge.gameObject);
        effects--;
        Finish();
    }

    private void Finish()
    {
        if (hooks == 0 && effects == 0) Destroy(gameObject);
    }
}
