using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    public float life = 3;
    private float damage;
    private int minimumDamage = 1;
    private bool spent;
    public PlayerHealth playerHealth; // Referință la componenta PlayerHealth a jucătorului

    private void Awake()
    {    
            // Dacă referința nu este setată în Inspector, încearcă să o găsești automat
            if (playerHealth == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    playerHealth = player.GetComponent<PlayerHealth>();
                }
            }       
        Invoke(nameof(SplashDown), life);
        // A salvo can spawn after Start callbacks, just before the camera renders.
        if (CannonballEffects.Current && TryGetComponent(out SpriteRenderer shot))
        {
            if (TryGetComponent(out Animator animationPlayer)) animationPlayer.enabled = false;
            CannonballEffects.Current.RenderEnemyShot(shot);
        }
    }

    private void SplashDown()
    {
        if (spent) return;
        spent = true;
        VoyageSounds.Current?.SplashDown(transform.position);
        if (CannonballEffects.Current && TryGetComponent(out Rigidbody2D body))
            CannonballEffects.Current.Splash(transform.position, body.linearVelocity.normalized);
        Destroy(gameObject);
    }

    public void SetDamage(float damage, int minimumDamage = 1)
    {
        this.damage = damage;
        this.minimumDamage = minimumDamage;
      
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!spent && collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {          
            spent = true;
            if (playerHealth != null)
            {
                int before = playerHealth.playerStats.currentHealth;
                playerHealth.TakeDamage((int)damage, transform.position, minimumDamage);
                if (playerHealth.playerStats.currentHealth < before)
                {
                    VoyageSounds.Current?.HitHull(transform.position);
                    if (CannonballEffects.Current)
                        CannonballEffects.Current.HitHull(collision, transform.position, GetComponent<Rigidbody2D>().linearVelocity, true);
                }
            }
            Destroy(gameObject);
        }
    }
}
