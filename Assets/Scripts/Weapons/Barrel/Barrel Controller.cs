using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExplosiveBarrel : MonoBehaviour
{
    private const float Lifetime = 30f;
    private bool exploded;
    private Animator animator;
    private Rigidbody2D rb;

    public float stopTime = 2f; // Timpul după care butoiul se oprește
    public LayerMask destroyableLayer; // Layer-ul obiectelor ce pot fi distruse

    public AudioSource audioSource; // Componenta AudioSource
    public AudioClip shootSound;
    public PlayerStats playerStats;

    void Awake()
    {
        if (playerStats == null)
        {
            playerStats = FindAnyObjectByType<PlayerStats>();
        }
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        StartCoroutine(StopAfterTime());
        Destroy(gameObject, Lifetime);

        // Declanșează animația de splash când butoiul este aruncat
        animator.SetTrigger("Splash");

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    void Update()
    {
        // Declanșează animația de plutire dacă butoiul s-a oprit
        if (!exploded && rb.linearVelocity.magnitude < 0.1f && !animator.GetCurrentAnimatorStateInfo(0).IsTag("Float"))
        {
            animator.SetTrigger("Float");
        }
    }

    private IEnumerator StopAfterTime()
    {
        yield return new WaitForSeconds(stopTime);
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy") || ((1 << collision.gameObject.layer) & destroyableLayer) != 0 || collision.gameObject.CompareTag("Bullet"))
        {
            Explode();
        }
    }

    void Explode()
    {
        // Declanșează animația de explozie
        if (exploded) return;
        exploded = true;
        rb.simulated = false;
        animator.SetTrigger("Explode");

        // Adaugă logica pentru explozie (efecte vizuale, sunete, damage)
        var stats = new BarrelStats(playerStats);
        var combat = WaveManager.Instance?.Run?.Cannon;
        var build = combat?.Build ?? default;
        Collider2D[] objectsToDestroy = Physics2D.OverlapCircleAll(transform.position, stats.Radius * build.Radius, destroyableLayer);

        var damaged = new HashSet<IFlatDamageTarget>();
        foreach (var obj in objectsToDestroy)
        {
            var target = obj.GetComponentInParent<IFlatDamageTarget>();
            if (target != null && damaged.Add(target))
            {
                if (playerStats.BarrelDamage > 0 && target is Component enemy)
                    EnemyImpact.Apply(enemy, obj, transform.position, enemy.transform.position - transform.position, true);
                target.TakeFlatDamage(stats.Damage);
                if (build.Has(Ammo.BloodPowder)) combat.Bleed(target, stats.Damage * .12f);
            }
        }

        if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound);
        }

        Destroy(gameObject, 0.7f); // Distruge butoiul după explozie după un mic delay pentru a permite animația să ruleze
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Verifică dacă butoiul a fost lovit de un glonț
        if (other.gameObject.CompareTag("Bullet"))
        {
            Explode();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (playerStats == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, playerStats.BarrelExplosionRadius);
    }
}
