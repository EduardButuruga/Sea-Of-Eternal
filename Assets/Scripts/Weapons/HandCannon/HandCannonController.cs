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
    private Coroutine cooldown;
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
        if (WeaponCommands.Paused) return;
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

        bool rapid = WaveManager.Instance?.Run?.Cannon.Build.Rapid == true;
        if (WeaponCommands.Pressed(WeaponKind.HandCannon, rapid)) TryFireAt(mousePosition);
    }

    public bool TryFireAt(Vector2 point)
    {
        if (!canFire || !isActiveAndEnabled || WeaponCommands.Paused || playerController.isInPort) return false;
        lastMousePosition = point;
        var stats = new CannonStats(playerStats, WeaponKind.HandCannon,
            WaveManager.Instance?.Run?.Market.Ammunition ?? Ammo.None);
        isCriticalHit = Random.value < stats.CriticalChance;
        animator.SetTrigger("Shoot");
        cooldown = StartCoroutine(Cooldown(stats.Interval));
        return true;
    }

    // Shoot.anim controls the launch frame. Aim and critical roll belong to the click.
    public void FireCannonball()
    {
        var run = WaveManager.Instance?.Run;
        if (run == null || !playerController || playerController.isInPort) return;
        Vector2 direction = (lastMousePosition - cannonTip.position).normalized;
        Fired?.Invoke(direction);
        Vector2 velocity = playerController.GetComponent<Rigidbody2D>().linearVelocity;
        var attack = new CannonAttack(run.Cannon, cannonballPrefab,
            new CannonStats(playerStats, WeaponKind.HandCannon, run.Market.Ammunition));
        attack.Launch(cannonTip.position, direction, velocity, isCriticalHit, lastMousePosition);
        if (attack.FreeReload && !canFire)
        {
            StopCoroutine(cooldown);
            canFire = true;
        }
        if (audioSource && shootSound) audioSource.PlayOneShot(shootSound);
    }

    private IEnumerator Cooldown(float interval)
    {
        canFire = false;
        yield return new WaitForSeconds(interval);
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
