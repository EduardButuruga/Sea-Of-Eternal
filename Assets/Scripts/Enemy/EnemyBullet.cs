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
                playerHealth.TakeDamage((int)damage, transform.position, minimumDamage);
            }
            Destroy(gameObject);
        }
    }
}
