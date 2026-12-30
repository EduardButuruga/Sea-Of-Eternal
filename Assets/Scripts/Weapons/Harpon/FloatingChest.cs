using UnityEngine;

// Separate from TreasureController, which also handles loose gold on the harpoon.
public sealed class FloatingChest : MonoBehaviour
{
    public VoyageChest Reward { get; private set; }
    private Sprite sprite;
    private Material waterline;
    private Vector3 anchor;
    private float age;
    private Transform hook;
    public bool Hooked => hook;
    public bool Targeted { get; set; }

    public static FloatingChest Spawn(VoyageChest reward, Transform ship, float reach)
    {
        var velocity = ship.GetComponent<Rigidbody2D>().linearVelocity;
        Vector2 forward = velocity.sqrMagnitude > .01f ? velocity.normalized : Vector2.right;
        float distance = Mathf.Min(reach * .8f, 8f);
        var obstacles = LayerMask.GetMask("Obstacle");
        for (int i = 0; i < 8; i++)
        {
            float angle = (i % 2 == 0 ? 1 : -1) * (22.5f + 45 * (i / 2));
            Vector3 point = ship.position + Quaternion.Euler(0, 0, angle) * (Vector3)(forward * distance);
            if (Physics2D.OverlapCircle(point, 1.3f, obstacles)) continue;
            var chest = new GameObject(reward.Name + " floating chest").AddComponent<FloatingChest>();
            chest.Initialize(reward, point, ship.GetComponent<SpriteRenderer>());
            return chest;
        }
        return null;
    }

    private void Initialize(VoyageChest reward, Vector3 point, SpriteRenderer ship)
    {
        Reward = reward;
        anchor = transform.position = point;
        var atlas = Resources.Load<Texture2D>("Merchant/Chests");
        int width = atlas.width / 4;
        sprite = Sprite.Create(atlas, new Rect(reward.Icon * width, 0, width, atlas.height),
            new Vector2(.5f, .5f), 27f, 0, SpriteMeshType.FullRect);
        var chest = gameObject.AddComponent<SpriteRenderer>();
        chest.sprite = sprite;
        chest.sortingLayerID = ship.sortingLayerID;
        chest.sortingOrder = ship.sortingOrder + 1;
        waterline = new Material(Resources.Load<Shader>("Merchant/Waterline"));
        chest.sharedMaterial = waterline;
        transform.localScale = Vector3.zero;
    }

    public void Follow(Transform tip) => hook = tip;

    private void LateUpdate()
    {
        age += Time.deltaTime;
        float bob = Mathf.Sin(age * 3);
        transform.position = hook ? hook.position : anchor + Vector3.up * (.06f * bob);
        transform.rotation = Quaternion.Euler(0, 0, 4 * Mathf.Sin(age * 2.4f));
        transform.localScale = Vector3.one * Mathf.SmoothStep(0, 1, age / .35f);
    }

    private void OnDestroy()
    {
        if (sprite) Destroy(sprite);
        if (waterline) Destroy(waterline);
    }
}
