using UnityEngine;

// A salvo may contain more rounds than visible barrels. Each barrel kicks only once.
internal sealed class EnemyBattery
{
    private readonly ShipMotion motion;
    private readonly BossCannon guns;
    private readonly SpriteRenderer hull;
    private readonly SpriteRenderer[] barrels;
    private readonly int count;
    private readonly float scale;
    private Vector2 port = Vector2.left;
    private float firedAt = float.NegativeInfinity;

    internal EnemyBattery(ShipMotion motion, BossCannon guns, Sprite sprite)
    {
        this.motion = motion;
        this.guns = guns;
        hull = motion.GetComponent<SpriteRenderer>();
        bool large = motion.HullScale > 2;
        count = large ? Mathf.Clamp(Mathf.Min(guns.leftCannon.numberOfBullets, guns.rightCannon.numberOfBullets),1,3) : 1;
        scale = large ? 1.55f : 1.08f;
        barrels = new SpriteRenderer[2 * count];
        for (int i = 0; i < barrels.Length; i++)
        {
            var gun = new GameObject(i < count ? "Port Cannon" : "Starboard Cannon").AddComponent<SpriteRenderer>();
            gun.transform.SetParent(motion.transform, false);
            gun.gameObject.layer = motion.gameObject.layer;
            gun.transform.localScale = Vector3.one * (scale / Mathf.Abs(motion.transform.lossyScale.x));
            gun.sprite = sprite;
            gun.sortingLayerID = hull.sortingLayerID;
            gun.sortingOrder = hull.sortingOrder + 1;
            barrels[i] = gun;
        }
    }

    private Vector2 Seat(int index, Vector2 aim)
    {
        // The hull is foreshortened across the deck when seen from the side.
        float line = motion.Waterline > 0 ? motion.Waterline : .65f;
        bool stern = motion.Facing == "UP";
        Vector2 center = Vector2.down * (stern && count > 1 ? .57f : line - .29f);
        float spacing = (index % count - (count - 1) * .5f) * .42f;
        Vector2 offset = aim * (count > 1 ? .43f : .34f) + Vector2.Perpendicular(aim) * spacing;
        offset.y *= stern ? .45f : .6f;
        return motion.ContactPoint(center + offset);
    }

    internal Vector3 Fire(CannonSettings side, int shot, Vector2 aim, out bool first)
    {
        bool left = side == guns.leftCannon;
        port = left ? aim : -aim;
        firedAt = Time.time;
        int index = shot * count / side.numberOfBullets;
        first = shot == 0 || (shot - 1) * count / side.numberOfBullets != index;
        return Seat(index, aim) + aim * (barrels[index].sprite.bounds.max.x * scale);
    }

    internal void MoveTo(Transform wreck)
    {
        foreach (var barrel in barrels) barrel.transform.SetParent(wreck, true);
    }

    internal void UpdateMounts()
    {
        float elapsed = Time.time - firedAt;
        if (elapsed > .12f)
        {
            var animator = guns.boatAnimator;
            Vector2 heading = new Vector2(animator.GetFloat("Horizontal"), animator.GetFloat("Vertical"));
            if (heading.sqrMagnitude > .00001f) port = Vector2.Perpendicular(heading.normalized);
        }
        float kick = elapsed < .42f ? CannonBlast.Recoil(elapsed) * scale : 0;
        for (int i = 0; i < barrels.Length; i++)
        {
            var barrel = barrels[i];
            barrel.enabled = hull.enabled && hull.sprite && motion.isActiveAndEnabled;
            barrel.color = new Color(1,1,1,hull.color.a);
            Vector2 aim = i < count ? port : -port;
            barrel.flipY = aim.x < 0;
            barrel.transform.SetPositionAndRotation(Seat(i, aim) - aim * kick,
                Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg));
        }
    }
}
