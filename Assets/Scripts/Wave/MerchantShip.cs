using UnityEngine;

// A passing ship has no collider and is never part of the wave's enemy list.
public sealed class MerchantShip : MonoBehaviour
{
    public enum Role { Merchant, Supplies, Hunters }
    private Role role;
    private Sprite sprite;
    private Transform reflection;
    public Texture2D Art => sprite.texture;

    public void Initialize(SpriteRenderer player, Role visitor)
    {
        role = visitor;
        var art = Resources.Load<Texture2D>(role switch
        {
            Role.Hunters => "Merchant/Hunters",
            Role.Supplies => "Merchant/Sloop",
            _ => "Merchant/Galleon"
        });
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
        mirror.flipX = hull.flipX;
        mirror.flipY = true;
        mirror.color = new Color(.36f, .64f, .74f, .27f);
    }

    public static Vector2 ViewportPosition(Role role, WavePreparation timer) =>
        ViewportPosition(role, timer, out _, out _);

    private static Vector2 ViewportPosition(Role role, WavePreparation timer, out float motion, out float exit)
    {
        bool hunters = role == Role.Hunters;
        bool supplies = role == Role.Supplies;
        motion = (timer.Elapsed + timer.Departure) * 2.4f + (int)role * 1.5f;
        float arrival = Mathf.SmoothStep(0, 1, timer.Elapsed / WavePreparation.SailingTime);
        exit = Mathf.SmoothStep(0, 1, timer.Departure / WavePreparation.SailingTime);
        // The hunters lead the convoy and pass above the player on their way to the left berth.
        float x = hunters ? Mathf.Lerp(1.13f, .234f, arrival) : Mathf.Lerp(1.32f, .766f, arrival);
        x -= .16f * exit;
        float y = (supplies ? .19f - .51f * exit : .5f + .61f * exit) + .009f * Mathf.Sin(motion);
        if (hunters) y += .18f * Mathf.Sin(arrival * Mathf.PI);
        return new Vector2(x, y);
    }

    public Vector2 Sail(Camera camera, WavePreparation timer)
    {
        var point = ViewportPosition(role, timer, out float motion, out float exit);
        transform.position = camera.ViewportToWorldPoint(new Vector3(point.x, point.y, -camera.transform.position.z));
        float tilt = (role == Role.Supplies ? 1f : -1f) * 12 * Mathf.Sin(exit * Mathf.PI);
        transform.rotation = Quaternion.Euler(0, 0, tilt + 1.8f * Mathf.Sin(motion + 1));
        reflection.localScale = new Vector3(.98f, .45f + .05f * Mathf.Sin(motion * 2), 1);
        return point;
    }

    private void OnDestroy()
    {
        if (sprite) Destroy(sprite);
    }
}
