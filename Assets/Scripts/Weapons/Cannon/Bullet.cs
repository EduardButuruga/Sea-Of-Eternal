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

    // Both player cannons share a projectile. Only the hand cannon inherits boat velocity.
    public static void Launch(GameObject prefab, Vector3 origin, Vector2 direction, Vector2 inheritedVelocity,
        CannonStats stats, bool critical)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        var shot = Instantiate(prefab, origin, Quaternion.Euler(0, 0, angle));
        if (shot.TryGetComponent(out Rigidbody2D rb))
            rb.linearVelocity = direction * stats.Speed + inheritedVelocity;
        if (shot.TryGetComponent(out Animator animator))
            animator.SetFloat("isCritical", critical ? 1f : 0f);
        if (shot.TryGetComponent(out Bullet bullet))
            bullet.SetDamage(stats.HitDamage(critical), critical);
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
        spent = true;
        Destroy(gameObject);
        VoyageSounds.Current?.SplashDown(transform.position);
        if (CannonballEffects.Current)
            CannonballEffects.Current.Splash(transform.position, body.linearVelocity.normalized);
    }

    public void SetDamage(float damage, bool isCriticalHit)
    {
        this.damage = damage;
        this.isCriticalHit = isCriticalHit;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (spent) return;
        if (collision.gameObject.layer == LayerMask.NameToLayer("Enemy"))
        {
            Debug.Log("Bullet hit enemy with damage: " + this.damage); // Debug message

            if (damage > 0)
                EnemyImpact.Apply(collision, collision, transform.position, body.linearVelocity,
                    pierceCount + 1 >= (isCriticalHit ? maxPierceCountCritical : maxPierceCount));

            maxHealth enemyHealth = collision.GetComponent<maxHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(this.damage, isCriticalHit);
            }
            else
            {
                BossHealth bossHealth = collision.GetComponent<BossHealth>();
                if (bossHealth != null)
                {
                    bossHealth.TakeDamage(this.damage, isCriticalHit);
                }
                GhostBossHealth GbossHealth = collision.GetComponent<GhostBossHealth>();
                if (GbossHealth != null)
                {
                    GbossHealth.TakeDamage(this.damage, isCriticalHit);
                }
                HellBossHealth HbossHealth = collision.GetComponent<HellBossHealth>();
                if (HbossHealth != null)
                {
                    HbossHealth.TakeDamage(this.damage, isCriticalHit);
                }
                PiranhaBossHealth PBossHealth = collision.GetComponent<PiranhaBossHealth>();
                if (PBossHealth != null)
                {
                    PBossHealth.TakeDamage(this.damage, isCriticalHit);
                }
                SharkBossHealth ShbossHealth = collision.GetComponent<SharkBossHealth>();
                if (ShbossHealth != null)
                {
                    ShbossHealth.TakeDamage(this.damage, isCriticalHit);
                }
                OrcaBossHealth ObossHealth = collision.GetComponent<OrcaBossHealth>();
                {
                    if(ObossHealth != null)
                    {
                        ObossHealth.TakeDamage(this.damage, isCriticalHit);
                    }
                }
            }

            pierceCount++;

            // Determine the max number of enemies the bullet can pierce through
            int currentMaxPierceCount = isCriticalHit ? maxPierceCountCritical : maxPierceCount;

            // Destroy the bullet if it has reached the max number of pierces
            if (pierceCount >= currentMaxPierceCount)
            {
                spent = true;
                Destroy(gameObject);
            }
        }
    }
}
