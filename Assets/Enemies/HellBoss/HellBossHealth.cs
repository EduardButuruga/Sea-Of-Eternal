using UnityEngine;

public class HellBossHealth : MonoBehaviour, IFlatDamageTarget
{
    public float baseHealth = 100f;
    public int xpValue = 20;
    private PlayerXp playerXp;
    public float currentHealth;
    public GameObject coinPrefab;
    public int minCoins = 1;
    public int maxCoins = 5;
    public float dropRadius = 0.5f;
    public Vector3 damagePopupOffset = new Vector3(0, 1, 0);

    private GameObject healthBarParent;
    private BossHealthBar healthBar;
    private bool isDead = false;
    private bool overheated;

    void Start()
    {
        playerXp = GameObject.FindWithTag("Player").GetComponent<PlayerXp>();
        currentHealth = fullHealth = baseHealth;
        Invoke(nameof(Overheat), 45f);

        healthBarParent = GameObject.FindWithTag("HBossBar");
        if (healthBarParent != null)
        {
            SetChildrenActive(healthBarParent, true);
            Transform healthBarTransform = healthBarParent.transform.Find("BossHealthBarBlack");
            if (healthBarTransform != null)
            {
                healthBar = healthBarTransform.GetComponent<BossHealthBar>();
                if (healthBar != null)
                {
                    healthBar.SetMaxHealth((int)currentHealth);
                    healthBar.SetHealth((int)currentHealth);
                }
            }
        }
    }

    private void Overheat()
    {
        if (isDead || overheated) return;
        overheated = true;
        if (TryGetComponent(out BossCannon cannons))
        {
            cannons.leftCannon.attackSpeed *= 1.4f;
            cannons.rightCannon.attackSpeed *= 1.4f;
        }
        if (TryGetComponent(out SpriteRenderer hull))
            hull.color = new Color(1f, 0.35f, 0.1f, hull.color.a);
    }

    private float fullHealth;
    float IFlatDamageTarget.CurrentHealth => currentHealth;
    float IFlatDamageTarget.HealthFraction => currentHealth / Mathf.Max(1f, fullHealth);
    bool IFlatDamageTarget.Alive => !isDead && currentHealth > 0;

    public void TakeDamage(float amount, bool isCriticalHit)
    {
        if (isDead) return;

        if (overheated) amount *= 2.5f;
        amount = Musketeers.ApplyMark(this, BarrelField.Modify(this, amount));
        currentHealth -= amount;
        DamagePopUP.Create(transform.position, (int)amount, isCriticalHit, damagePopupOffset);

        if (healthBar != null)
        {
            healthBar.SetHealth((int)currentHealth);
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void TakeFlatDamage(float amount)
    {
        TakeDamage(amount, false);
    }

    public void IncreaseHealth(int waveNumber)
    {
        currentHealth = fullHealth = baseHealth * Mathf.Pow(1.2f, waveNumber);

        if (healthBar != null)
        {
            healthBar.SetMaxHealth((int)currentHealth);
            healthBar.SetHealth((int)currentHealth);
        }
    }

    private void Die()
    {
        if (isDead) return;

        isDead = true;
        WaveManager.Instance?.Barrels?.OnKill(this);
        WaveManager.Instance?.RecordBossKill();

        if (playerXp != null)
        {
            playerXp.AddXP(xpValue);
        }

        Coin.DropFromEnemy(coinPrefab, transform.position, dropRadius, minCoins, maxCoins,
            playerXp && playerXp.playerStats ? playerXp.playerStats.luck : 0f, boss: true);

        if (TryGetComponent(out ShipMotion ship)) ship.Sink();
        Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (healthBarParent != null)
            SetChildrenActive(healthBarParent, false);
    }
    private void SetChildrenActive(GameObject parent, bool active)
    {
        foreach (Transform child in parent.transform)
        {
            child.gameObject.SetActive(active);
        }
    }
}
