using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class SeaAtmosphere : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sea;
    [SerializeField] private Shader waterShader;
    [SerializeField] private Shader mistShader;
    [SerializeField] private Transform coast;
    [SerializeField] private Shader maskShader;
    [SerializeField] private Shader sandShader;
    [SerializeField] private Texture2D shoreGarden;
    [SerializeField, Min(30f)] private float dayLength = 120f;
    private static readonly int VoyageSky = Shader.PropertyToID("_VoyageSky");
    private Material sand;
    private SpriteRenderer[] beaches;
    private Material[] beachMaterials;
    private RenderTexture coastMask;

    private Camera view;
    private Material original, water, mist;
    private readonly System.Random weatherRandom = new();
    private enum Sky { Clear, Breeze, Showers, Storm, Rain, Fog }
    // Rain, wind, swell and sunlight, in the same order as _Weather in SeaNoise.
    private static readonly Vector4[] conditions =
    {
        new(0, 0, .08f, 1),
        new(0, .56f, .43f, .68f),
        new(.38f, .68f, .57f, .28f),
        new(1, 1, 1, 0),
        new(.65f, .36f, .53f, .12f),
        new(0, .09f, .2f, .04f)
    };
    private static Vector4 current = conditions[0];
    public static float Rain => current.x;
    public static float Wind => current.y;
    public static float Swell => current.z;
    private Sky sky;
    private int direction;
    private Vector4 previous;
    private float changedAt, changeAt, thunderTime;
    private const float Transition = 6f;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        if (sea && waterShader && waterShader.isSupported)
        {
            original = sea.sharedMaterial;
            water = new Material(waterShader);
            sea.sharedMaterial = water;
            if (coast && maskShader && maskShader.isSupported) BakeCoast();
        }
        if (mistShader && mistShader.isSupported)
            mist = new Material(mistShader);
        current = conditions[0];
        BeginWeather(Sky.Clear);
        ApplyWeather();
    }

    private void BeginWeather(Sky next)
    {
        previous = current;
        sky = next;
        if (sky == Sky.Clear) direction = weatherRandom.Next(2) == 0 ? 1 : -1;
        changedAt = Time.time;
        changeAt = changedAt + 12f + 6f * (float)weatherRandom.NextDouble();
        float strike = sky == Sky.Storm
            ? changedAt + Transition + 3f * (float)weatherRandom.NextDouble()
            : -1f;
        thunderTime = sky == Sky.Storm
            ? strike + .7f + .6f * (float)weatherRandom.NextDouble()
            : float.PositiveInfinity;
        if (mist) mist.SetFloat("_StrikeTime", strike);
        if (water) water.SetFloat("_StrikeTime", strike);
    }

    private void ApplyWeather()
    {
        // A shared clock keeps ship lights, water and camera grading in phase.
        float angle = Mathf.Repeat(Time.timeSinceLevelLoad / dayLength, 1f) * 2f * Mathf.PI;
        float elevation = Mathf.Sin(angle);
        float east = Mathf.Cos(angle);
        float night = Mathf.SmoothStep(0, 1, (.13f - elevation) / .48f);
        float twilight = Mathf.SmoothStep(1, 0, Mathf.Abs(elevation) / .54f);
        Shader.SetGlobalVector(VoyageSky, new Vector4(night, twilight * Mathf.Max(0, east),
            twilight * Mathf.Max(0, -east), .18f - .16f * east));
        if (mist) mist.SetVector("_Weather", current);
        if (water) water.SetVector("_Weather", current);
        if (sand) sand.SetVector("_Weather", current);
        Shader.SetGlobalFloat("_BeachWind", current.y);
    }

    private void Update()
    {
        if (Time.timeScale == 0) return;
        if (Time.time >= changeAt)
            BeginWeather((Sky)(((int)sky + direction + conditions.Length) % conditions.Length));
        float blend = Mathf.SmoothStep(0, 1, (Time.time - changedAt) / Transition);
        current = Vector4.Lerp(previous, conditions[(int)sky], blend);
        ApplyWeather();
        if (Time.time >= thunderTime)
        {
            if (mist) VoyageSounds.Current?.Thunder();
            thunderTime = float.PositiveInfinity;
        }
    }

    private void BakeCoast()
    {
        // The beach is static. Its mip levels give progressively wider bands of surf.
        Bounds bounds = sea.bounds;
        // Include dry land so clamped samples cannot repeat the surf inland.
        beaches = coast.GetComponentsInChildren<SpriteRenderer>();
        foreach (var beach in beaches)
            if (beach.enabled && beach.sprite)
                bounds.Encapsulate(beach.bounds);

        Vector4 map = new Vector4(bounds.min.x, bounds.min.y, 1 / bounds.size.x, 1 / bounds.size.y);
        coastMask = new RenderTexture(2048, 1024, 0, RenderTextureFormat.R8)
        {
            useMipMap = true, autoGenerateMips = false,
            filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
        };
        coastMask.Create();
        var mask = new Material(maskShader);
        mask.SetVector("_Map", map);
        using (var commands = new UnityEngine.Rendering.CommandBuffer())
        {
            commands.SetRenderTarget(coastMask);
            commands.ClearRenderTarget(false, true, Color.clear);
            foreach (var beach in beaches)
                if (beach.enabled && beach.sprite)
                    commands.DrawRenderer(beach, mask);
            commands.GenerateMips(coastMask);
            Graphics.ExecuteCommandBuffer(commands);
        }
        Destroy(mask);
        Shader.SetGlobalVector("_SeaCoastMap", map);
        Shader.SetGlobalTexture("_SeaCoastMask", coastMask);
        water.SetVector("_Map", map);
        water.SetTexture("_Coast", coastMask);
        if (!sandShader || !sandShader.isSupported) return;
        sand = new Material(sandShader);
        sand.SetVector("_Map", map);
        Shader.SetGlobalTexture("_ShoreGarden", shoreGarden);
        Shader.SetGlobalFloat("_GardenActive", shoreGarden ? 1f : 0f);
        sand.SetTexture("_Coast", coastMask);
        beachMaterials = new Material[beaches.Length];
        for (int i = 0; i < beaches.Length; i++)
        {
            beachMaterials[i] = beaches[i].sharedMaterial;
            beaches[i].sharedMaterial = sand;
        }
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!mist)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Vector3 center = view.transform.position;
        float height = 2f * view.orthographicSize;
        mist.SetVector("_View", new Vector4(center.x, center.y, height * view.aspect, height));
        Graphics.Blit(source, destination, mist);
    }

    private void OnDisable()
    {
        Shader.SetGlobalVector(VoyageSky, Vector4.zero);
        Shader.SetGlobalTexture("_SeaCoastMask", null);
        Shader.SetGlobalTexture("_ShoreGarden", null);
        Shader.SetGlobalFloat("_GardenActive", 0);
        Shader.SetGlobalFloat("_BeachWind", 0);
        current = conditions[0];
        if (sea && water && sea.sharedMaterial == water)
            sea.sharedMaterial = original;
        if (sand)
        {
            for (int i = 0; i < beaches.Length; i++)
                if (beaches[i] && beaches[i].sharedMaterial == sand)
                    beaches[i].sharedMaterial = beachMaterials[i];
            Destroy(sand);
        }
        Destroy(water);
        Destroy(coastMask);
        Destroy(mist);
    }
}
