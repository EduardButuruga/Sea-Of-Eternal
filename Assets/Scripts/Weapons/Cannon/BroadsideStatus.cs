using UnityEngine;

// One clock per victim. Repeated hits during a freeze cannot extend it or trigger more needles.
public sealed class BroadsideStatus : MonoBehaviour
{
    private float slowUntil, frozenUntil, markUntil, nextSpark;
    private int hits;
    private bool snapped;
    private BroadsideVolley ocean;
    public bool Frozen => Time.time < frozenUntil;
    public bool Marked => Time.time < markUntil;

    public static float Movement(Component actor) =>
        HarpoonStatus.Speed(actor) * BarrelField.Speed(actor) * (actor.TryGetComponent(out BroadsideStatus status) ?
            status.Frozen ? 0 : Time.time < status.slowUntil ? .55f : 1 : 1);

    public void Apply(BroadsideVolley volley, IFlatDamageTarget target, bool mark)
    {
        var build = volley.Build;
        if (mark) markUntil = Time.time + 2;
        bool boss = target is not maxHealth;
        if (build.Frost) slowUntil = Time.time + (boss ? .5f : 2);
        if (build.Ocean) ocean = volley;
        if (Frozen)
        {
            if (!snapped && build.ColdSnap)
            {
                snapped = true;
                volley.Needles(target);
            }
            return;
        }
        if (!build.Freeze(volley.Number) && !((build.Brittle || build.Ocean) && ++hits >= 3)) return;
        hits = 0;
        snapped = false;
        if (boss) slowUntil = Time.time + .5f;
        else frozenUntil = Time.time + 1;
        CannonballEffects.Current?.Frost(transform.position, 1.1f);
    }

    private void Update()
    {
        if (Time.time < nextSpark || (!Frozen && !Marked && Time.time >= slowUntil)) return;
        nextSpark = Time.time + .16f;
        CannonballEffects.Current?.Frost(transform.position, Frozen ? .95f : .45f, Marked);
    }

    private bool fragmentHit;

    public void Shatter()
    {
        if (fragmentHit || !Frozen || ocean == null || !ocean.Active) return;
        Vector2 p = transform.position;
        CannonballEffects.Current?.Frost(p, 2.8f);
        foreach (var hit in Physics2D.OverlapCircleAll(p, 3, LayerMask.GetMask("Enemy")))
        {
            var other = hit.GetComponentInParent<IFlatDamageTarget>();
            if (other == null || !other.Alive || !ocean.RegisterFragment(other)) continue;
            var actor = (Component)other;
            actor.TryGetComponent(out BroadsideStatus status);
            if (ocean.Build.PolarTide)
            {
                if (!status) status = actor.gameObject.AddComponent<BroadsideStatus>();
                status.slowUntil = Time.time + (other is maxHealth ? 2 : .5f);
            }
            if (status) status.fragmentHit = true;
            other.StrikeFrom(WeaponKind.DoubleCannon, ocean.Stats.Damage * .65f);
            if (status) status.fragmentHit = false;
        }
    }
}
