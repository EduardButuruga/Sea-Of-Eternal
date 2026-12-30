using UnityEngine;

// A passing ship has no collider and is never part of the wave's enemy list.
public sealed class MerchantShip : MonoBehaviour
{
    private bool hunters;
    private Sprite sprite;
    private Transform reflection;
    public Texture2D Art => sprite.texture;

    public void Initialize(SpriteRenderer player, bool bountyHunters)
    {
        hunters = bountyHunters;
        var art = Resources.Load<Texture2D>(hunters ? "Merchant/Hunters" : "Merchant/Galleon");
        sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height),
            new Vector2(.5f, .04f), 30, 0, SpriteMeshType.FullRect);
        var hull = gameObject.AddComponent<SpriteRenderer>();
        hull.sprite = sprite;
        hull.flipX = !hunters;
        hull.sortingLayerID = player.sortingLayerID;
        hull.sortingOrder = player.sortingOrder - 1;

        var mirror = new GameObject("Reflection").AddComponent<SpriteRenderer>();
        reflection = mirror.transform;
        reflection.SetParent(transform, false);
        mirror.sprite = sprite;
        mirror.sortingLayerID = hull.sortingLayerID;
        mirror.sortingOrder = hull.sortingOrder - 1;
        mirror.flipX = hull.flipX;
        mirror.flipY = true;
        mirror.color = new Color(.36f, .64f, .74f, .27f);
    }

    public Vector2 Sail(Camera camera, WavePreparation timer)
    {
        float motion = (timer.Elapsed + timer.Departure) * 2.4f + (hunters ? 1f : 0f);
        float arrival = Mathf.SmoothStep(0, 1, timer.Elapsed / WavePreparation.SailingTime);
        float exit = Mathf.SmoothStep(0, 1, timer.Departure / WavePreparation.SailingTime);
        float x = Mathf.Lerp(1.13f, .766f, arrival) - .16f * exit;
        float y = .5f + .61f * exit + .009f * Mathf.Sin(motion);
        var point = new Vector3(hunters ? 1 - x : x, y, -camera.transform.position.z);
        transform.position = camera.ViewportToWorldPoint(point);
        float tilt = (hunters ? 1f : -1f) * 12 * Mathf.Sin(exit * Mathf.PI);
        transform.rotation = Quaternion.Euler(0, 0, tilt + 1.8f * Mathf.Sin(motion + 1));
        reflection.localScale = new Vector3(.98f, .45f + .05f * Mathf.Sin(motion * 2), 1);
        return point;
    }

    private void OnDestroy()
    {
        if (sprite) Destroy(sprite);
    }
}
