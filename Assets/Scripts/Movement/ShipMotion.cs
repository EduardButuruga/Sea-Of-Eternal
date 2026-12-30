using UnityEngine;

// Run before contact foam samples the visible waterline.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ShipMotion : MonoBehaviour
{
    [SerializeField] private Shader sailShader;
    [SerializeField] private SpriteRenderer cannon;
    [SerializeField] private Texture2D fleetSheet;
    [SerializeField] private bool flagship;
    [SerializeField] private int livery;
    [SerializeField] private float fleetScale = 1;
    private float deckOffset;
    public string Facing { get; private set; }
    public bool IsEnemy => fleetSheet;
    internal bool IsFlagship => flagship;
    internal Vector2 FleetViewSize { get; private set; }
    public bool Visible => ship && ship.isVisible && ship.enabled;
    public float HullScale => fleetScale * Mathf.Abs(transform.lossyScale.x);
    public float Waterline => waterline;

    private SpriteRenderer source, visualCannon;
    public SpriteRenderer MountedCannon => visualCannon;
    private MeshRenderer ship;
    private Mesh grid;
    private Material canvas;
    internal EnemyImpact recoil;

    internal void RecordHit(Vector2 velocity)
    {
        recoil.Begin(velocity, flagship);
        if (canvas) canvas.SetFloat(EnemyImpact.HitUntil, Time.timeSinceLevelLoad + EnemyImpact.FlashDuration);
    }

    private Sprite current;
    private float heave, roll, liftVelocity, rollVelocity, pressure, gustVelocity;
    private float biteRoll, biteLift;

    public void BiteImpulse(Vector2 contact, float strength)
    {
        float side = Mathf.Clamp(contact.x-transform.position.x,-1,1);
        biteRoll = Mathf.Clamp(biteRoll-side*strength*5,-6,6);
        biteLift = Mathf.Min(.13f,biteLift+.1f*strength);
    }
    private bool cannonHidden;
    private float waterline;
    private Transform rig;

    public static float WavePhase(Vector2 p, float t) =>
        .62f*p.x + 1.19f*p.y - 1.65f*t + .54f*Mathf.Sin(.83f*p.x - .47f*p.y + .46f*t);

    public Vector2 ContactPoint(Vector2 local) =>
        rig && isActiveAndEnabled ? rig.TransformPoint(local) : transform.TransformPoint(local);

    private void Awake()
    {
        source = GetComponent<SpriteRenderer>();
        if (!sailShader || !sailShader.isSupported) return;

        rig = new GameObject("Visual Rig").transform;
        rig.SetParent(transform, false);
        rig.gameObject.layer = gameObject.layer;
        rig.localScale = Vector3.one * fleetScale;
        ship = rig.gameObject.AddComponent<MeshRenderer>();
        grid = CreateGrid();
        rig.gameObject.AddComponent<MeshFilter>().sharedMesh = grid;
        canvas = new Material(sailShader);
        canvas.SetFloat("_Fleet", fleetSheet ? (flagship ? 2 : 1) : 0);
        canvas.SetFloat("_Livery", livery);
        ship.sharedMaterial = canvas;
        ship.sortingLayerID = source.sortingLayerID;
        ship.sortingOrder = source.sortingOrder;
        ship.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!cannon) return;
        visualCannon = new GameObject("Mounted Cannon").AddComponent<SpriteRenderer>();
        visualCannon.transform.SetParent(rig, false);
        visualCannon.gameObject.layer = cannon.gameObject.layer;
        visualCannon.sharedMaterial = cannon.sharedMaterial;
        visualCannon.sortingLayerID = cannon.sortingLayerID;
        visualCannon.sortingOrder = cannon.sortingOrder;
    }

    private void OnEnable()
    {
        if (!rig) return;
        rig.gameObject.SetActive(true);
        source.forceRenderingOff = true;
        if (cannon)
        {
            cannonHidden = cannon.forceRenderingOff;
            cannon.forceRenderingOff = true;
        }
    }

    private void LateUpdate()
    {
        if (!rig) return;
        ship.enabled = source.enabled && source.sprite;
        if (source.sprite && source.sprite != current) SetView(source.sprite);
        Color tint = source.color;
        if (fleetSheet)
        {
            float brightness = livery == 2 && tint.g > .2f ? 1.45f : 1;
            tint = new Color(brightness, brightness, brightness, tint.a);
        }
        canvas.SetColor("_Tint", tint);

        float t = Time.time;
        Vector2 center = (Vector2)transform.position + Vector2.down * ((waterline-deckOffset)*HullScale);
        float phase = WavePhase(center, t);
        float cross = .96f*center.x - 2.1f*center.y + 2.22f*t;
        float height = .065f*Mathf.Sin(phase) + .023f*Mathf.Sin(cross);
        float slope = 1.86f*Mathf.Cos(phase) + .65f*Mathf.Cos(cross);
        float swell = Mathf.Lerp(.25f, 1f, SeaAtmosphere.Swell);
        heave = Mathf.SmoothDamp(heave, height*swell, ref liftVelocity, .28f);
        roll = Mathf.SmoothDamp(roll, slope*swell, ref rollVelocity, .4f);
        float decay = Mathf.Exp(-8*Time.deltaTime);
        biteRoll *= decay;
        biteLift *= decay;
        Quaternion rotation = Quaternion.Euler(0, 0, roll + biteRoll);
        Vector3 pivot = Vector3.down * (waterline*fleetScale);
        rig.localRotation = rotation;
        rig.localPosition = pivot - rotation*pivot + Vector3.up*(heave + deckOffset*fleetScale - biteLift);

        float gust = .62f*Mathf.Sin(t*2.35f) + .38f*Mathf.Sin(t*3.71f + center.y*.18f);
        pressure = Mathf.SmoothDamp(pressure, gust*SeaAtmosphere.Wind, ref gustVelocity, .19f);
        canvas.SetFloat("_Pressure", pressure);
        canvas.SetFloat("_Swell", SeaAtmosphere.Swell);
        if (!cannon) return;
        visualCannon.enabled = ship.enabled && !cannonHidden && cannon.enabled && cannon.gameObject.activeInHierarchy;
        visualCannon.sprite = cannon.sprite;
        visualCannon.color = cannon.color;
        visualCannon.flipX = cannon.flipX;
        // Keep the wheels below the barrel on either broadside.
        visualCannon.flipY = cannon.flipY ^ (cannon.transform.right.x < 0);
        visualCannon.transform.SetLocalPositionAndRotation(cannon.transform.localPosition, cannon.transform.localRotation);
        visualCannon.transform.localScale = cannon.transform.localScale;
    }

    private void SetView(Sprite sprite)
    {
        current = sprite;
        Facing = sprite.name switch
        {
            "DOWN_0" => "Up Left", "DOWN_1" => "UP", "DOWN_2" => "Up Right",
            "DOWN_3" => "Left", "DOWN_4" => "Right", "DOWN_5" => "Down Right",
            "DOWN_6" or "DOWN" => "Down", "DOWN_7" => "Down Left",
            _ => sprite.name
        };
        // Lamp pairs are measured from the top left of each right-facing sprite.
        Vector4 lamps = Facing switch
        {
            "UP" => new(.32f,.83f,.68f,.83f),
            "Down" => new(.28f,.73f,.72f,.73f),
            "Up Left" or "Up Right" => flagship ? new(.12f,.67f,.28f,.74f) : new(.08f,.8f,.26f,.82f),
            "Down Left" or "Down Right" => flagship ? new(.09f,.48f,.19f,.6f) : new(.08f,.56f,.17f,.63f),
            _ => flagship ? new(.09f,.68f,.68f,.77f) : new(.09f,.79f,.65f,.85f)
        };
        canvas.SetVector("_LampsUV", lamps);
        if (fleetSheet)
        {
            SetFleetView();
            return;
        }
        canvas.mainTexture = sprite.texture;
        canvas.SetVector("_Size", sprite.bounds.size);
        string view = sprite.name;
        // Yard endpoints and sail foot heights in normalized top-down sprite coordinates.
        bool mirrored = view.EndsWith("Left", System.StringComparison.Ordinal);
        canvas.SetFloat("_Mirror", mirrored ? -1 : 1);
        (Vector4 yard, Vector2 foot, float line) = view switch
        {
            "UP" => (new Vector4(.03f,.20f,.97f,.20f), new Vector2(.53f,.53f), .55f),
            "Down" => (new Vector4(.04f,.18f,.96f,.18f), new Vector2(.52f,.52f), .82f),
            "Up Left" or "Up Right" => (new Vector4(.27f,.26f,.79f,.14f), new Vector2(.65f,.43f), .59f),
            "Down Left" or "Down Right" => (new Vector4(.21f,.14f,.73f,.27f), new Vector2(.45f,.69f), .69f),
            _ => (new Vector4(.26f,.20f,.71f,.30f), new Vector2(.69f,.74f), .98f)
        };
        waterline = line;
        canvas.SetVector("_Yard", yard);
        canvas.SetVector("_Foot", new Vector4(foot.x,foot.y,0,0));
    }

    // Pixel rectangles are measured from the top left. Reflections share the same rigging.
    private void SetFleetView()
    {
        canvas.mainTexture = fleetSheet;
        bool left = Facing.EndsWith("Left", System.StringComparison.Ordinal);
        canvas.SetFloat("_Mirror", left ? -1 : 1);
        Vector4 rect, yard;
        Vector2 foot, size;
        deckOffset = 0;
        switch (Facing)
        {
            case "UP":
                rect = flagship ? new(1152,5,245,474) : new(1150,5,287,498);
                yard = flagship ? new(.04f,.36f,.96f,.36f) : new(.03f,.16f,.97f,.16f);
                foot = new(.55f,.55f);
                size = new(1.34f,2.52f);
                waterline = .55f;
                break;
            case "Down":
                rect = flagship ? new(630,478,235,522) : new(620,516,301,499);
                yard = flagship ? new(.04f,.31f,.96f,.31f) : new(.03f,.2f,.97f,.2f);
                foot = new(.59f,.59f);
                size = new(1.42f,2.93f);
                waterline = .82f;
                break;
            case "Up Left":
            case "Up Right":
                rect = flagship ? new(588,5,416,471) : new(592,5,404,477);
                yard = flagship ? new(.37f,.33f,.76f,.2f) : new(.29f,.29f,.74f,.11f);
                foot = new(.61f,.44f);
                size = new(2.26f,2.55f);
                waterline = .59f;
                break;
            case "Down Left":
            case "Down Right":
                rect = flagship ? new(40,478,456,497) : new(65,516,391,485);
                yard = flagship ? new(.25f,.28f,.71f,.41f) : new(.23f,.15f,.78f,.26f);
                foot = flagship ? new(.64f,.69f) : new(.59f,.62f);
                size = new(2.32f,2.36f);
                waterline = .69f;
                break;
            default:
                rect = flagship ? new(9,4,544,416) : new(23,5,495,439);
                yard = flagship ? new(.34f,.31f,.7f,.35f) : new(.26f,.23f,.68f,.26f);
                foot = new(.7f,.7f);
                size = new(3.05f,2.47f);
                waterline = .98f;
                if (flagship) deckOffset = .46f;
                break;
        }
        canvas.SetVector("_Region", new Vector4(rect.x, fleetSheet.height-rect.y-rect.w, rect.z, rect.w));
        FleetViewSize = size;
        canvas.SetVector("_Size",new Vector4(size.x,size.y,0,0));
        canvas.SetVector("_Yard",yard);
        canvas.SetVector("_Foot",new Vector4(foot.x,foot.y,0,0));
    }

    private static Mesh CreateGrid()
    {
        const int n = 48;
        var vertices = new Vector3[(n+1)*(n+1)];
        var uv = new Vector2[vertices.Length];
        var indices = new int[n*n*6];
        int k = 0;
        for (int y = 0; y <= n; y++)
        for (int x = 0; x <= n; x++)
        {
            int i = y*(n+1)+x;
            uv[i] = new Vector2(x/(float)n, y/(float)n);
            vertices[i] = uv[i] - Vector2.one*.5f;
            if (x == n || y == n) continue;
            indices[k++] = i; indices[k++] = i+n+1; indices[k++] = i+1;
            indices[k++] = i+1; indices[k++] = i+n+1; indices[k++] = i+n+2;
        }
        var mesh = new Mesh { name = "Sail Grid", vertices = vertices, uv = uv, triangles = indices };
        // Include the lantern trails below the lowest deck, even when the hull leaves the view.
        mesh.bounds = new Bounds(Vector3.down, new Vector3(4.6f,5.6f,1));
        return mesh;
    }

    public Shipwreck SinkPlayer(Vector2 velocity)
    {
        if (IsEnemy || !rig || !current || !rig.gameObject.activeSelf) return null;

        // The player survives respawn. Give the wreck its own disposable mesh and material.
        Transform copy = Instantiate(rig, rig.position, rig.rotation);
        copy.localScale = rig.lossyScale;
        var mesh = Instantiate(grid);
        // Keep the live shader uniforms (sail geometry, tint and pressure) on the wreck.
        var material = canvas;
        canvas = new Material(sailShader);
        ship.sharedMaterial = canvas;
        SetView(current);
        copy.GetComponent<MeshFilter>().sharedMesh = mesh;
        var hull = copy.GetComponent<MeshRenderer>();
        hull.sharedMaterial = material;
        // Use the same sorting layer as the wreck's fire and spray.
        hull.sortingLayerID = 0;
        foreach (var gun in copy.GetComponentsInChildren<SpriteRenderer>())
            gun.sortingLayerID = hull.sortingLayerID;
        var wreck = copy.gameObject.AddComponent<Shipwreck>();
        wreck.Begin(material, mesh, waterline, false, velocity, player: true);
        rig.gameObject.SetActive(false);
        return wreck;
    }

    public void RestorePlayer()
    {
        if (rig && !IsEnemy) rig.gameObject.SetActive(true);
    }

    public bool Sink()
    {
        if (!IsEnemy || !rig || !current) return false;
        // Transfer the existing mesh and material. The wreck has no AI, loot or colliders.
        rig.SetParent(null, true);
        Vector2 drift = TryGetComponent(out WaterContact water) ? water.Velocity : Vector2.zero;
        rig.gameObject.AddComponent<Shipwreck>().Begin(canvas, grid, waterline, flagship, drift);
        rig = null;
        ship = null;
        canvas = null;
        grid = null;
        return true;
    }

    private void OnDisable()
    {
        if (!rig) return;
        rig.gameObject.SetActive(false);
        if (source) source.forceRenderingOff = false;
        if (cannon) cannon.forceRenderingOff = cannonHidden;
    }

    private void OnDestroy()
    {
        if (rig) Destroy(rig.gameObject);
        Destroy(canvas);
        Destroy(grid);
    }
}
