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
    private bool rail;
    private IFlatDamageTarget homingTarget;
    private List<RaycastHit2D> crossings;
    private ContactFilter2D enemies;
    private readonly HashSet<IFlatDamageTarget> hit = new();

    // Both player cannons share a projectile. Only the hand cannon inherits boat velocity.
    public static void Launch(GameObject prefab, Vector3 origin, Vector2 direction, Vector2 inheritedVelocity,
        CannonStats stats, bool critical, CannonAttack attack = null,
        ShotKind kind = ShotKind.Main, IFlatDamageTarget originTarget = null,
        BroadsideVolley volley = null, float power = 1, float turn = 0, bool heavy = false, IFlatDamageTarget homingTarget = null)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        var pool = WaveManager.Instance?.Horde;
        bool reused = false;
        var rotation = Quaternion.Euler(0, 0, angle);
        var shot = pool != null ? pool.Rent(prefab, origin, rotation, out reused) : Instantiate(prefab, origin, rotation);
        var build = attack?.Build ?? default;
        bool rail = kind == ShotKind.Main && build.RailShot;
        float speed = kind == ShotKind.Main ? build.PrimarySpeed(stats.Speed) : stats.Speed * 1.6f;
        if (shot.TryGetComponent(out Rigidbody2D rb))
            rb.linearVelocity = direction * speed + inheritedVelocity;
        if (!reused && shot.TryGetComponent(out Animator animator))
            animator.SetFloat("isCritical", critical ? 1f : 0f);
        if (!shot.TryGetComponent(out Bullet bullet)) return;
        bullet.rail = rail;
        bullet.homingTarget = homingTarget;
        if (rail)
        {
            bullet.crossings ??= new List<RaycastHit2D>(8);
            bullet.enemies.SetLayerMask(LayerMask.GetMask("Enemy"));
            bullet.enemies.useTriggers = true;
        }
        bullet.pool = pool;
        bullet.sourcePrefab = prefab;
        if (reused)
        {
            bullet.spent = false;
            bullet.pierceCount = 0;
            bullet.Invoke(nameof(SplashDown), bullet.life);
            if (CannonballEffects.Current) CannonballEffects.Current.RenderShot(shot.GetComponent<SpriteRenderer>(), critical, rail);
        }
        bullet.attack = attack;
        bullet.volley = volley;
        bullet.origin = origin;
        bullet.turn = turn;
        if (turn != 0) bullet.Invoke(nameof(TurnInward), .28f);
        if (heavy) shot.transform.localScale *= 1.65f;
        shot.transform.localScale *= build.ProjectileScale;
        bullet.needle = volley != null && originTarget != null;
        if (bullet.needle) shot.transform.localScale *= .62f;
        bullet.kind = kind;
        float damage = build.Damage(stats.Damage) * (critical ? stats.CriticalMultiplier : 1);
        float fraction = kind == ShotKind.Main ? 1 : kind == ShotKind.Shard ? build.ShardMultiplier : .45f;
        bullet.SetDamage(power * damage * fraction, critical);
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
        if (!body || spent) return;
        body.linearVelocity = Quaternion.Euler(0, 0, turn) * body.linearVelocity;
        transform.right = body.linearVelocity;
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
        CannonballEffects.Current.RenderShot(GetComponent<SpriteRenderer>(), isCriticalHit, rail);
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
        homingTarget = null;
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

    private void FixedUpdate()
    {
        if (spent) return;
        if (homingTarget is Component target && target && homingTarget.Alive && attack.Active)
        {
            Vector2 delta = (Vector2)target.transform.position - body.position;
            if (delta.sqrMagnitude > .0001f)
            {
                body.linearVelocity = delta.normalized * body.linearVelocity.magnitude;
                body.rotation = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            }
        }
        if (!rail || !attack.Active) return;
        // Sweep between physics steps so the faster shot cannot skip thin targets.
        Vector2 direction = body.linearVelocity.normalized;
        int count = body.Cast(direction, enemies, crossings, body.linearVelocity.magnitude * Time.fixedDeltaTime);
        for (int i = 0; i < count; i++)
        {
            var crossing = crossings[i];
            if (crossing.collider) Hit(crossing.collider, body.position + direction * crossing.distance);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision) => Hit(collision, transform.position);

    private void Hit(Collider2D collision, Vector2 point)
    {
        if (spent || collision.gameObject.layer != LayerMask.NameToLayer("Enemy")) return;
        if (attack != null && !attack.Active || volley != null && !volley.Active) return;
        var target = collision.GetComponentInParent<IFlatDamageTarget>();
        if (target == null || !target.Alive || !hit.Add(target)) return;
        var build = attack?.Build ?? default;
        bool primary = kind == ShotKind.Main;
        if (!primary && !attack.AllowSecondary(target)) return;
        ++pierceCount;
        int limit = isCriticalHit ? maxPierceCountCritical : maxPierceCount;
        float amount = primary ? damage * build.PierceMultiplier(pierceCount - 1) : damage;
        spent = !primary || build.StopsAfter(pierceCount, limit);
        if (amount > 0) EnemyImpact.Apply(collision, collision, point, body.linearVelocity, spent);
        var actor = (Component)target;
        if (actor.TryGetComponent(out BroadsideStatus status) && status.Marked) amount *= 1.2f;
        volley?.Hit(target, origin, needle);
        target.StrikeFrom(volley != null ? WeaponKind.DoubleCannon : WeaponKind.HandCannon, amount, isCriticalHit);
        // Propagate impact effects once. Only a main projectile can split.
        if (primary || (kind == ShotKind.Shard && build.FragmentationCombo))
            attack?.Impact(point, target, primary && pierceCount == 1, !target.Alive, amount, isCriticalHit);
        if (kind == ShotKind.Shard && build.FirestormShards)
            attack.Ignite(point, .85f, 2, .08f);
        if (spent) Release();
    }
}
