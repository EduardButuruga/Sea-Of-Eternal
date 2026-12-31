using UnityEngine;

public class HarpoonController : MonoBehaviour
{
    public GameObject harpoon;
    public Transform boat;
    public float detectionRadius = .5f;
    public LayerMask treasureLayer;
    public PlayerStats playerStats;

    private FloatingChest cardTarget;
    private TreasureController treasure;
    private LineRenderer rope;
    private bool returning;
    private GameObject combat;
    private HarpoonAttack flight;
    private float nextHeal;
    public bool Busy => flight || harpoon.activeSelf;

    void Start()
    {
        if (!playerStats) playerStats = FindAnyObjectByType<PlayerStats>();
        harpoon.SetActive(false);
        rope = harpoon.GetComponent<LineRenderer>();
        harpoon.GetComponent<DistanceJoint2D>().enabled = false;
        rope.enabled = false;
        rope.sortingLayerName = "Foreground";
        rope.sortingOrder = 5;
    }

    void Update()
    {
        if (WeaponCommands.Paused) return;
        if (!Busy && WeaponCommands.Pressed(WeaponKind.Harpoon))
            TryLaunchAt(Camera.main.ScreenToWorldPoint(Input.mousePosition));
        if (!harpoon.activeSelf) return;
        if (!cardTarget && !treasure) { CancelLoot(); return; }

        var stats = new HarpoonStats(playerStats);
        Vector2 destination = returning ? boat.position : cardTarget ? cardTarget.transform.position : treasure.transform.position;
        var tip = harpoon.transform;
        var point = Vector2.MoveTowards(tip.position, destination,
            (returning ? stats.ReturnSpeed : stats.LaunchSpeed) * Time.deltaTime);
        tip.position = point;
        Vector2 offset = point - (Vector2)boat.position;
        if (offset.sqrMagnitude > .001f) tip.right = offset;
        rope.SetPosition(0, point);
        rope.SetPosition(1, boat.position);
        if (!returning && offset.magnitude > stats.Reach + detectionRadius) { CancelLoot(); return; }
        if (Vector2.Distance(point, destination) > (returning ? .05f : detectionRadius)) return;
        if (!returning)
        {
            if (cardTarget) cardTarget.Follow(tip);
            else treasure.AttachToHarpoon(tip);
            returning = true;
            return;
        }
        if (cardTarget) WaveManager.Instance.Retrieve(cardTarget);
        if (treasure) { treasure.Deliver(); treasure = null; }
        CancelLoot();
    }

    public void CancelChest()
    {
        if (cardTarget) CancelLoot();
    }

    private void CancelLoot()
    {
        if (cardTarget)
        {
            cardTarget.Follow(null);
            cardTarget.Targeted = false;
        }
        if (treasure && returning) treasure.DetachFromHarpoon();
        cardTarget = null;
        treasure = null;
        returning = false;
        if (rope) rope.enabled = false;
        if (harpoon) harpoon.SetActive(false);
    }

    public void CancelCombat()
    {
        if (combat)
        {
            combat.SetActive(false);
            Destroy(combat);
            combat = null;
        }
        flight = null;
    }

    public void CancelAll()
    {
        CancelCombat();
        CancelLoot();
        nextHeal = 0;
    }

    private void OnDisable() => CancelAll();

    public bool TryLaunchAt(Vector2 point)
    {
        var manager = WaveManager.Instance;
        if (!isActiveAndEnabled || !rope || WeaponCommands.Paused || Busy || manager?.Run == null) return false;
        Vector2 start = boat.position;
        float reach = new HarpoonStats(playerStats).Reach;
        var chest = manager.WaterChest;
        if (chest && Vector2.Distance(point, chest.transform.position) <= 1.35f)
        {
            if (Vector2.Distance(start, chest.transform.position) > reach) return false;
            cardTarget = chest;
            chest.Targeted = true;
        }
        else
        {
            float best = float.MaxValue;
            foreach (var hit in Physics2D.OverlapCircleAll(point, detectionRadius, treasureLayer))
            {
                var loot = hit.GetComponentInParent<TreasureController>();
                if (!loot) continue;
                float distance = Vector2.Distance(point, loot.transform.position);
                if (distance < best) { treasure = loot; best = distance; }
            }
            if (treasure && Vector2.Distance(start, treasure.transform.position) > reach)
            {
                treasure = null;
                return false;
            }
        }

        if (cardTarget || treasure)
        {
            harpoon.transform.position = start;
            harpoon.SetActive(true);
            rope.enabled = true;
            rope.positionCount = 2;
            rope.SetPosition(0, start);
            rope.SetPosition(1, start);
            return true;
        }

        if (point == start || !manager.CombatActive) return false;
        if (!combat) combat = new GameObject("Harpoon casts");
        var cast = new GameObject("Cast");
        cast.transform.SetParent(combat.transform);
        flight = cast.AddComponent<HarpoonAttack>();
        flight.Launch(this, point, new HarpoonBuild(manager.Run.Evolution, manager.Run.Market.Ammunition));
        return true;
    }

    internal void Returned(HarpoonAttack cast)
    {
        if (flight == cast) flight = null;
    }

    internal void Heal()
    {
        if (Time.time < nextHeal || playerStats.currentHealth <= 0) return;
        nextHeal = Time.time + 2;
        playerStats.currentHealth = Mathf.Min(playerStats.maxHealth, playerStats.currentHealth + 2);
        PlayerHealth.Instance.healthBar.SetHealth(playerStats.currentHealth);
    }
}
