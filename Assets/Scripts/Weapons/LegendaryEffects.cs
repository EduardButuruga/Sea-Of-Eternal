using UnityEngine;

// One bounded set of strokes per voyage. Only the chosen weapon can trigger it.
public sealed class LegendaryEffects : MonoBehaviour
{
    private static readonly string[] cues =
    {
        "LegendMeteorCannon", "LegendVolcanicCannon", "LegendApocalypse",
        "LegendManOfWar", "LegendHurricane", "LegendFrozenOcean",
        "LegendDeathField", "LegendHellwater", "LegendBlackDeath",
        "LegendExecutioner", "LegendPoseidon", "LegendKraken",
        "LegendRoyalGuard", "LegendPirateLegion", "LegendFlyingDutchman",
    };
    private static readonly Color32[] palette =
    {
        new(255,198,75,255), new(255,93,22,255), new(255,48,72,255),
        new(255,182,89,255), new(92,250,222,255), new(134,219,255,255),
        new(255,142,36,255), new(255,65,21,255), new(148,255,50,255),
        new(255,55,77,255), new(80,195,255,255), new(191,103,255,255),
        new(255,215,56,255), new(255,114,50,255), new(56,255,198,255)
    };

    public static string Cue(WeaponKind weapon, int choice) => cues[3 * (int)weapon + choice];

    // At most 16 reveal strokes plus 12 for the frost crystal.
    private readonly LineRenderer[] strokes = new LineRenderer[28];
    private SpriteRenderer hull;
    private Vector2 origin;
    private float start, duration, next;
    private int style, count;
    private bool transforming;
    private Color color;
    private float t, radius, alpha;

    public static void TransformWeapon(WeaponKind weapon)
    {
        var manager = WaveManager.Instance;
        if (!manager || manager.Run?.Evolution.Primary != weapon ||
            !manager.Run.Evolution.Legendary.HasValue) return;
        manager.Legend.Begin(weapon, PlayerHealth.Instance.transform.position, true);
    }

    public static void Strike(WeaponKind weapon, Vector2 point)
    {
        var manager = WaveManager.Instance;
        if (!manager || !manager.CombatActive || manager.Run?.Evolution.Primary != weapon ||
            !manager.Run.Evolution.Legendary.HasValue) return;
        manager.Legend.Begin(weapon, point, false);
    }

    private void Begin(WeaponKind weapon, Vector2 point, bool reveal)
    {
        if (!reveal && Time.time < next) return;
        if (!hull) hull = PlayerHealth.Instance.playerStats.GetComponent<SpriteRenderer>();
        if (!hull) return;
        int choice = WaveManager.Instance.Run.Evolution.Legendary.Value;
        style = (int)weapon * 3 + choice;
        color = palette[style];
        transforming = reveal;
        start = Time.time;
        duration = reveal ? 1.45f : .68f;
        next = start + (reveal ? 1.45f : .55f);
        origin = point;
        enabled = true;
        VoyageSounds.Current?.Legendary(Cue(weapon, choice), reveal);
        var effects = CannonballEffects.Current;
        if (effects)
        {
            effects.BarrelRing(point, reveal ? 4 : 2, color);
            effects.LegendSparks(point, color, reveal);
        }
    }

    private static Vector2 Ray(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));

    private LineRenderer Stroke(int points, float width, bool bright = false)
    {
        var line = strokes[count];
        if (!line)
        {
            line = strokes[count] = new GameObject("Legendary stroke").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = hull.sharedMaterial;
            line.sortingLayerID = hull.sortingLayerID;
            line.sortingOrder = 49;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
        }
        count++;
        line.enabled = true;
        line.positionCount = points;
        Color tint = bright ? Color.Lerp(color, Color.white, .74f) : color;
        tint.a = alpha;
        line.startColor = line.endColor = tint;
        line.startWidth = width;
        line.endWidth = width * .45f;
        return line;
    }

    private void Slash(Vector2 a, Vector2 b, float width = .09f, bool bright = false)
    {
        var line = Stroke(2, width, bright);
        line.SetPosition(0, origin + a);
        line.SetPosition(1, origin + b);
    }

    private void Arc(Vector2 center, float size, float angle, float span, float spiral = 0, bool bright = false)
    {
        var line = Stroke(33, .085f, bright);
        for (int i = 0; i <= 32; i++)
        {
            float u = i / 32f;
            line.SetPosition(i, origin + center + Ray(angle + span * u) * (size + spiral * u));
        }
    }

    private void LateUpdate()
    {
        t = (Time.time - start) / duration;
        if (t >= 1 || !hull) { enabled = false; return; }
        if (transforming) origin = hull.bounds.center;
        int previous = count;
        count = 0;
        alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, 1, t));
        radius = (transforming ? 4.1f : 2.65f) * (1 - .68f * Mathf.Pow(1 - t, 3));
        if (transforming)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4 + t;
                Arc(Vector2.zero, radius, a, .65f, 0, i % 2 == 0);
                Slash(Ray(a) * radius, Ray(a) * (radius + (i % 2 == 0 ? .7f : .33f)), .12f, true);
            }
        }
        Draw();
        for (int i = count; i < previous; i++) strokes[i].enabled = false;
    }

    private void Draw()
    {
        float r = radius;
        const float turn = 2 * Mathf.PI;
        switch (style)
        {
            case 0: // Comet tails
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 tip = new Vector2(i * .49f, .18f * Mathf.Abs(i));
                    Slash(tip, tip + new Vector2(.48f, 1) * (5 - 2 * t - Mathf.Abs(i)), .19f, i == 0);
                }
                Arc(Vector2.zero, r, 0, turn);
                break;
            case 1: // Lava fountains
                for (int i = -3; i <= 3; i++)
                {
                    var jet = Stroke(13, .15f, i % 2 == 0);
                    for (int j = 0; j <= 12; j++)
                    {
                        float u = (j / 12f + t) * .5f;
                        jet.SetPosition(j, origin + new Vector2(i * u * .94f, u * (1 - u) * (13 - 2 * Mathf.Abs(i))));
                    }
                }
                break;
            case 2: // Fractured blast
            case 10: // Lightning
                bool storm = style == 10;
                for (int i = 0; i < (storm ? 3 : 9); i++)
                {
                    var bolt = Stroke(10, .14f, i % 2 == 0);
                    Vector2 axis = storm ? new Vector2((i - 1) * .35f, 1) : Ray(i * turn / 9);
                    for (int j = 0; j < 10; j++)
                    {
                        float offset = j == 0 ? 0 : Mathf.Sin(j * 72 + i + Mathf.Floor(t * 9)) * .28f;
                        bolt.SetPosition(j, origin + axis * j * (storm ? .72f : r / 8) + Vector2.Perpendicular(axis) * offset);
                    }
                }
                break;
            case 3: // Twin gun batteries
            case 13: // Staggered ranks
                for (int i = 0; i < 10; i++)
                {
                    float sign = i < 5 ? -1 : 1;
                    Vector2 axis = style == 3 ? Vector2.right * sign : new Vector2(.55f * sign, 1);
                    Vector2 p = axis * (r * .62f) + Vector2.Perpendicular(axis) * ((i % 5 - 2) * .48f);
                    Slash(p, p + axis * (1.55f - t), .14f, i % 2 == 0);
                }
                break;
            case 4:
                for (int i = 0; i < 4; i++) Arc(Vector2.zero, .5f, i * turn / 4 + t * 5, 3.8f, r, i % 2 == 0);
                break;
            case 5: // Frost crystal
                for (int i = 0; i < 6; i++)
                {
                    Vector2 d = Ray(i * turn / 6 + .5f);
                    Slash(d * .3f, d * r, .12f, true);
                    var fork = Stroke(3, .1f);
                    Vector2 arm = Vector2.Perpendicular(d) * r * .19f;
                    fork.SetPosition(0, origin + d * r * .78f + arm);
                    fork.SetPosition(1, origin + d * r * .56f);
                    fork.SetPosition(2, origin + d * r * .78f - arm);
                }
                break;
            case 6:
                for (int i = 0; i < 3; i++) Arc(Vector2.zero, r * (1 - .28f * i), 0, turn, 0, i == 1);
                break;
            case 7:
                for (int i = 0; i < 8; i++) Arc(Ray(i * turn / 8) * r * .76f, .35f, t * 2, Mathf.PI, .48f, i % 3 == 0);
                break;
            case 8:
                for (int i = 0; i < 3; i++)
                {
                    Vector2 d = Ray(i * turn / 3 + t);
                    Arc(d * r * .5f, r * .42f, 0, turn);
                    Arc(d * r * .5f, r * .24f, i * turn / 3 + t, 4, 0, true);
                }
                break;
            case 9:
                for (int i = -1; i <= 1; i += 2)
                {
                    var blade = new Vector2(.8f, i) * r;
                    Slash(-blade, blade, .24f);
                    Slash(-blade * .84f, blade, .09f, true);
                }
                break;
            case 11:
                for (int i = 0; i < 5; i++) Arc(Ray(i * turn / 5) * r * .65f, r * .54f, i * turn / 5 + t * 3, 5, -r * .5f, i % 2 == 0);
                break;
            case 12: // Crown over the marked target
                var crown = Stroke(7, .135f);
                for (int i = 0; i < 7; i++)
                    crown.SetPosition(i, origin + new Vector2((i - 3) * .44f, 1.25f + (i % 2 == 0 ? .64f : 0) + t * .65f));
                Slash(new Vector2(-1.22f, 1 + t * .65f), new Vector2(1.22f, 1 + t * .65f), .12f, true);
                break;
            case 14:
                for (int i = 0; i < 5; i++) Arc(new Vector2((i - 2) * .95f, -.3f + t), .5f, 3.2f, 3.1f, 0, i % 2 == 0);
                break;
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < count; i++) strokes[i].enabled = false;
        count = 0;
    }
}
