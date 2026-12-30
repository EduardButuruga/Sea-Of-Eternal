using UnityEngine;

// A passing ship has no collider and is never part of the wave's enemy list.
public sealed class MerchantShip : MonoBehaviour
{
    private Sprite sprite;
    private Transform reflection;
    public Texture2D Art => sprite.texture;

    public void Initialize(SpriteRenderer player)
    {
        var art = Resources.Load<Texture2D>("Merchant/Galleon");
        sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height),
            new Vector2(.5f, .04f), 30, 0, SpriteMeshType.FullRect);
        var hull = gameObject.AddComponent<SpriteRenderer>();
        hull.sprite = sprite;
        hull.flipX = true;
        hull.sortingLayerID = player.sortingLayerID;
        hull.sortingOrder = player.sortingOrder - 1;

        var mirror = new GameObject("Reflection").AddComponent<SpriteRenderer>();
        reflection = mirror.transform;
        reflection.SetParent(transform, false);
        mirror.sprite = sprite;
        mirror.sortingLayerID = hull.sortingLayerID;
        mirror.sortingOrder = hull.sortingOrder - 1;
        mirror.flipX = mirror.flipY = true;
        mirror.color = new Color(.36f, .64f, .74f, .27f);
    }

    public Vector2 Sail(Camera camera, float elapsed)
    {
        float motion = elapsed * 2.8f;
        float arrival = Mathf.SmoothStep(0, 1, elapsed / .85f);
        var point = new Vector3(Mathf.Lerp(1.11f, .766f, arrival),
            .50f + .009f * Mathf.Sin(motion), -camera.transform.position.z);
        transform.position = camera.ViewportToWorldPoint(point);
        transform.rotation = Quaternion.Euler(0, 0, 1.8f * Mathf.Sin(motion + 1));
        reflection.localScale = new Vector3(.98f, .45f + .05f * Mathf.Sin(motion * 2), 1);
        return point;
    }

    private void OnDestroy()
    {
        if (sprite) Destroy(sprite);
    }
}
