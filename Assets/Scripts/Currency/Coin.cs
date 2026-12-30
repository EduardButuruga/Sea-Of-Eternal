using UnityEngine;

public class Coin : MonoBehaviour
{
    private Transform playerTransform;
    public float magnetSpeed = 5f; // Viteza cu care moneda se apropie de jucător
    private bool isBeingAttracted = false; // Dacă moneda este atrasă către jucător
    private bool collected;
    private VoyageGold gold;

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
        if (gold != null && gold.TryCredit(1))
            VoyageSounds.Current?.CollectCoin();
        Destroy(gameObject);
    }
}
