using UnityEngine;

public class Coin : MonoBehaviour
{
    private Transform playerTransform;
    public float magnetSpeed = 5f; // Viteza cu care moneda se apropie de jucător
    private bool isBeingAttracted = false; // Dacă moneda este atrasă către jucător
    private bool collected;
    private VoyageGold gold;
    private int value = 1;

    public static void DropFromEnemy(GameObject prefab, Vector2 center, float radius, int min, int max, float luck,
        bool boss = false, bool bounty = false)
    {
        int amount = Random.Range(min, max + 1);
        int wave = (WaveManager.Instance?.currentWave ?? 0) + 1;
        int total = VoyageLuck.GoldDrop(amount, luck, Random.value, wave, boss, bounty);
        if (total == 0) return;
        // Large drops carry the bonus on existing coins instead of adding more rigidbodies.
        int count = Mathf.Min(total, Mathf.Max(amount, 12));
        for (int i = 0; i < count; i++)
        {
            var position = center + Random.insideUnitCircle * radius;
            var coin = Instantiate(prefab, position, Quaternion.identity).GetComponent<Coin>();
            coin.value = total / count + (i < total % count ? 1 : 0);
        }
    }

    private Rigidbody2D rb;

    private void Awake()
    {
        // A delayed pickup must never credit a subsequent expedition.
        gold = WaveManager.Instance?.Run?.Gold;
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (isBeingAttracted && playerTransform != null)
        {
            MoveTowardsPlayer();
        }
    }

    public void StartAttraction(Transform player)
    {
        playerTransform = player;
        isBeingAttracted = true;
    }

    private void MoveTowardsPlayer()
    {
        Vector2 direction = (playerTransform.position - transform.position).normalized;
        rb.linearVelocity = direction * magnetSpeed;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            Collect();
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;
        if (gold != null && gold.TryCredit(value))
            VoyageSounds.Current?.CollectCoin();
        Destroy(gameObject);
    }
}
