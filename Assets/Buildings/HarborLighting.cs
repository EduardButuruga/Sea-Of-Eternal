using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class HarborLighting : MonoBehaviour
{
    [SerializeField] private Transform workshops;
    [SerializeField] private Sprite lantern;
    [SerializeField] private Shader harborShader;
    [SerializeField] private Shader lightShader;

    // Mooring post bases in the pier sprite's local space, also used by Harbor.shader.
    private static readonly Vector2[] posts =
    {
        new(-6f, 1.53f), new(-1.25f, 1.53f), new(-3.91f, -1.03f),
        new(-3.38f, -3.81f), new(.56f, -3.81f), new(2.47f, -1.03f)
    };

    private Material deck, facade, glow, reflection;
    private Sprite quad;
    private GameObject fixtures;
    private SpriteRenderer pier;
    private SpriteRenderer[] buildings;
    private Material originalDeck;
    private Material[] originals;

    private void OnEnable()
    {
        if (!lantern || !workshops || !harborShader || !lightShader ||
            !harborShader.isSupported || !lightShader.isSupported) return;

        pier = GetComponent<SpriteRenderer>();
        // The pier is a static, unrotated sprite. Its alpha cuts out ship reflections.
        Bounds bounds = pier.bounds;
        Shader.SetGlobalTexture("_PierMask", pier.sprite.texture);
        Shader.SetGlobalVector("_PierMap", new Vector4(bounds.min.x, bounds.min.y,
            1f / bounds.size.x, 1f / bounds.size.y));
        originalDeck = pier.sharedMaterial;
        deck = new Material(harborShader);
        facade = new Material(harborShader);
        facade.SetFloat("_Facade", 1);
        buildings = workshops.GetComponentsInChildren<SpriteRenderer>(true);
        originals = new Material[buildings.Length];
        for (int i = 0; i < buildings.Length; i++)
        {
            originals[i] = buildings[i].sharedMaterial;
            buildings[i].sharedMaterial = facade;
        }

        glow = new Material(lightShader);
        reflection = new Material(lightShader);
        reflection.SetFloat("_Reflection", 1);
        var white = Texture2D.whiteTexture;
        quad = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
            Vector2.one * .5f, white.width, 0, SpriteMeshType.FullRect);
        fixtures = new GameObject("Pier Lights");
        fixtures.transform.SetParent(transform, false);

        var lights = new Vector4[posts.Length];
        for (int i = 0; i < posts.Length; i++)
        {
            Vector2 point = posts[i];
            lights[i] = transform.TransformPoint(point);
            AddSprite("Lantern", lantern, facade, point + Vector2.up * .45f, Vector2.one, 21);
            AddSprite("Glow", quad, glow, point + Vector2.up * .63f, Vector2.one * 2.25f, 22);
            // Render behind the dock so the deck occludes the reflection.
            AddSprite("Reflection", quad, reflection, point - Vector2.up * 1.5f,
                new Vector2(1.75f, 3), -1);
        }
        deck.SetVectorArray("_Lamps", lights);
        pier.sharedMaterial = deck;
    }

    private void AddSprite(string label, Sprite sprite, Material material,
        Vector2 position, Vector2 scale, int order)
    {
        var item = new GameObject(label);
        item.transform.SetParent(fixtures.transform, false);
        item.transform.localPosition = position;
        item.transform.localScale = new Vector3(scale.x, scale.y, 1);
        var renderer = item.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = pier.sortingLayerID;
        renderer.sortingOrder = order;
    }

    private void OnDisable()
    {
        if (!deck) return;
        Shader.SetGlobalTexture("_PierMask", null);
        Shader.SetGlobalVector("_PierMap", Vector4.zero);
        if (pier && pier.sharedMaterial == deck) pier.sharedMaterial = originalDeck;
        for (int i = 0; i < buildings.Length; i++)
            if (buildings[i] && buildings[i].sharedMaterial == facade)
                buildings[i].sharedMaterial = originals[i];
        Destroy(fixtures);
        Destroy(quad);
        Destroy(deck);
        Destroy(facade);
        Destroy(glow);
        Destroy(reflection);
    }
}
