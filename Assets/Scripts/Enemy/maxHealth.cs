using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class maxHealth : MonoBehaviour, IFlatDamageTarget
{
    public float baseHealth = 100f;
    public int xpValue = 20;
    public float healthGrowing = 1.2f;
    private PlayerXp playerXp;

    public float currentHealth;
    private float Health;
    private bool isDead;
    public GameObject coinPrefab;
    public int minCoins = 1; // Numărul minim de monede droppate
    public int maxCoins = 5;
    public float dropRadius = 0.5f;
    public Vector3 damagePopupOffset = new Vector3(0, 1, 0); // Offset pentru poziția popup-ulu
    public Animator animator;
    public WaveManager waveManager;

    void Start()
    {
        waveManager = GameObject.FindWithTag("WaveManager").GetComponent<WaveManager>();
        playerXp = GameObject.FindWithTag("Player").GetComponent<PlayerXp>();
        Health = baseHealth * Mathf.Pow(healthGrowing, waveManager.currentWave-1);
        currentHealth = Health;
    }



    public void TakeDamage(float amount, bool isCriticalHit)
    {
        if (isDead) return;
        currentHealth -= amount;
        DamagePopUP.Create(transform.position, (int)amount, isCriticalHit, damagePopupOffset);

        if (currentHealth <= 0)
        {
            Die();
        }     
    }

    public void TakeFlatDamage(float amount)
    {
        if (isDead) return;
        currentHealth -= amount;
        DamagePopUP.Create(transform.position, (int)amount, damagePopupOffset);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void IncreaseHealth(int waveNumber)
    {
        //20%
        Health = baseHealth * Mathf.Pow(1.2f, waveNumber);
        currentHealth = Health;
    }

    private void Die()
    {
        isDead = true;
        WaveManager.Instance?.Run?.Souls.RecordKill();
        if (TryGetComponent(out SimpleEnemyChase chase)) chase.enabled = false;
        bool sinking = TryGetComponent(out ShipMotion ship) && ship.Sink();
        if (!sinking && TryGetComponent(out PredatorMotion predator)) sinking = predator.Sink();
        if (!sinking) animator.SetTrigger("Die");
        if (playerXp != null)
        {
            playerXp.AddXP(xpValue);
        }

        DropCoins();
        Destroy(gameObject, sinking ? 0 : .5f);
    }

    void DropCoins()
    {
        int coinDropCount = Random.Range(minCoins, maxCoins + 1);
        for (int i = 0; i < coinDropCount; i++)
        {
            Vector2 dropPosition = GetRandomDropPosition();
            Instantiate(coinPrefab, dropPosition, Quaternion.identity);
        }
    }

    Vector2 GetRandomDropPosition()
    {
        // Adaugă un offset random în jurul poziției inamicului
        Vector2 randomOffset = Random.insideUnitCircle * dropRadius;
        return (Vector2)transform.position + randomOffset;
    }
}
