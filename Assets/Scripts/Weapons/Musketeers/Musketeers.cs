using UnityEngine;

// One firing order and one reload clock for the whole crew.
public sealed class Musketeers : MonoBehaviour
{
    public const int Limit = 10;
    private SpriteRenderer hull;
    private readonly Collider2D[] contacts = new Collider2D[128];
    private ContactFilter2D filter;
    private WaveManager manager;
    private PlayerStats stats;
    private ShipMotion ship;
    private Cannon cannon;
    private LineRenderer shot, reload, backing;
    private IFlatDamageTarget target;
    private int next;
    private float scanAt, fireAt, reloadAt, reloadDuration, fadeAt;
    public int CrewSize => Mathf.Clamp(stats.musketCount, 1, Limit);
    public bool Reloading => reloadAt > Time.time;
    public event System.Action<Vector2> Fired;

    public void Initialize(WaveManager waves, PlayerStats player)
    {
        manager = waves;
        stats = player;
        ship = player.GetComponent<ShipMotion>();
        cannon = player.GetComponent<Cannon>();
        filter.SetLayerMask(LayerMask.GetMask("Enemy"));
        filter.useTriggers = true;
        hull = player.GetComponent<SpriteRenderer>();
        backing = Line("Reload track", .13f, new Color32(36,20,25,240), 46);
        reload = Line("Reload progress", .075f, new Color32(255,209,94,255), 47);
        shot = Line("Musket tracer", .055f, Color.white, 48);
    }

    private LineRenderer Line(string label, float width, Color tint, int order)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.transform.SetParent(transform);
        line.sharedMaterial = hull.sharedMaterial;
        line.sortingLayerID = hull.sortingLayerID;
        line.sortingOrder = order;
        line.startColor = line.endColor = tint;
        line.startWidth = line.endWidth = width;
        line.positionCount = 2;
        line.enabled = false;
        return line;
    }

    private bool HasTarget => (target as Component) && target.Alive;
    private Vector2 Position => stats.transform.position;

    private void Scan()
    {
        target = null;
        float best = float.MaxValue;
        int count = Physics2D.OverlapCircle(Position, stats.musketDetection, filter, contacts);
        for (int i = 0; i < count; i++)
        {
            var enemy = contacts[i].GetComponentInParent<IFlatDamageTarget>();
            if (enemy == null || !enemy.Alive) continue;
            float distance = ((Vector2)((Component)enemy).transform.position - Position).sqrMagnitude;
            if (distance >= best) continue;
            target = enemy;
            best = distance;
        }
        scanAt = Time.time + .12f;
    }

    public static float Damage(ShipStats p, float distance, float healthFraction, bool boss, bool critical)
    {
        float bonus = (distance <= 5 ? p.musketClose : 0) + (healthFraction < .3f ? p.musketFinish : 0)
            + (boss ? p.musketBoss : 0);
        return p.musketDamage * p.dmgMultiplier * (1 + bonus) * (critical ? p.musketMultiplier : 1);
    }

    private void LateUpdate()
    {
        if (!manager.CombatActive)
        {
            next = 0;
            reloadAt = fireAt = scanAt = 0;
            shot.enabled = false;
            target = null;
        }
        bool active = manager.CombatActive && !WeaponCommands.Paused;
        if (active && Time.time >= scanAt) Scan();
        UpdateReload();
        if (shot.enabled && Time.time >= fadeAt) shot.enabled = false;
        if (!active || !HasTarget || Time.time < fireAt || Reloading) return;
        Vector2 point = ((Component)target).transform.position;
        float distance = Vector2.Distance(point, Position);
        if (distance > stats.musketRange) return;
        Vector2 local = DeckPoint(ship ? ship.Facing : "Right", next, CrewSize);
        Vector2 muzzle = ship ? ship.ContactPoint(local) : Position + local;
        bool critical = Random.value < stats.musketCrit;
        float amount = Damage(stats, distance, target.HealthFraction, target is not maxHealth, critical);
        shot.enabled = true;
        shot.SetPosition(0, muzzle);
        shot.SetPosition(1, point);
        shot.startColor = critical ? Color.red : new Color(1,.62f,.19f);
        shot.endColor = new Color(1,.96f,.72f);
        fadeAt = Time.time + .085f;
        CannonballEffects.Current?.MusketFlash(muzzle, (point - muzzle).normalized);
        CannonballEffects.Current?.Fuse(point, Color.white);
        if (cannon && cannon.audioSource && cannon.shootSound)
            cannon.audioSource.PlayOneShot(cannon.shootSound, .22f);
        target.TakeDamage(amount, critical);
        Fired?.Invoke(muzzle);
        fireAt = Time.time + 1 / stats.musketRate;
        if (++next >= CrewSize)
        {
            next = 0;
            reloadDuration = stats.musketReload;
            reloadAt = Time.time + reloadDuration;
        }
    }

    // The projected deck narrows as the bow turns toward or away from the camera.
    // Alternate ends before using the middle so consecutive flashes stay distinct.
    public static Vector2 DeckPoint(string facing, int index, int count)
    {
        int row = index / 5;
        int width = Mathf.Min(5, count - row * 5);
        int slot = index % 5;
        int column = slot % 2 == 0 ? slot / 2 : width - 1 - slot / 2;
        float along = width <= 1 ? 0 : 2f * column / (width - 1) - 1;
        float lane = count <= 5 ? 0 : row == 0 ? -.14f : .14f;
        return facing switch
        {
            "UP" or "Down" => new Vector2(along * .64f, -.34f + lane),
            "Up Left" or "Down Right" => new Vector2(along * .8f, -.43f - along * .28f + lane),
            "Up Right" or "Down Left" => new Vector2(along * .8f, -.43f + along * .28f + lane),
            _ => new Vector2(along * 1.06f, -.52f + lane + .12f * Mathf.Abs(along))
        };
    }

    private void UpdateReload()
    {
        backing.enabled = reload.enabled = Reloading;
        if (!Reloading) return;
        Vector2 left = Position + new Vector2(-.84f, -1.25f);
        backing.SetPosition(0, left);
        backing.SetPosition(1, left + Vector2.right * 1.68f);
        reload.SetPosition(0, left);
        reload.SetPosition(1, left + Vector2.right * (1.68f * (1 - (reloadAt - Time.time) / reloadDuration)));
    }
}
