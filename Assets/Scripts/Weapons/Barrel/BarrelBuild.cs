public readonly struct BarrelBuild
{
    public readonly bool Minefield, Napalm, Plague, Cluster, Firebreak, Corrosion, DeathField, Hellwater, BlackDeath;
    private readonly Ammo items;

    public BarrelBuild(WeaponEvolution state, Ammo items)
    {
        this.items = items;
        bool active = state?.Primary == WeaponKind.Barrels;
        Minefield = active && state.Branch == 0;
        Napalm = active && state.Branch == 1;
        Plague = active && state.Branch == 2;
        Cluster = active && state.Specialization == 0;
        Firebreak = active && state.Specialization == 1;
        Corrosion = active && state.Specialization == 2;
        DeathField = active && state.Legendary == 0;
        Hellwater = active && state.Legendary == 1;
        BlackDeath = active && state.Legendary == 2;
    }

    private bool Has(Ammo mask) => (items & mask) == mask;
    public bool Tripwire => Minefield && Has(Ammo.WideCask);
    public bool OilSlick => Napalm && Has(Ammo.FireOil);
    public bool Sticky => Plague && Has(Ammo.PitchSeal);
    public int Mines => Cluster ? Has(Ammo.QuickRack) ? 4 : 3 : 0;
    public bool Flashover => Firebreak && Has(Ammo.EmberDrum);
    public bool Breach => Corrosion && Has(Ammo.DeepCharge);
    public bool FinalFuse => DeathField && Has(Ammo.DoomsdayKeg);
    public bool Molten => Hellwater && Has(Ammo.VolcanicResin);
    public bool RedPlague => BlackDeath && Has(Ammo.RedTide);
    public bool Ring => Cluster && Has(Ammo.ShortWick | Ammo.BlastRings);
    public bool Fire => Napalm || Firebreak || Hellwater;
    public float Heat => Has(Ammo.BurningOil) ? 1.25f : 1;
}
