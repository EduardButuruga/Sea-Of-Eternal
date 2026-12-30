using UnityEngine;

// Run before contact foam samples the visible waterline.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ShipMotion : MonoBehaviour
{
    [SerializeField] private Shader sailShader;
    [SerializeField] private SpriteRenderer cannon;

    private SpriteRenderer source, visualCannon;
    public SpriteRenderer MountedCannon => visualCannon;
    private MeshRenderer ship;
    private Mesh grid;
    private Material canvas;
    private Sprite current;
    private float heave, roll, liftVelocity, rollVelocity, pressure, gustVelocity;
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
        ship = rig.gameObject.AddComponent<MeshRenderer>();
        grid = CreateGrid();
        rig.gameObject.AddComponent<MeshFilter>().sharedMesh = grid;
        canvas = new Material(sailShader);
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
        canvas.SetColor("_Tint", source.color);

        float t = Time.time;
        Vector2 center = (Vector2)transform.position + Vector2.down * waterline;
        float phase = WavePhase(center, t);
        float cross = .96f*center.x - 2.1f*center.y + 2.22f*t;
        float height = .065f*Mathf.Sin(phase) + .023f*Mathf.Sin(cross);
        float slope = 1.86f*Mathf.Cos(phase) + .65f*Mathf.Cos(cross);
        heave = Mathf.SmoothDamp(heave, height, ref liftVelocity, .28f);
        roll = Mathf.SmoothDamp(roll, slope, ref rollVelocity, .4f);
        Quaternion rotation = Quaternion.Euler(0, 0, roll);
        Vector3 pivot = Vector3.down * waterline;
        rig.localRotation = rotation;
        rig.localPosition = pivot - rotation*pivot + Vector3.up*heave;

        float gust = .62f*Mathf.Sin(t*2.35f) + .38f*Mathf.Sin(t*3.71f + center.y*.18f);
        pressure = Mathf.SmoothDamp(pressure, gust, ref gustVelocity, .19f);
        canvas.SetFloat("_Pressure", pressure);
        if (!cannon) return;
        visualCannon.enabled = !cannonHidden && cannon.enabled && cannon.gameObject.activeInHierarchy;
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
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(3.6f,3.6f,1));
        return mesh;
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
