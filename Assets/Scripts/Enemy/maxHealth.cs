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
    public bool CanExecute => !isDead && currentHealth > 0 && currentHealth < Health * .25f;
    private bool isDead;
    public GameObject coinPrefab;
    public int minCoins = 1; // Numărul minim de monede droppate
    public int maxCoins = 5;
    public float dropRadius = 0.5f;
    public Vector3 damagePopupOffset = new Vector3(0, 1, 0); // Offset pentru poziția popup-ulu
    public Animator animator;
    public WaveManager waveManager;

    private HordePool horde;
    private GameObject pooledPrefab;

    internal void BeginBounty(HordePool pool, GameObject prefab, bool reuse, int wave)
    {
        horde = pool;
        pooledPrefab = reuse ? prefab : null;
        isDead = false;
        Health = currentHealth = Mathf.Ceil(baseHealth * pool.Scroll.HealthScale(wave));
        if (TryGetComponent(out SimpleEnemyChase chase))
        {
            chase.speed = prefab.GetComponent<SimpleEnemyChase>().speed * pool.Scroll.SpeedFactor;
            chase.enabled = true;
        }
        if (TryGetComponent(out AIChase ship))
            ship.speed = prefab.GetComponent<AIChase>().speed * pool.Scroll.SpeedFactor;
    }

    void Start()
    {
        waveManager = GameObject.FindWithTag("WaveManager").GetComponent<WaveManager>();
        playerXp = GameObject.FindWithTag("Player").GetComponent<PlayerXp>();
        if (horde != null) return;
        float scaledHealth = baseHealth * Mathf.Pow(healthGrowing, waveManager.currentWave - 1);
        Health = Mathf.Min(scaledHealth, waveManager.Difficulty.healthCap);
        currentHealth = Health;
    }



    float IFlatDamageTarget.CurrentHealth => currentHealth;
    float IFlatDamageTarget.HealthFraction => currentHealth / Mathf.Max(1f, Health);
    bool IFlatDamageTarget.Alive => !isDead && currentHealth > 0;

    public void TakeDamage(float amount, bool isCriticalHit)
    {
        if (isDead) return;
        amount = Musketeers.ApplyMark(this, BarrelField.Modify(this, amount));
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
        amount = Musketeers.ApplyMark(this, BarrelField.Modify(this, amount));
        currentHealth -= amount;
        DamagePopUP.Create(transform.position, (int)amount, damagePopupOffset);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void IncreaseHealth(int waveNumber)
    {
        // AIChase.Start may run after the contract has already set the hull's HP.
        if (horde != null) return;
        Health = baseHealth * Mathf.Pow(1.2f, waveNumber);
        currentHealth = Health;
    }

    private void Die()
    {
        isDead = true;
        horde?.RecordKill();
        WaveManager.Instance?.Barrels?.OnKill(this);
        if (TryGetComponent(out BroadsideStatus status)) status.Shatter();
        WaveManager.Instance?.Run?.Souls.RecordKill();
        if (TryGetComponent(out SimpleEnemyChase chase)) chase.enabled = false;
        bool sinking = TryGetComponent(out ShipMotion ship) && ship.Sink();
        if (pooledPrefab)
        {
            // Keep the swimming mesh and wake attached for the next pack.
            var sea = CannonballEffects.Current;
            sea?.Splash(transform.position, -transform.right, .8f);
            sea?.BloodCloud(transform.position, -transform.right, .8f);
            sinking = true;
        }
        else if (!sinking && TryGetComponent(out PredatorMotion predator)) sinking = predator.Sink();
        if (!sinking) animator.SetTrigger("Die");
        if (playerXp != null)
        {
            playerXp.AddXP(xpValue);
        }

        Coin.DropFromEnemy(coinPrefab, transform.position, dropRadius, minCoins, maxCoins,
            playerXp && playerXp.playerStats ? playerXp.playerStats.luck : 0f, bounty: horde != null);
        if (!pooledPrefab) Destroy(gameObject, sinking ? 0 : .5f);
        else
        {
            if (status) Destroy(status);
            if (TryGetComponent(out HarpoonStatus hook)) Destroy(hook);
            if (chase) chase.ResetPursuit();
            horde.Return(pooledPrefab, gameObject, 6);
        }
    }
}
