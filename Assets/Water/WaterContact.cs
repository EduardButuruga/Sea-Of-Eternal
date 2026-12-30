using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
public sealed class WaterContact : MonoBehaviour
{
    [SerializeField] private SpriteRenderer pier;
    [SerializeField] private Shader particleShader;

    // Clockwise waterlines in sprite-local units. Exclude sails, ropes and bowsprit.
    private static readonly Vector2[] dock =
    {
        new(-5.96f,3.32f), new(-.78f,3.32f), new(-.78f,1.31f),
        new(-4.04f,1.31f), new(-4.04f,-.89f), new(2.26f,-.89f),
        new(2.26f,-1.84f), new(3.21f,-1.84f), new(3.21f,-3.18f), new(-5.96f,-3.18f)
    };
    private static readonly Vector2[] broadside =
    {
        new(-1.27f,-.93f), new(.87f,-.96f), new(1.13f,-.78f),
        new(.84f,-1.12f), new(.54f,-1.21f), new(-1.19f,-1.21f)
    };
    private static readonly Vector2[] north =
    {
        new(-.41f,-.3f), new(0,.14f), new(.41f,-.3f), new(.37f,-.88f),
        new(.22f,-1.1f), new(0,-1.17f), new(-.26f,-1.09f), new(-.39f,-.85f)
    };
    private static readonly Vector2[] south =
    {
        new(-.41f,-.46f), new(.41f,-.46f), new(.36f,-.92f),
        new(0,-1.44f), new(-.36f,-.92f)
    };
    private static readonly Vector2[] northEast =
    {
        new(-1.02f,-.82f), new(.83f,.11f), new(.58f,-.51f),
        new(-.26f,-1.07f), new(-.81f,-1.22f)
    };
    private static readonly Vector2[] southEast =
    {
        new(-.96f,-.29f), new(.84f,-.72f), new(.42f,-1.11f),
        new(-.42f,-.87f), new(-.85f,-.61f)
    };

    private SpriteRenderer ship;
    private Rigidbody2D body;
    private ShipMotion motion;
    private Vector2 lastPosition;
    public Vector2 Velocity { get; private set; }
    private Sprite lastSprite;
    private Vector2[] hull;
    private float mirror;
    private ParticleSystem foam, spray;
    private Material material;
    private Unity.Mathematics.Random random;

    private void Start()
    {
        ship = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        motion = GetComponent<ShipMotion>();
        lastPosition = transform.position;
        random = new Unity.Mathematics.Random(9427);
        if (!particleShader || !particleShader.isSupported) return;
        material = new Material(particleShader);
        foam = CreateParticles(false);
        spray = CreateParticles(true);
    }

    private ParticleSystem CreateParticles(bool airborne)
    {
        var item = new GameObject(airborne ? "Sea Spray" : "Contact Foam");
        item.transform.SetParent(transform, false);
        var system = item.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = airborne ? 600 : 2400;
        var shape = system.shape;
        shape.enabled = false;
        var emission = system.emission;
        emission.enabled = false;
        var force = system.forceOverLifetime;
        force.enabled = airborne;
        force.space = ParticleSystemSimulationSpace.World;
        force.y = -10f;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
            new Keyframe(0, airborne ? 1 : .45f), new Keyframe(.28f, 1), new Keyframe(1, .2f)));
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.82f, .43f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var renderer = item.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = airborne ? ship.sortingLayerID : 0;
        renderer.sortingOrder = airborne ? ship.sortingOrder + 1 : -1;
        system.Play();
        return system;
    }

    private void LateUpdate()
    {
        if (!foam || Time.deltaTime <= 0) return;
        if (pier && pier.isVisible && pier.enabled && pier.gameObject.activeInHierarchy)
            BreakWaves(dock, pier.transform.position, 1, Vector2.zero);
        Vector2 position = transform.position;
        Velocity = (position-lastPosition)/Time.deltaTime;
        lastPosition = position;
        if (!body.simulated || !ship.enabled || !ship.sprite || (motion && motion.IsEnemy && !motion.Visible)) return;
        if (ship.sprite != lastSprite)
        {
            lastSprite = ship.sprite;
            string facing = motion && motion.Facing != null ? motion.Facing : lastSprite.name;
            mirror = facing.EndsWith("Left", System.StringComparison.Ordinal) ? -1 : 1;
            hull = facing switch
            {
                "UP" => north,
                "Down" => south,
                "Up Left" or "Up Right" => northEast,
                "Down Left" or "Down Right" => southEast,
                _ => broadside
            };
        }
        BreakWaves(hull, position, mirror, motion && motion.IsEnemy ? Velocity : body.linearVelocity);
    }

    private void BreakWaves(Vector2[] outline, Vector2 center, float flip, Vector2 velocity)
    {
        float t = Time.time;
        float dt = Mathf.Min(.08f, Time.deltaTime);
        bool movingHull = outline == hull && motion;
        Vector2 a = outline[^1];
        a.x *= flip;
        if (movingHull) a = motion.ContactPoint(a) - center;
        foreach (Vector2 vertex in outline)
        {
            Vector2 b = new Vector2(vertex.x * flip, vertex.y);
            if (movingHull) b = motion.ContactPoint(b) - center;
            Vector2 edge = b - a;
            float length = edge.magnitude;
            if (length < .001f) { a = b; continue; }
            Vector2 tangent = edge / length;
            Vector2 normal = Vector2.Perpendicular(tangent) * flip;
            float bow = Mathf.Clamp01(Vector2.Dot(velocity, normal) / 2.5f);
            int steps = Mathf.CeilToInt(length / .19f);
            float span = length / steps;
            for (int i = 0; i < steps; i++)
            {
                Vector2 p = center + a + tangent * ((i + .5f) * span);
                // Match the primary wave in Swells.shader, even while the ship is moored.
                float phase = ShipMotion.WavePhase(p,t);
                float crest = Mathf.SmoothStep(0, 1, (Mathf.Sin(phase) - .42f) / .58f);
                float impact = Mathf.Clamp01(crest * .85f * SeaAtmosphere.Swell + bow);
                float count = (16 + 181*impact) * span * dt;
                int samples = Mathf.FloorToInt(count + random.NextFloat());
                for (int j = 0; j < samples; j++)
                    Splash(p, normal, tangent, span, impact);
            }
            a = b;
        }
    }

    public void BiteSplash(Vector2 contact, Vector2 direction, float strength)
    {
        if (!foam || !spray) return;
        Vector2 tangent = Vector2.Perpendicular(direction);
        float radius = .22f+.24f*strength;
        for (int i=0; i<52*strength; i++)
        {
            float spread = random.NextFloat(-1,1);
            Vector2 origin = contact + radius*(tangent*spread - direction*random.NextFloat(0,.52f));
            Splash(origin,-direction,tangent,.09f,strength);
            float rise = random.NextFloat(1.7f,4.8f)*Mathf.Sqrt(strength);
            Vector2 v = tangent*(spread*2.35f) - direction*random.NextFloat(.22f,1.32f);
            v.y = rise;
            spray.Emit(new ParticleSystem.EmitParams {
                position = origin, velocity = v, startLifetime = rise*.2f,
                startSize = random.NextFloat(.025f,.092f), startColor = new Color(.86f,.97f,1,.95f)
            },1);
        }
        if (CannonballEffects.Current)
            CannonballEffects.Current.Splash(contact,-direction,.58f*strength);
    }

    private void Splash(Vector2 p, Vector2 normal, Vector2 tangent, float span, float impact)
    {
        p += tangent * (random.NextFloat(-.5f,.5f) * span) + normal * random.NextFloat(-.04f,.065f);
        Vector2 drift = normal * random.NextFloat(.08f,.48f) + tangent * random.NextFloat(-.18f,.18f);
        var particle = new ParticleSystem.EmitParams
        {
            position = p,
            velocity = drift,
            startLifetime = random.NextFloat(.38f,1.03f),
            startSize = random.NextFloat(.06f,.275f),
            startColor = new Color(.73f,.95f,1,.33f+.46f*impact)
        };
        foam.Emit(particle, 1);
        if (random.NextFloat() > impact * impact * .76f) return;
        float rise = random.NextFloat(.96f,3.35f) * impact;
        particle.velocity = drift * 1.8f + Vector2.up * rise;
        particle.startLifetime = rise * .2f;
        particle.startSize = random.NextFloat(.027f,.069f);
        particle.startColor = new Color(.88f,.98f,1,.94f);
        spray.Emit(particle, 1);
    }

    private void OnDestroy()
    {
        if (foam) Destroy(foam.gameObject);
        if (spray) Destroy(spray.gameObject);
        Destroy(material);
    }
}
