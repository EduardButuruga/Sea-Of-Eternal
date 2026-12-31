public readonly struct HarpoonBuild
{
    public readonly bool Reaper, Thunder, Kraken, Ram, Relay, Anchor, Execute, Storm, Grasp;
    private readonly Ammo items;

    public HarpoonBuild(WeaponEvolution state, Ammo items)
    {
        this.items = items;
        bool active = state?.Primary == WeaponKind.Harpoon;
        Reaper = active && state.Branch == 0;
        Thunder = active && state.Branch == 1;
        Kraken = active && state.Branch == 2;
        Ram = active && state.Specialization == 0;
        Relay = active && state.Specialization == 1;
        Anchor = active && state.Specialization == 2;
        Execute = active && state.Legendary == 0;
        Storm = active && state.Legendary == 1;
        Grasp = active && state.Legendary == 2;
    }

    private bool Has(Ammo mask) => (items & mask) == mask;
    public bool Boarding => Reaper && Has(Ammo.GrapplingClaw);
    public bool LiveWire => Thunder && Has(Ammo.CopperSpool);
    public bool Tangle => Kraken && Has(Ammo.TwinPulley);
    public bool Sweep => Ram && Has(Ammo.SteelCable);
    public bool LongArc => Relay && Has(Ammo.LongLine);
    public bool Rebound => Anchor && Has(Ammo.ReturnSpring);
    public bool LifeLine => Execute && Has(Ammo.WhalersGear);
    public bool StormEye => Storm && Has(Ammo.PoseidonsFork);
    public bool DeepGrip => Grasp && Has(Ammo.AbyssalLine);
    public bool Net => Thunder && Has(Ammo.SteelCable | Ammo.CopperSpool);
    public int Jumps => (Relay ? 5 : Thunder ? 1 : 0) + (LiveWire ? 2 : 0);
}
