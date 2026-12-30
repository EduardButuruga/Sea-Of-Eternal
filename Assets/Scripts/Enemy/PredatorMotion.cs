using UnityEngine;

// The chase script owns heading and collisions. Only the visible body follows the swimming stroke.
[RequireComponent(typeof(SpriteRenderer))]
public sealed class PredatorMotion : MonoBehaviour
{
    internal enum Species { Shark, Piranha, Orca }
    internal Species Kind => species;
    [SerializeField] private bool boss;
    internal bool IsBoss => boss;
    internal float Length => length;
    internal Vector4 BitePose { get; set; }
    [SerializeField] private Species species;
    [SerializeField] private Texture2D atlas;
    [SerializeField] private Shader skinShader, foamShader;
    [SerializeField] private GameObject oldFoam;

    private static Mesh grid;
    private static Material skin, foam;
    private static int users;
    private static uint sequence;
    private SpriteRenderer source;
    private MeshRenderer body;
    private ParticleSystem bubbles;
    private MaterialPropertyBlock settings;
    private Vector2 last;
    private float length, phase, distance;
    private Unity.Mathematics.Random noise;

    private void Awake()
    {
        if (!atlas || !skinShader || !skinShader.isSupported || !foamShader || !foamShader.isSupported) return;
        source = GetComponent<SpriteRenderer>();
        if (!grid)
        {
            grid = BuildBody();
            skin = new Material(skinShader);
            foam = new Material(foamShader);
        }
        users++;
        var model = new GameObject("Swimming Body");
        model.layer = gameObject.layer;
        model.transform.SetParent(transform,false);
        model.AddComponent<MeshFilter>().sharedMesh = grid;
        body = model.AddComponent<MeshRenderer>();
        body.sharedMaterial = skin;
        body.sortingLayerID = source.sortingLayerID;
        body.sortingOrder = source.sortingOrder;
        body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        settings = new MaterialPropertyBlock();
        // Atlas bounds in pixels, measured from the top left.
        (Vector4 rect, float size) = species switch
        {
            Species.Shark => (new Vector4(0,34,112,44),1.25f),
            Species.Piranha => (new Vector4(0,14,64,36),.54f),
            _ => (new Vector4(0,40,128,48),3.12f)
        };
        // Each renderer owns its atlas binding, even when both ranks swim together.
        settings.SetTexture("_MainTex",atlas);
        if (boss)
        {
            Vector4 jaw;
            (rect, jaw) = species switch
            {
                Species.Shark => (new Vector4(0,0,1254,412),new Vector4(.867f,.36f,.56f,1)),
                Species.Piranha => (new Vector4(274,413,663,361),new Vector4(.833f,.38f,.62f,1)),
                _ => (new Vector4(0,775,1254,479),new Vector4(.879f,.39f,.66f,1))
            };
            settings.SetVector("_Jaw",jaw);
        }
        length = size * Mathf.Abs(transform.lossyScale.x);
        model.transform.localScale = Vector3.one * size;
        settings.SetVector("_Region",new Vector4(rect.x,atlas.height-rect.y-rect.w,rect.z,rect.w)/atlas.width);
        noise = Unity.Mathematics.Random.CreateFromIndex(sequence++);
        phase = noise.NextFloat(0,6.28f);
        CreateWake();
    }

    private void CreateWake()
    {
        var item = new GameObject("Surface Bubbles");
        item.transform.SetParent(transform,false);
        bubbles = item.AddComponent<ParticleSystem>();
        bubbles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = bubbles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 210;
        var shape = bubbles.shape;
        shape.enabled = false;
        var emission = bubbles.emission;
        emission.enabled = false;
        var fade = bubbles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(.86f,0),new GradientAlphaKey(.62f,.34f),new GradientAlphaKey(0,1)});
        fade.color = gradient;
        var renderer = item.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = foam;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder-1;
    }

    private void OnEnable()
    {
        if (!body) return;
        source.forceRenderingOff = true;
        oldFoam.SetActive(false);
        body.gameObject.SetActive(true);
        bubbles.Play();
        last = transform.position;
        Pose();
    }

    private void Pose()
    {
        float rate = species == Species.Piranha ? 15 : species == Species.Orca ? 4.1f : 7.3f;
        if (boss) rate *= .62f;
        settings.SetVector("_Stroke",new Vector4(phase+Time.time*rate,source.flipY?-1:1,(int)species,length));
        settings.SetVector("_Bite",BitePose);
        settings.SetColor("_Tint",source.color);
        body.SetPropertyBlock(settings);
    }

    private void LateUpdate()
    {
        if (!body) return;
        body.enabled = source.enabled;
        Vector2 position = transform.position;
        Vector2 delta = position-last;
        last = position;
        if (!body.isVisible || !body.enabled) return;
        Pose();
        float moved = delta.magnitude;
        if (Time.deltaTime <= 0 || moved < .0001f || moved > 1 || BitePose.w > .5f) return;
        Vector2 forward = delta/moved;
        Vector2 side = Vector2.Perpendicular(forward);
        float spacing = Mathf.Clamp(length*.027f,.051f,.095f);
        // A small school should leave short ripples, even at full chase speed.
        float wakeScale = Mathf.Clamp01(length/4);
        float diameter = Mathf.Sqrt(length)*Mathf.Lerp(.48f,1,wakeScale);
        float lifetime = Mathf.Lerp(.32f,1,wakeScale);
        distance += moved;
        while (distance >= spacing)
        {
            distance -= spacing;
            for (int j=0;j<3;j++)
            {
                float sign = j-1;
                float along = j==1 ? -.46f : noise.NextFloat(-.33f,.34f);
                float beam = species == Species.Piranha ? .18f : .087f;
                float lateral = sign*beam + noise.NextFloat(-.047f,.047f);
                bubbles.Emit(new ParticleSystem.EmitParams {
                    position = position + forward*(length*along-distance) + side*length*lateral,
                    velocity = side*(sign*noise.NextFloat(.05f,.33f)) - forward*.18f,
                    startSize = diameter*noise.NextFloat(.055f,.19f),
                    startLifetime = lifetime*noise.NextFloat(.35f,1.04f),
                    rotation = noise.NextFloat(0,360),
                    startColor = new Color(.71f,.94f,1,j==1?.74f:.43f)
                },1);
            }
        }
    }

    private static Mesh BuildBody()
    {
        const int n=48, rows=24;
        var vertices = new Vector3[(n+1)*(rows+1)];
        var uv = new Vector2[vertices.Length];
        var indices = new int[n*rows*6];
        int k=0;
        for (int y=0;y<=rows;y++)
        for (int x=0;x<=n;x++)
        {
            int i=y*(n+1)+x;
            uv[i]=new Vector2((float)x/n,(float)y/rows);
            vertices[i]=uv[i]-Vector2.one*.5f;
            if (x==n || y==rows) continue;
            indices[k++]=i; indices[k++]=i+n+1; indices[k++]=i+1;
            indices[k++]=i+1; indices[k++]=i+n+1; indices[k++]=i+n+2;
        }
        var mesh = new Mesh { name="Predator Body", vertices=vertices, uv=uv, triangles=indices };
        mesh.bounds = new Bounds(Vector3.zero,new Vector3(1.2f,1,1));
        return mesh;
    }

    internal EnemyImpact recoil;
    private Vector2 impact, direction;
    private int hitFrame = -1;

    internal void RecordHit(Vector2 point, Vector2 velocity)
    {
        recoil.Begin(velocity, boss);
        if (body)
        {
            settings.SetFloat(EnemyImpact.HitUntil, Time.timeSinceLevelLoad + EnemyImpact.FlashDuration);
            body.SetPropertyBlock(settings);
        }
        impact = point;
        direction = velocity.normalized;
        hitFrame = Time.frameCount;
    }

    internal bool Sink()
    {
        if (!body || !isActiveAndEnabled) return false;
        Pose();
        bool struck = hitFrame == Time.frameCount;
        Vector2 hit = struck ? impact : (Vector2)transform.position;
        Vector2 incoming = struck ? direction : -(Vector2)transform.right;
        body.transform.SetParent(null,true);
        body.gameObject.AddComponent<PredatorDeath>().Begin(settings,hit,incoming,species);
        // Transfer the shared mesh reference to the detached renderer.
        settings = null;
        body = null;
        enabled = false;
        return true;
    }

    private void OnDisable()
    {
        if (!body) return;
        source.forceRenderingOff = false;
        if (gameObject.activeInHierarchy && oldFoam) oldFoam.SetActive(true);
        body.gameObject.SetActive(false);
        bubbles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDestroy()
    {
        if (settings != null) ReleaseVisual();
    }

    internal static void ReleaseVisual()
    {
        if (--users != 0) return;
        Destroy(grid);
        Destroy(skin);
        Destroy(foam);
        grid = null;
    }
}
