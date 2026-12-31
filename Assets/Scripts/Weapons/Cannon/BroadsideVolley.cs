using UnityEngine;

public sealed class BroadsideVolley
{
    public readonly BroadsideBuild Build;
    public readonly CannonStats Stats;
    public readonly int Number;
    private readonly WaveManager.VoyageTotals voyage;
    private readonly int wave;
    private readonly GameObject prefab;
    private bool pushed, marked;
    public bool Active => WaveManager.Instance && WaveManager.Instance.Run == voyage && WaveManager.Instance.currentWave == wave;

    public BroadsideVolley(WaveManager.VoyageTotals run, BroadsideBuild build, CannonStats stats, int number, GameObject prefab)
    {
        voyage = run;
        wave = WaveManager.Instance.currentWave;
        Build = build;
        Stats = stats;
        Number = number;
        this.prefab = prefab;
    }

    public void Shoot(Vector2 origin, float angle, float power, float turn = 0, bool heavy = false, IFlatDamageTarget source = null)
    {
        Vector2 direction = Quaternion.Euler(0, 0, angle) * Vector2.right;
        Bullet.Launch(prefab, origin, direction, Vector2.zero, Stats,
            source == null && Random.value < Stats.CriticalChance, originTarget: source,
            volley: this, power: power, turn: turn, heavy: heavy);
    }

    public void Hit(IFlatDamageTarget target, Vector2 origin, bool needle)
    {
        if (needle || !Build.Active) return;
        var actor = (Component)target;
        Vector2 delta = (Vector2)actor.transform.position - origin;
        bool push = Build.IronWall && !pushed;
        pushed = true;
        if (target is maxHealth && actor.TryGetComponent(out Rigidbody2D rb))
        {
            if (push) rb.position += delta.normalized * 1.15f;
            if (Build.Cyclone && delta.sqrMagnitude > 4) rb.position -= delta.normalized * 1.2f;
        }
        bool mark = Build.LongWatch && !marked && delta.sqrMagnitude >= 64;
        marked |= mark;
        if (!mark && !Build.Frost && !Build.Ocean && !Build.Icebreaker) return;
        if (!actor.TryGetComponent(out BroadsideStatus status))
            status = actor.gameObject.AddComponent<BroadsideStatus>();
        status.Apply(this, target, mark);
    }

    private readonly System.Collections.Generic.HashSet<IFlatDamageTarget> fragments = new();
    public bool RegisterFragment(IFlatDamageTarget target) => fragments.Count < 8 && fragments.Add(target);

    public void Needles(IFlatDamageTarget target)
    {
        Vector2 p = ((Component)target).transform.position;
        var next = CannonAttack.Nearest(p, 8, target);
        Vector2 d = next == null ? Vector2.up : (Vector2)((Component)next).transform.position - p;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        for (int i = -1; i <= 1; i++) Shoot(p, angle + i * 22, .45f, source: target);
    }
}
