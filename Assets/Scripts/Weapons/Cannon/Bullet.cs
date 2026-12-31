using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float life = 3;
    private float damage;
    private bool isCriticalHit;
    public int maxPierceCount = 1; // Max enemies to pierce through for normal hits
    public int maxPierceCountCritical = 3; // Max enemies to pierce through for critical hits
    private int pierceCount = 0; // Counter for pierced enemies

    private Rigidbody2D body;
    private bool spent;
    private HordePool pool;
    private GameObject sourcePrefab;
    private CannonAttack attack;
    private BroadsideVolley volley;
    private Vector2 origin;
    private float turn;
    private bool needle;
    private ShotKind kind;
    private float criticalDamage;
    private readonly HashSet<IFlatDamageTarget> hit = new();

    // Both player cannons share a projectile. Only the hand cannon inherits boat velocity.
    public static void Launch(GameObject prefab, Vector3 origin, Vector2 direction, Vector2 inheritedVelocity,
        CannonStats stats, bool critical, CannonAttack attack = null,
        ShotKind kind = ShotKind.Main, IFlatDamageTarget originTarget = null,
        BroadsideVolley volley = null, float power = 1, float turn = 0, bool heavy = false)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        var pool = WaveManager.Instance?.Horde;
        bool reused = false;
        var rotation = Quaternion.Euler(0, 0, angle);
        var shot = pool != null ? pool.Rent(prefab, origin, rotation, out reused) : Instantiate(prefab, origin, rotation);
        if (shot.TryGetComponent(out Rigidbody2D rb))
            rb.linearVelocity = direction * stats.Speed * (kind == ShotKind.Main ? 1 : 1.6f) + inheritedVelocity;
        if (!reused && shot.TryGetComponent(out Animator animator))
            animator.SetFloat("isCritical", critical ? 1f : 0f);
        if (!shot.TryGetComponent(out Bullet bullet)) return;
        bullet.pool = pool;
        bullet.sourcePrefab = prefab;
        if (reused)
        {
            bullet.spent = false;
            bullet.pierceCount = 0;
            bullet.Invoke(nameof(SplashDown), bullet.life);
            if (CannonballEffects.Current) CannonballEffects.Current.RenderShot(shot.GetComponent<SpriteRenderer>(), critical);
        }
        bullet.attack = attack;
        bullet.volley = volley;
        bullet.origin = origin;
        bullet.turn = turn;
        if (turn != 0) bullet.Invoke(nameof(TurnInward), .28f);
        if (heavy) shot.transform.localScale *= 1.65f;
        bullet.needle = volley != null && originTarget != null;
        if (bullet.needle) shot.transform.localScale *= .62f;
        bullet.kind = kind;
        bullet.criticalDamage = stats.HitDamage(true);
        bullet.SetDamage(power * stats.HitDamage(critical) * (kind == ShotKind.Main ? 1 : .45f), critical);
        if (originTarget != null) bullet.hit.Add(originTarget);
        if (kind != ShotKind.Main)
        {
            shot.transform.localScale *= .6f;
            bullet.CancelInvoke(nameof(SplashDown));
            bullet.Invoke(nameof(SplashDown), 1.1f);
        }
    }

    private void TurnInward()
    {
        if (body && !spent) body.linearVelocity = Quaternion.Euler(0, 0, turn) * body.linearVelocity;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        Invoke(nameof(SplashDown), life);
    }

    private void Start()
    {
        if (!CannonballEffects.Current) return;
        // SetDamage runs immediately after spawning, before the first rendered frame.
        if (TryGetComponent(out Animator animationPlayer)) animationPlayer.enabled = false;
        CannonballEffects.Current.RenderShot(GetComponent<SpriteRenderer>(), isCriticalHit);
    }

    private void SplashDown()
    {
        if (spent) return;
        if (kind == ShotKind.Shard && attack.Active && attack.Build.FirestormShards)
            attack.Ignite(transform.position, .85f, 2, .08f);
        spent = true;
        VoyageSounds.Current?.SplashDown(transform.position);
        if (CannonballEffects.Current)
            CannonballEffects.Current.Splash(transform.position, body.linearVelocity.normalized);
        Release();
    }

    private void Release()
    {
        if (pool == null) { Destroy(gameObject); return; }
        CancelInvoke();
        hit.Clear();
        attack = null;
        volley = null;
        body.angularVelocity = 0;
        pool.Return(sourcePrefab, gameObject, .05f);
    }

    public void SetDamage(float damage, bool isCriticalHit)
    {
        this.damage = damage;
        this.isCriticalHit = isCriticalHit;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (spent || collision.gameObject.layer != LayerMask.NameToLayer("Enemy")) return;
        if (attack != null && !attack.Active || volley != null && !volley.Active) return;
        var target = collision.GetComponentInParent<IFlatDamageTarget>();
        if (target == null || !target.Alive || !hit.Add(target)) return;
        var build = attack?.Build ?? default;
        bool primary = kind == ShotKind.Main;
        if (!primary && !attack.AllowSecondary(target)) return;
        ++pierceCount;
        int limit = build.Piercing ? 3 : isCriticalHit ? maxPierceCountCritical : maxPierceCount;
        bool rebound = kind == ShotKind.Shard && build.Ricochet && pierceCount == 1;
        bool rail = primary && build.RailShot && pierceCount == 3;
        float amount = rail ? criticalDamage : damage;
        spent = primary ? pierceCount >= limit : !rebound;
        Vector2 point = transform.position;
        if (amount > 0) EnemyImpact.Apply(collision, collision, point, body.linearVelocity, spent);
        var actor = (Component)target;
        if (actor.TryGetComponent(out BroadsideStatus status) && status.Marked) amount *= 1.2f;
        volley?.Hit(target, origin, needle);
        target.StrikeFrom(volley != null ? WeaponKind.DoubleCannon : WeaponKind.HandCannon, amount, rail || isCriticalHit);
        if (primary)
            attack?.Impact(point, target, pierceCount == 1, !target.Alive, amount);
        else if (kind == ShotKind.Shard)
        {
            if (build.FirestormShards) attack.Ignite(point, .85f, 2, .08f);
            if (rebound)
            {
                var next = CannonAttack.Nearest(point, 6, target);
                if (next != null && !hit.Contains(next))
                {
                    Vector2 to = (Vector2)((Component)next).transform.position - point;
                    body.linearVelocity = to.normalized * body.linearVelocity.magnitude;
                    transform.right = to;
                }
                else spent = true;
            }
        }
        if (spent) Release();
    }
}
