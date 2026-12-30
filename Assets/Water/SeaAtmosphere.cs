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
    private Material sand;
    private SpriteRenderer[] beaches;
    private Material[] beachMaterials;
    private RenderTexture coastMask;

    private Camera view;
    private Material original, water, mist;
    private readonly System.Random storm = new();
    private float nextStrike, thunderTime;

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
        ScheduleStrike(Time.time + 4f + 7f * (float)storm.NextDouble());
    }

    private void ScheduleStrike(float time)
    {
        nextStrike = time;
        thunderTime = time + .7f + .6f * (float)storm.NextDouble();
        if (mist) mist.SetFloat("_StrikeTime", time);
        if (water) water.SetFloat("_StrikeTime", time);
    }

    private void Update()
    {
        if (!mist || Time.timeScale == 0 || Time.time < thunderTime) return;

        VoyageSounds.Current?.Thunder();
        ScheduleStrike(nextStrike + 11f + 14f * (float)storm.NextDouble());
    }

    private void BakeCoast()
    {
        // The beach is static. Its mip levels give progressively wider bands of surf.
        Bounds bounds = sea.bounds;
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
            foreach (var beach in coast.GetComponentsInChildren<SpriteRenderer>())
                if (beach.enabled && beach.sprite)
                    commands.DrawRenderer(beach, mask);
            commands.GenerateMips(coastMask);
            Graphics.ExecuteCommandBuffer(commands);
        }
        Destroy(mask);
        water.SetVector("_Map", map);
        water.SetTexture("_Coast", coastMask);
        if (!sandShader || !sandShader.isSupported) return;
        sand = new Material(sandShader);
        sand.SetVector("_Map", map);
        sand.SetTexture("_Coast", coastMask);
        beaches = coast.GetComponentsInChildren<SpriteRenderer>();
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
