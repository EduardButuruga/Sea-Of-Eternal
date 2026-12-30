using UnityEngine;

public class HarpoonController : MonoBehaviour
{
    public GameObject harpoon; // Referința la harpon
    public Transform boat; // Referința la barcă
    public float detectionRadius = 0.5f;
    public LayerMask treasureLayer; // Layer-ul pentru cufăr

    private bool isLaunched = false;
    private bool isReturning = false;
    private Transform targetTreasure;
    private Vector3 launchDirection;
    private FloatingChest cardTarget;
    private LineRenderer lineRenderer; // Referință la LineRenderer
    private DistanceJoint2D distanceJoint; // Referință la DistanceJoint2D
    public PlayerStats playerStats;

    void Start()
    {
        if (playerStats == null)
        {
            playerStats = FindAnyObjectByType<PlayerStats>();
        }
        harpoon.SetActive(false);
        lineRenderer = harpoon.GetComponent<LineRenderer>();
        distanceJoint = harpoon.GetComponent<DistanceJoint2D>();
        distanceJoint.enabled = false; // Dezactivează joint-ul inițial
        lineRenderer.enabled = false; // Dezactivează LineRenderer inițial

        // Setează Layer-ul și Order-ul pentru LineRenderer
        lineRenderer.sortingLayerName = "Foreground"; // Asigură-te că acest strat există
        lineRenderer.sortingOrder = 5; // O valoare mai mare pentru a fi desenat deasupra altor obiecte
    }

    void Update()
    {
        if (Time.timeScale <= 0 || WaveManager.Instance?.Preparation.Shopping == true) return;
        // Verifică dacă harponul este dezactivat înainte de a permite o nouă lansare
        if (Input.GetMouseButtonDown(1) && !isLaunched && !harpoon.activeSelf)
        {
            TryLaunchAt(Camera.main.ScreenToWorldPoint(Input.mousePosition));
        }

        if (isLaunched && cardTarget)
        {
            var destination = cardTarget.transform.position;
            harpoon.transform.position = Vector3.MoveTowards(harpoon.transform.position, destination,
                playerStats.launchSpeed * Time.deltaTime);
            UpdateLineRenderer();
            if (Vector2.Distance(harpoon.transform.position, destination) <= detectionRadius)
            {
                cardTarget.Follow(harpoon.transform);
                StartReturning();
            }
        }
        else if (isLaunched)
        {
            harpoon.transform.position += launchDirection * playerStats.launchSpeed * Time.deltaTime;

            // Actualizează linia sforii
            UpdateLineRenderer();

            // Detectarea coliziunii cu OverlapCircle
            Collider2D detectedTreasure = Physics2D.OverlapCircle(harpoon.transform.position, detectionRadius, treasureLayer);
            if (detectedTreasure != null)
            {
                Debug.Log("Harpoon hit a treasure!"); // Debug message specific

                targetTreasure = detectedTreasure.transform;
                detectedTreasure.GetComponent<TreasureController>().AttachToHarpoon(harpoon.transform);
                StartReturning();
            }

            // Verifică dacă distanța maximă relativă la barcă a fost atinsă
            if (Vector3.Distance(boat.position, harpoon.transform.position) >= playerStats.maxDistance)
            {
                StartReturning();
            }
        }

        if (isReturning)
        {
            Vector3 returnPosition = boat.position;
            harpoon.transform.position = Vector3.MoveTowards(harpoon.transform.position, returnPosition, playerStats.returnSpeed * Time.deltaTime);

            // Actualizează linia sforii
            UpdateLineRenderer();

            // Actualizează rotația harponului cu spatele la barcă
            Vector3 directionToBoat = boat.position - harpoon.transform.position;
            float angle = Mathf.Atan2(directionToBoat.y, directionToBoat.x) * Mathf.Rad2Deg;
            harpoon.transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle + 180));

            if (harpoon.transform.position == returnPosition)
            {
                isReturning = false;
                harpoon.SetActive(false);
                lineRenderer.enabled = false; // Dezactivează LineRenderer când harponul este inactiv
                distanceJoint.enabled = false; // Dezactivează DistanceJoint2D când harponul este inactiv
                if (cardTarget)
                {
                    if (!WaveManager.Instance.Retrieve(cardTarget)) CancelChest();
                }
                if (targetTreasure != null)
                {
                    targetTreasure.GetComponent<TreasureController>().DetachFromHarpoon(); // Dezactivează urmărirea harponului
                    targetTreasure = null;
                }
            }
        }
    }

    public void CancelChest()
    {
        if (!cardTarget) return;
        cardTarget.Follow(null);
        cardTarget.Targeted = false;
        cardTarget = null;
        isLaunched = isReturning = false;
        lineRenderer.enabled = false;
        harpoon.SetActive(false);
    }

    private void OnDisable() => CancelChest();

    public bool TryLaunchAt(Vector2 point)
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0 || isLaunched || isReturning || harpoon.activeSelf)
            return false;
        var chest = WaveManager.Instance?.WaterChest;
        if (chest && Vector2.Distance(point, chest.transform.position) <= 1.35f)
        {
            if (Vector2.Distance(boat.position, chest.transform.position) > playerStats.maxDistance) return false;
            point = chest.transform.position;
            if (point == (Vector2)boat.position) return false;
            cardTarget = chest;
            chest.Targeted = true;
        }
        launchDirection = (point - (Vector2)boat.position).normalized;
        if (launchDirection == Vector3.zero) return false;

        harpoon.transform.position = boat.position; // Lansează harponul din poziția bărcii

        // Setează rotația harponului în direcția de lansare
        float angle = Mathf.Atan2(launchDirection.y, launchDirection.x) * Mathf.Rad2Deg;
        harpoon.transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle));

        harpoon.SetActive(true);
        isLaunched = true;
        isReturning = false;

        // Activează DistanceJoint2D și LineRenderer
        distanceJoint.enabled = !cardTarget;
        distanceJoint.connectedBody = boat.GetComponent<Rigidbody2D>();

        lineRenderer.enabled = true;
        lineRenderer.positionCount = 2; // Setează numărul de puncte la 2
        UpdateLineRenderer(); // Actualizează linia sforii imediat după lansare
        return true;
    }

    void StartReturning()
    {
        isLaunched = false;
        isReturning = true;
    }

    void UpdateLineRenderer()
    {
        if (lineRenderer.enabled)
        {
            lineRenderer.SetPosition(0, harpoon.transform.position);
            lineRenderer.SetPosition(1, boat.position);
        }
    }
}
