using UnityEngine;

public readonly struct BroadsideBuild
{
    public readonly bool Active, Broadside, Scatter, Frost, Sync, Tracking, Icebreaker, War, Hurricane, Ocean;
    public readonly Ammo Items;

    public BroadsideBuild(WeaponEvolution state, Ammo items)
    {
        Items = items;
        Active = state?.Primary == WeaponKind.DoubleCannon;
        Broadside = Active && state.Branch == 0;
        Scatter = Active && state.Branch == 1;
        Frost = Active && state.Branch == 2;
        Sync = Active && state.Specialization == 0;
        Tracking = Active && state.Specialization == 1;
        Icebreaker = Active && state.Specialization == 2;
        War = Active && state.Legendary == 0;
        Hurricane = Active && state.Legendary == 1;
        Ocean = Active && state.Legendary == 2;
    }

    private bool Has(Ammo mask) => (Items & mask) == mask;
    public bool IronWall => Broadside && Has(Ammo.IronSalvo);
    public bool CrossPattern => Scatter && Has(Ammo.SplinterShells);
    public bool Brittle => Frost && Has(Ammo.Shattershot);
    public bool LongWatch => Tracking && Has(Ammo.Rangefinder);
    public bool ColdSnap => Icebreaker && Has(Ammo.TwinSights);
    public bool PolarTide => Ocean && Has(Ammo.LeviathanSalvo);
    public bool Cyclone => Hurricane && Has(Ammo.Crossfire | Ammo.SplinterShells);
    public bool Freeze(int n) => Icebreaker && n % 3 == 0;
    public bool Echo(int n) => Sync && Has(Ammo.DeckDrill) && n % 3 == 0;
    public bool Heavy(int n) => War && Has(Ammo.PortsideBattery) && n % 2 == 0;
    public bool Spiral(int n) => Hurricane && Has(Ammo.ChainLoader) && n % 2 == 0;
    public float Interval(float original) => Sync ? original / 1.2f : original;
    public int Guns(int count) => War ? 8 : Mathf.Max(Hurricane ? 6 : 1, count) + (Broadside ? 2 : 0);
    public float Angle(int index, int guns, int volley, bool reverse)
    {
        if (Hurricane) return index * 180f / guns + (reverse ? -1 : 1) * volley * 13f;
        return guns == 1 ? 0 : -30f + 60f * index / (guns - 1);
    }
}
