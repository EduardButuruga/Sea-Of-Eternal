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
    private LineRenderer reload, backing;
    private IFlatDamageTarget target;
    private int next;
    private float scanAt, fireAt, reloadAt, reloadDuration;
    public int CrewSize => build.Size(stats.musketCount);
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
        marker = Line("Priority target", .095f, Color.yellow, 50);
        marker.positionCount = 3;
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

    public static float Damage(ShipStats p, float distance, float healthFraction, bool boss, bool critical)
    {
        float bonus = (distance <= 5 ? p.musketClose : 0) + (healthFraction < .3f ? p.musketFinish : 0)
            + (boss ? p.musketBoss : 0);
        return p.musketDamage * p.dmgMultiplier * (1 + bonus) * (critical ? p.musketMultiplier : 1);
    }

    private MusketeerBuild build;
    private readonly LineRenderer[] traces = new LineRenderer[32];
    private readonly float[] expires = new float[32];
    private readonly System.Collections.Generic.HashSet<IFlatDamageTarget> firstRank = new();
    private readonly RaycastHit2D[] hits = new RaycastHit2D[32];
    private IFlatDamageTarget marked, priority;
    private float markUntil, orderAt, coverAt, soundAt;
    private int trace, volleys;
    private LineRenderer marker;

    private static bool Live(IFlatDamageTarget enemy) => (enemy as Component) && enemy.Alive;
    private static Vector2 Pos(IFlatDamageTarget enemy) => ((Component)enemy).transform.position;
    private Vector2 Position => stats.transform.position;

    public static float ApplyMark(IFlatDamageTarget enemy, float amount)
    {
        var waves = WaveManager.Instance;
        if (!waves || !waves.CombatActive || !waves.Crew) return amount;
        var crew = waves.Crew;
        if (enemy == crew.priority) amount *= 1.3f;
        if (enemy == crew.marked && Time.time < crew.markUntil) amount *= 1.2f;
        return amount;
    }

    private IFlatDamageTarget FindTarget(IFlatDamageTarget exclude = null)
    {
        IFlatDamageTarget best = null;
        float score = float.MinValue;
        int count = Physics2D.OverlapCircle(Position, stats.musketDetection, filter, contacts);
        for (int i = 0; i < count; i++)
        {
            var enemy = contacts[i].GetComponentInParent<IFlatDamageTarget>();
            if (enemy == exclude || !Live(enemy)) continue;
            float distance = (Pos(enemy) - Position).sqrMagnitude;
            if (distance > stats.musketRange * stats.musketRange) continue;
            float value = build.Sharp ? enemy.CurrentHealth : -distance;
            if (value <= score) continue;
            best = enemy;
            score = value;
        }
        return best;
    }

    private void UpdateMark()
    {
        if (Time.time >= markUntil) marked = null;
        else if (!Live(marked)) marked = build.Spotter ? target : null;
        var focus = Live(priority) ? priority : marked;
        marker.enabled = Live(focus);
        if (!marker.enabled) return;
        Vector2 top = Pos(focus) + Vector2.up * .86f;
        marker.SetPosition(0, top + new Vector2(-.22f, .22f));
        marker.SetPosition(1, top);
        marker.SetPosition(2, top + new Vector2(.22f, .22f));
    }

    private void LateUpdate()
    {
        for (int i = 0; i < traces.Length; i++)
            if (traces[i] && Time.time >= expires[i]) traces[i].enabled = false;
        if (!manager.CombatActive)
        {
            next = volleys = 0;
            reloadAt = fireAt = scanAt = orderAt = coverAt = markUntil = 0;
            marker.enabled = backing.enabled = reload.enabled = false;
            target = marked = priority = null;
            firstRank.Clear();
            ClearGhosts();
            return;
        }
        if (WeaponCommands.Paused) return;
        build = new MusketeerBuild(manager.Run.Evolution, manager.Run.Market.Ammunition);
        if (Time.time >= scanAt || (target != null && !Live(target)))
        {
            target = FindTarget();
            scanAt = Time.time + .12f;
            bool order = build.Order && priority != null && target != null && target != priority && Time.time >= orderAt;
            if (build.Royal && target != priority && Live(target))
                LegendaryEffects.Strike(WeaponKind.Musketeers, Pos(target));
            priority = build.Royal ? target : null;
            if (order)
            {
                orderAt = Time.time + 5;
                FireRank(0, CrewSize, false);
            }
        }
        UpdateMark();
        UpdateReload();
        UpdateGhosts();
        if (!Live(target) || Vector2.Distance(Pos(target), Position) > stats.musketRange) return;
        if (Reloading)
        {
            if (coverAt > 0 && Time.time >= coverAt)
            {
                coverAt = 0;
                FireDeck(0, 1, false);
            }
            return;
        }
        if (Time.time < fireAt) return;
        int size = CrewSize;
        if (next == 0) firstRank.Clear();
        int count = build.Legion ? 5 : build.Volley ? size : 1;
        if (build.Legion && next == 0) LegendaryEffects.Strike(WeaponKind.Musketeers, Position);
        FireRank(next, count, build.Legion && next > 0);
        fireAt = Time.time + (build.Legion ? 2f : 1f) / stats.musketRate;
        next += count;
        if (next < size) return;
        next = 0;
        reloadDuration = stats.musketReload;
        reloadAt = Time.time + reloadDuration;
        coverAt = build.Cover ? Time.time + reloadDuration * .5f : 0;
        if (build.Spectral && ++volleys % 3 == 0) Summon();
    }

    private void FireRank(int start, int count, bool second)
    {
        for (int i = start; i < start + count; i++) FireDeck(i, 1, second);
        if (build.SecondRank)
            for (int i = start + count - 2; i < start + count; i++) FireDeck(i, .5f, second);
    }

    private void FireDeck(int index, float scale, bool second)
    {
        if (!Live(target)) target = FindTarget();
        if (!Live(target)) return;
        Vector2 local = DeckPoint(ship ? ship.Facing : "Right", index, CrewSize);
        Vector2 muzzle = ship ? ship.ContactPoint(local) : Position + local;
        bool crit = build.FirstBlood && target.HealthFraction >= 1 ||
            build.Thunder && second && firstRank.Contains(target) || Random.value < stats.musketCrit;
        if (build.Thunder && !second) firstRank.Add(target);
        Shoot(muzzle, target, scale, crit, false);
        if (crit && build.Mark)
        {
            marked = target;
            markUntil = Time.time + 3;
        }
        if (build.Ghost && !Live(target) && Random.value < .4f) Summon();
    }

    private void Shoot(Vector2 muzzle, IFlatDamageTarget enemy, float scale, bool critical, bool spectral)
    {
        Vector2 point = Pos(enemy);
        float amount = Damage(stats, Vector2.Distance(Position, point), enemy.HealthFraction, enemy is not maxHealth, critical);
        trace = (trace + 1) % traces.Length;
        var shot = traces[trace];
        if (!shot) shot = traces[trace] = Line("Musket tracer", .055f, Color.white, 48);
        shot.enabled = true;
        shot.SetPosition(0, muzzle);
        shot.SetPosition(1, point);
        shot.startColor = spectral ? Color.cyan : critical ? Color.red : new Color(1,.62f,.19f);
        shot.endColor = spectral ? new Color(.6f,1,1) : new Color(1,.96f,.72f);
        expires[trace] = Time.time + .1f;
        if (spectral) CannonballEffects.Current?.Fuse(muzzle, Color.cyan);
        else CannonballEffects.Current?.MusketFlash(muzzle, (point - muzzle).normalized);
        CannonballEffects.Current?.Fuse(point, Color.white);
        if (Time.time >= soundAt && cannon && cannon.audioSource && cannon.shootSound)
        {
            soundAt = Time.time + .055f;
            cannon.audioSource.PlayOneShot(cannon.shootSound, .22f);
        }
        enemy.StrikeFrom(WeaponKind.Musketeers, amount * scale, critical);
        Fired?.Invoke(muzzle);
    }

    private struct Gunner
    {
        public int rounds;
        public float fire, end;
        public bool split;
    }

    private readonly Gunner[] gunners = new Gunner[3];
    private bool summoned;
    private SpriteRenderer phantom;
    private float arrival, departure, broadsideAt;

    private void ClearGhosts()
    {
        summoned = false;
        arrival = departure = 0;
        if (phantom) phantom.enabled = false;
        System.Array.Clear(gunners, 0, gunners.Length);
    }

    private void Summon()
    {
        for (int i = 0; i < gunners.Length; i++)
        {
            if (gunners[i].rounds > 0) continue;
            gunners[i] = new Gunner
            {
                rounds = !summoned && build.Haunted ? 4 : 3,
                split = !summoned && build.Watch,
                fire = Time.time + .2f,
                end = Time.time + 4
            };
            summoned = true;
            return;
        }
    }

    private void UpdateGhosts()
    {
        for (int i = 0; i < gunners.Length; i++)
        {
            ref Gunner gun = ref gunners[i];
            if (Time.time >= gun.end) gun.rounds = 0;
            if (gun.rounds == 0 || Time.time < gun.fire || !Live(target)) continue;
            Vector2 origin = Position + new Vector2((i - 1) * 1.3f, .8f);
            var other = gun.split ? FindTarget(target) : null;
            GhostShot(origin, target);
            if (Live(other)) GhostShot(origin, other);
            gun.fire = Time.time + .5f;
            gun.rounds--;
        }
        if (!build.Dutchman) return;
        if (departure == 0)
        {
            if (Time.time < arrival || !Live(target)) return;
            if (!phantom)
            {
                phantom = new GameObject("Flying Dutchman").AddComponent<SpriteRenderer>();
                phantom.transform.SetParent(transform);
                phantom.sortingLayerID = hull.sortingLayerID;
                phantom.sortingOrder = hull.sortingOrder + 1;
                phantom.transform.localScale = hull.transform.lossyScale * .82f;
            }
            LegendaryEffects.Strike(WeaponKind.Musketeers, Position + new Vector2(2.5f, 2.2f));
            phantom.enabled = true;
            departure = Time.time + 4;
            arrival = Time.time + 10;
            broadsideAt = Time.time + .45f;
        }
        float left = departure - Time.time;
        Vector2 center = Position + new Vector2((left - 2) * 1.25f, 2.2f);
        phantom.transform.position = center;
        phantom.sprite = hull.sprite;
        phantom.flipX = hull.flipX;
        phantom.color = new Color(.23f, 1, .95f, .72f * Mathf.Clamp01(Mathf.Min(4 - left, left) * 2));
        if (left <= 0)
        {
            if (build.Broadside)
                for (int i = -2; i <= 2; i++) GhostShot(center + Vector2.right * (.45f * i), FindTarget());
            phantom.enabled = false;
            departure = 0;
        }
        else if (Time.time >= broadsideAt && Live(target))
        {
            GhostShot(center, target);
            broadsideAt = Time.time + .75f;
        }
    }

    // Spectral damage never enters the direct-kill summon path.
    private void GhostShot(Vector2 origin, IFlatDamageTarget enemy)
    {
        if (!Live(enemy)) return;
        Vector2 direction = (Pos(enemy) - origin).normalized;
        Vector2 point = Pos(enemy);
        Shoot(origin, enemy, .7f, false, true);
        if (!build.Pierce) return;
        int count = Physics2D.Raycast(point, direction, filter, hits, stats.musketRange);
        for (int i = 0; i < count; i++)
        {
            var other = hits[i].collider.GetComponentInParent<IFlatDamageTarget>();
            if (other == enemy || !Live(other)) continue;
            Shoot(point, other, .7f, false, true);
            break;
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
