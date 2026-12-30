using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    public float life = 3;
    private float damage;
    private int minimumDamage = 1;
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
        Destroy(gameObject, life);
    }

    private void Start()
    {
        if (!CannonballEffects.Current || !TryGetComponent(out SpriteRenderer shot)) return;
        if (TryGetComponent(out Animator animationPlayer)) animationPlayer.enabled = false;
        CannonballEffects.Current.RenderEnemyShot(shot);
    }

    public void SetDamage(float damage, int minimumDamage = 1)
    {
        this.damage = damage;
        this.minimumDamage = minimumDamage;
      
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {          
            if (playerHealth != null)
            {
                int before = playerHealth.playerStats.currentHealth;
                playerHealth.TakeDamage((int)damage, transform.position, minimumDamage);
                if (CannonballEffects.Current && playerHealth.playerStats.currentHealth < before)
                    CannonballEffects.Current.HitHull(collision, transform.position, GetComponent<Rigidbody2D>().linearVelocity, true);
            }
            Destroy(gameObject);
        }
    }
}
