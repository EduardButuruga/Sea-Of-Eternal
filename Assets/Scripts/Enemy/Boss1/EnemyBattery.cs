using UnityEngine;

// Port centers in the original pixel grids, measured from the top left.
internal sealed class EnemyBattery
{
    private static readonly Vector2[] RaiderSide = { new(40,84), new(51,84), new(63,84), new(75,84), new(87,81) };
    private static readonly Vector2[] RaiderUp = { new(34,78), new(45,74), new(55,68), new(65,60) };
    private static readonly Vector2[] RaiderDown = { new(24,68), new(34,73), new(45,77), new(57,79) };
    private static readonly Vector2[] FlagSide = { new(36,99), new(48,100), new(60,101), new(72,101),
        new(84,101), new(96,100), new(108,99), new(120,98) };
    private static readonly Vector2[] FlagUp = { new(48,97), new(59,92), new(70,86), new(81,79), new(91,70) };
    private static readonly Vector2[] FlagDown = { new(35,85), new(45,90), new(56,94), new(67,98), new(79,100), new(90,102) };

    private readonly ShipMotion motion;

    internal EnemyBattery(ShipMotion motion) => this.motion = motion;

    // Spread fewer rounds across the row. Extra rounds share a flash at the same port.
    private static int Port(int shot, int rounds, int count) =>
        rounds == 1 ? count / 2 : Mathf.RoundToInt((float)shot * (count - 1) / (rounds - 1));

    internal Vector3 Fire(CannonSettings side, int shot, Vector2 aim, out bool first)
    {
        first = true;
        string view = motion.Facing;
        if (view == null || !motion.isActiveAndEnabled) return side.bulletSpawnPoint.position;

        bool large = motion.IsFlagship;
        int rounds = side.numberOfBullets;
        if (view == "UP" || view == "Down")
        {
            // From astern the ports are occluded by the transom.
            bool bow = view == "Down";
            int count = large ? (bow ? 2 : 3) : (bow ? 1 : 2);
            int slot = Port(shot, rounds, count);
            first = shot == 0 || slot != Port(shot - 1, rounds, count);
            float sign = Mathf.Sign(aim.x);
            if (sign > 0) slot = count - 1 - slot;
            if (!bow)
                return motion.ContactPoint(new Vector2(sign * (large ? .47f : .39f), -.36f - .14f * slot));
            return large
                ? Pixel(36 + sign * (19 - 6 * slot), 108 + 7 * slot, 72, 140)
                : Pixel(26 + sign * 10, 96, 53, 119);
        }

        bool mirror = view.EndsWith("Left", System.StringComparison.Ordinal);
        (Vector2[] row, int width, int height, Vector2 farOffset) = view switch
        {
            "Up Left" or "Up Right" => large ? (FlagUp,120,135,new Vector2(-23,-14)) : (RaiderUp,90,102,new Vector2(-19,-11)),
            "Down Left" or "Down Right" => large ? (FlagDown,120,126,new Vector2(22,-15)) : (RaiderDown,90,93,new Vector2(17,-12)),
            _ => large ? (FlagSide,164,126,new Vector2(0,-14)) : (RaiderSide,122,99,new Vector2(0,-10))
        };
        int index = Port(shot, rounds, row.Length);
        first = shot == 0 || index != Port(shot - 1, rounds, row.Length);
        // Keep the fan in angular order on mirrored and opposite broadsides.
        bool far = aim.y > 0;
        if (mirror != far) index = row.Length - 1 - index;
        Vector2 p = row[index];
        if (far) p += farOffset;
        return Pixel(mirror ? width - 1 - p.x : p.x, p.y, width, height);
    }

    private Vector2 Pixel(float x, float y, int width, int height)
    {
        Vector2 local = new((x + .5f) / width - .5f, .5f - (y + .5f) / height);
        return motion.ContactPoint(Vector2.Scale(local, motion.FleetViewSize));
    }
}
