using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class HarborGulls : MonoBehaviour
{
    [SerializeField] private Texture2D flight;
    [SerializeField] private Shader flightShader;

    private const int FrameCount = 12;
    private readonly Sprite[] poses = new Sprite[FrameCount];
    private Material plumage, shade;
    private GameObject flock;

    private sealed class Gull
    {
        public readonly Vector2 center, radius;
        public readonly float speed, phase, size;
        public SpriteRenderer bird, shadow;

        public Gull(Vector2 center, Vector2 radius, float speed, float phase, float size)
        {
            this.center = center;
            this.radius = radius;
            this.speed = speed;
            this.phase = phase;
            this.size = size;
        }
    }

    // Ellipses in local pier coordinates, traversed in both directions.
    private readonly Gull[] gulls =
    {
        new(new(-10.7f, .4f), new(4.5f, 3.4f), .59f, 2.6f, .95f),
        new(new(-8.8f, -.3f), new(5.5f, 2.6f), -.48f, 4.1f, .78f),
        new(new(-4.6f, .5f), new(9.4f, 3.7f), .32f, 1.24f, 1.05f),
        new(new(1.7f, .6f), new(4.4f, 2.8f), -.61f, .3f, .88f),
        new(new(1.3f, -.4f), new(5.5f, 4.1f), .43f, 5.2f, .74f)
    };

    private void OnEnable()
    {
        if (!flight || !flightShader || !flightShader.isSupported) return;
        plumage = new Material(flightShader);
        shade = new Material(flightShader);
        shade.SetFloat("_Shadow", 1);
        int width = flight.width / FrameCount;
        for (int i = 0; i < FrameCount; i++)
            poses[i] = Sprite.Create(flight, new Rect(i * width, 0, width, flight.height),
                new Vector2(.4875f, .5f), 36, 0, SpriteMeshType.FullRect);

        flock = new GameObject("Harbor gulls");
        flock.transform.SetParent(transform, false);
        var pier = GetComponent<SpriteRenderer>();
        foreach (var gull in gulls)
        {
            gull.bird = CreateRenderer("Gull", plumage, SortingLayer.NameToID("player"), 25);
            gull.shadow = CreateRenderer("Gull shadow", shade, pier.sortingLayerID, pier.sortingOrder + 1);
        }
        LateUpdate();
    }

    private SpriteRenderer CreateRenderer(string label, Material material, int layer, int order)
    {
        var item = new GameObject(label);
        item.transform.SetParent(flock.transform, false);
        var renderer = item.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = layer;
        renderer.sortingOrder = order;
        return renderer;
    }

    private void LateUpdate()
    {
        if (!flock) return;
        float t = Time.time;
        foreach (var gull in gulls)
        {
            float angle = t * gull.speed + gull.phase;
            float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
            Vector2 point = gull.center + new Vector2(x, y) * gull.radius;
            Vector2 tangent = new Vector2(-y, x) * gull.radius * gull.speed;
            var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-tangent.x, tangent.y) * Mathf.Rad2Deg);

            // End each burst on the outstretched pose and glide until the next one.
            float cycle = Mathf.Repeat(t * (2.1f + gull.size * .65f) + gull.phase, 9);
            float beat = Mathf.Min(cycle, 4);
            int pose = Mathf.FloorToInt(beat * FrameCount) % FrameCount;
            float lift = 1.12f + .28f * Mathf.Sin(2 * angle + gull.phase)
                + .06f * Mathf.Sin(beat * 2 * Mathf.PI);
            gull.bird.sprite = gull.shadow.sprite = poses[pose];
            gull.bird.transform.SetLocalPositionAndRotation(point + Vector2.up * lift, rotation);
            gull.shadow.transform.SetLocalPositionAndRotation(point + Vector2.right * (.38f * lift), rotation);
            gull.bird.transform.localScale = Vector3.one * gull.size;
            gull.shadow.transform.localScale = Vector3.one * (gull.size * .91f);
        }
    }

    private void OnDisable()
    {
        if (!flock) return;
        flock.SetActive(false);
        Destroy(flock);
        Destroy(plumage);
        Destroy(shade);
        foreach (var pose in poses) Destroy(pose);
    }
}
