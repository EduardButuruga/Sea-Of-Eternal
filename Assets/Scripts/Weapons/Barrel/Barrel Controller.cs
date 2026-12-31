using System.Collections;
using UnityEngine;

public class ExplosiveBarrel : MonoBehaviour
{
    private const float Lifetime = 30f;
    private bool exploded;
    private BarrelField field;
    private float armedAt;
    internal bool Small { get; private set; }
    internal bool Scheduled { get; set; }
    internal bool Ready => !exploded && !Scheduled && Time.time >= armedAt;
    internal Vector2 Point => transform.position;

    internal void MakeMine(bool timed)
    {
        Small = true;
        Scheduled = timed;
        armedAt = Time.time + .35f;
        transform.localScale *= .6f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        Destroy(gameObject, 6);
    }

    private void OnDestroy()
    {
        if (field) field.Remove(this);
    }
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
        field = WaveManager.Instance?.Barrels;
        if (field) field.Register(this);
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

    private void Explode()
    {
        if (Ready && field) field.Trigger(this);
    }

    internal void Detonate()
    {
        exploded = true;
        rb.simulated = false;
        animator.SetTrigger("Explode");
        if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound, Small ? .4f : 1f);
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
