using System.Collections.Generic;
using UnityEngine;

// All rectangles are in normalized texture space, measured from the lower left.
// The source sprites are standalone Point textures, never atlas entries.
internal sealed class HarborDetails
{
    private readonly List<Sprite> cuts = new();
    private readonly List<GameObject> parts = new();
    private readonly List<SpriteRenderer> masked = new();
    private readonly Sprite quad;
    private readonly Material facade;

    public HarborDetails(Sprite quad, Material facade)
    {
        this.quad = quad;
        this.facade = facade;
    }

    public void Dress(SpriteRenderer building)
    {
        CastShadow(building);
        switch (building.sprite.name)
        {
            case "Stats":
                Cloth(building, "Pennant", new(.516f, .86f, .29f, .14f), .18f);
                Smoke(building, .81f, .89f);
                break;
            case "CasaButoi":
                Cloth(building, "Shop awning", new(.0625f, .25f, .32f, .125f), -.13f);
                Smoke(building, .78f, .97f);
                break;
            case "CasaDubluTunuri":
                Cloth(building, "Gunport curtains", new(.1875f, .25f, .625f, .125f), -.11f);
                Smoke(building, .70f, .95f);
                Smoke(building, .844f, .97f);
                break;
            case "CasaHarpon":
                Smoke(building, .78f, .94f);
                break;
            case "CasaTun":
                Smoke(building, .79f, .94f);
                break;
        }
    }

    public void DressWaterfront(SpriteRenderer shore)
    {
        // Keep the stairs and gangway still between the two independent buildings.
        var market = Slice(shore, "Fish market", new(0, 0, 1, .38f), 0);
        var gangway = Slice(shore, "Gangway", new(0, .38f, 1, .14f), 0);
        var cottage = Slice(shore, "Lighthouse cottage", new(0, .52f, 1, .48f), 0);
        shore.enabled = false;
        CastShadow(cottage);
        CastShadow(market);
        Cloth(market, "Market awning", new(.29f, .16f, .44f, .059f), -.135f);
        var props = new MaterialPropertyBlock();
        foreach (var section in new[] { cottage, gangway, market })
        {
            section.GetPropertyBlock(props);
            props.SetFloat("_Waterfront", 1);
            section.SetPropertyBlock(props);
        }
        Smoke(cottage, .49f, .90f);
    }

    private void CastShadow(SpriteRenderer owner)
    {
        // Project from the base of each sprite, following its owner's unlock state.
        var shadow = Part(owner, "Building shadow", owner.sprite, -1);
        var props = new MaterialPropertyBlock();
        props.SetFloat("_ShadowHeight", owner.sprite.bounds.extents.y);
        shadow.SetPropertyBlock(props);
    }

    private SpriteRenderer Part(SpriteRenderer owner, string label, Sprite sprite, int offset)
    {
        var item = new GameObject(label);
        parts.Add(item);
        item.transform.SetParent(owner.transform, false);
        var renderer = item.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = facade;
        renderer.sortingLayerID = owner.sortingLayerID;
        renderer.sortingOrder = owner.sortingOrder + offset;
        return renderer;
    }

    private SpriteRenderer Slice(SpriteRenderer owner, string label, Rect region, int offset)
    {
        var source = owner.sprite;
        var texture = source.texture;
        Vector2 size = new(texture.width, texture.height);
        Vector2Int low = Vector2Int.RoundToInt(region.min * size);
        Vector2Int high = Vector2Int.RoundToInt(region.max * size);
        var rect = new Rect(low, high - low);
        var sprite = Sprite.Create(texture, rect, Vector2.one * .5f, source.pixelsPerUnit,
            0, SpriteMeshType.FullRect);
        cuts.Add(sprite);
        var cut = Part(owner, label, sprite, offset);
        cut.transform.localPosition = (rect.center - source.rect.center) / source.pixelsPerUnit;
        return cut;
    }

    private void Cloth(SpriteRenderer owner, string label, Rect area, float wind)
    {
        var cloth = Slice(owner, label, area, 1);
        var rect = cloth.sprite.rect;
        var tex = cloth.sprite.texture;
        var props = new MaterialPropertyBlock();
        props.SetVector("_Panel", new(rect.x / tex.width, rect.y / tex.height,
            rect.width / tex.width, rect.height / tex.height));
        owner.SetPropertyBlock(props);
        masked.Add(owner);
        props.SetFloat("_Wind", wind);
        cloth.SetPropertyBlock(props);
    }

    private void Smoke(SpriteRenderer owner, float x, float y)
    {
        var plume = Part(owner, "Chimney smoke", quad, 1);
        var sprite = owner.sprite;
        Vector2 source = new(sprite.texture.width * x, sprite.texture.height * y);
        plume.transform.localPosition = (source - sprite.rect.center) / sprite.pixelsPerUnit
            + new Vector2(.17f, .5f);
        var props = new MaterialPropertyBlock();
        props.SetFloat("_Smoke", 1 + Mathf.Repeat(plume.transform.position.x * 2.71f, 1));
        plume.SetPropertyBlock(props);
    }

    public void Clear()
    {
        foreach (var owner in masked)
            if (owner) owner.SetPropertyBlock(null);
        foreach (var part in parts)
            if (part)
            {
                part.transform.SetParent(null);
                Object.Destroy(part);
            }
        foreach (var sprite in cuts) Object.Destroy(sprite);
    }
}
