using System.Collections;
using UnityEngine;

public class CannonController : MonoBehaviour
{
    public event System.Action<Vector2> Fired;
    private Camera mainCamera;
    private Transform cannonPoint;
    public Transform cannonTip; // Referință către punctul de referință din vârful tunului
    public GameObject cannonballPrefab; // Prefab pentru ghiulea
    public Animator animator; // Animator pentru tun
    public PlayerCtrl playerController; // Referință către scriptul PlayerCtrl pentru a obține viteza bărcii
    public PlayerStats playerStats;

    private Vector3 lastMousePosition; // Ultima poziție a cursorului la momentul tragerii

    public AudioSource audioSource; // Componenta AudioSource
    public AudioClip shootSound; // Sunetul de împușcare

    private bool canFire = true;
    private Coroutine firingCoroutine;
    private bool isCriticalHit; // Variabilă pentru a stoca dacă lovitura este critică

    private float pivotOffset;

    private void Awake()
    {
        // The carriage center lies 26% across the shared cannon sprite.
        Sprite sprite = GetComponent<SpriteRenderer>().sprite;
        if (sprite) pivotOffset = (sprite.pivot.x - sprite.rect.width * 0.26f) / sprite.pixelsPerUnit;
    }

    void Start()
    {
        if (playerStats == null)
        {
            playerStats = FindAnyObjectByType<PlayerStats>();
        }
        mainCamera = Camera.main;
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    void Update()
    {
        if (Time.timeScale <= 0 || WaveManager.Instance?.Preparation.Shopping == true) return;
        if (playerController.isInPort) return;

        // Obține poziția cursorului în lumea jocului
        Vector3 mousePosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mousePosition.z = 0; // Asigură-te că z-ul este 0 pentru calcul corect

        Vector3 anchor = cannonPoint ? cannonPoint.position : transform.position;
        Vector3 direction = mousePosition - anchor;

        // Calculează unghiul pentru a roti tunul
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
        AlignCarriage();

        // Verifică dacă jucătorul apasă butonul stâng de mouse
        if (Input.GetMouseButtonDown(0))
        {
            if (WaveManager.Instance?.Preparation.Active == true &&
                UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() == true) return;
            if (canFire) Fire();
        }
    }

    private void Fire()
    {
        if (canFire)
        {
            // Salvează poziția cursorului la momentul tragerii
            lastMousePosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            lastMousePosition.z = 0; // Asigură-te că z-ul este 0 pentru calcul corect

            // Determină dacă lovitura este critică
            isCriticalHit = Random.value < playerStats.HandCannonCriticalStrikeChance;

            // Activează trigger-ul pentru animația de tragere
            animator.SetTrigger("Shoot");

            // Pornește cooldown-ul
            StartCoroutine(Cooldown());
        }
    }

    // Această metodă va fi apelată de evenimentul de animație
    public void FireCannonball()
    {
        // Instanțiază ghiuleaua la poziția vârfului tunului
        GameObject cannonball = Instantiate(cannonballPrefab, cannonTip.position, Quaternion.identity);

        // Calculează direcția de la vârful tunului către ultima poziție a cursorului
        Vector2 direction = (lastMousePosition - cannonTip.position).normalized;

        // Setează rotația ghiulelei în funcție de direcție
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        cannonball.transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle));
        Fired?.Invoke(direction);

        // Adaugă o forță ghiulelei pentru a o lansa în direcția cursorului
        Rigidbody2D rb = cannonball.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            // Compensează viteza bărcii
            Vector2 boatVelocity = playerController != null ? playerController.GetComponent<Rigidbody2D>().linearVelocity : Vector2.zero;
            rb.linearVelocity = direction * playerStats.HandCannonCannonballSpeed + boatVelocity;
        }

        // Setează parametrul isCritical în Animatorul cannonball-ului
        Animator cannonballAnimator = cannonball.GetComponent<Animator>();
        if (cannonballAnimator != null)
        {
            Debug.Log($"Critical Hit: {isCriticalHit}"); // Linie de debug
            cannonballAnimator.SetFloat("isCritical", isCriticalHit ? 1f : 0f);
        }

        // Aplică damage-ul și șansa de lovitură critică
        Bullet cannonballScript = cannonball.GetComponent<Bullet>();
        if (cannonballScript != null)
        {
            float finalDamage = playerStats.HandCannonDamage * playerStats.dmgMultiplier;
            if (isCriticalHit)
            {
                finalDamage *= playerStats.HandCannonCriticalDamageMultiplier;
                Debug.Log("Critical hit!");
            }
            cannonballScript.SetDamage(finalDamage, isCriticalHit);
        }

        // Redă sunetul de împușcare
        if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound);
        }
    }

    private IEnumerator Cooldown()
    {
        canFire = false;
        yield return new WaitForSeconds(1f / playerStats.HandCannonAttackSpeed);
        canFire = true;
    }

    public void SetCannonPoint(Transform point)
    {
        cannonPoint = point;
        AlignCarriage();
    }

    private void AlignCarriage()
    {
        if (!cannonPoint) return;

        transform.position = cannonPoint.position + transform.TransformVector(Vector3.right * pivotOffset);
    }
    public void OnDeath()
    {
        gameObject.SetActive(false);
    }

    public void ResetCannon()
    {
        // Deactivation on death stops the cooldown coroutine before it can finish.
        canFire = true;
        gameObject.SetActive(true);
        transform.position = new Vector3(-0.968f, -0.58f, 0f);
        canFire = true;
    }
}
