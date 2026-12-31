public readonly struct MusketeerBuild
{
    public readonly bool Sharp, Squad, Ghost, Mark, Volley, Spectral, Royal, Legion, Dutchman;
    public readonly bool FirstBlood, Cover, Haunted, Spotter, SecondRank, Pierce, Order, Thunder, Broadside, Watch;

    public MusketeerBuild(WeaponEvolution state, Ammo items)
    {
        bool active = state?.Primary == WeaponKind.Musketeers;
        Sharp = active && state.Branch == 0;
        FirstBlood = Sharp && (items & Ammo.LongRifle) != 0;
        Squad = active && state.Branch == 1;
        Cover = Squad && (items & Ammo.PowderPouch) != 0;
        Ghost = active && state.Branch == 2;
        Haunted = Ghost && (items & Ammo.HauntedCoin) != 0;
        Mark = active && state.Specialization == 0;
        Spotter = Mark && (items & Ammo.Spyglass) != 0;
        Volley = active && state.Specialization == 1;
        SecondRank = Volley && (items & Ammo.DrillManual) != 0;
        Spectral = active && state.Specialization == 2;
        Pierce = Spectral && (items & Ammo.SilverBullets) != 0;
        Royal = active && state.Legendary == 0;
        Order = Royal && (items & Ammo.RoyalSeal) != 0;
        Legion = active && state.Legendary == 1;
        Thunder = Legion && (items & Ammo.WarDrum) != 0;
        Dutchman = active && state.Legendary == 2;
        Broadside = Dutchman && (items & Ammo.GhostLantern) != 0;
        Watch = Haunted && (items & Ammo.SilverBullets) != 0;
    }

    public int Size(int count) => Legion ? Musketeers.Limit :
        UnityEngine.Mathf.Clamp(count + (Squad ? 2 : 0), 1, Musketeers.Limit);
}
