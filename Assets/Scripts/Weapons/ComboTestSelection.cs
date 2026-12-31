public sealed class ComboTestSelection
{
    public readonly struct Recipe
    {
        public readonly string Id, Evolution, Name;
        public readonly int Slot;
        public readonly Ammo Items;

        public Recipe(string id, string evolution, string name, int slot, Ammo items)
        {
            Id = id;
            Evolution = evolution;
            Name = name;
            Slot = slot;
            Items = items;
        }
    }

    // COMBOS.md, ten recipes per weapon. Secret recipes reuse a direct evolution.
    private static readonly Recipe[] recipes =
    {
        new("H01", "Explosive Shot", "Blast Wave", 0, Ammo.Gunpowder),
        new("H02", "Rapid Fire", "Hot Streak", 1, Ammo.LuckyBullet),
        new("H03", "Piercing Shot", "Rail Shot", 2, Ammo.CursedAmmo),
        new("H04", "Incendiary", "Wildfire", 3, Ammo.BurningOil),
        new("H05", "Fragmentation", "Ricochet", 4, Ammo.Splitter),
        new("H06", "Implosion", "Gravity Well", 5, Ammo.MagneticCore),
        new("H07", "Meteor Cannon", "Aftershock", 6, Ammo.HeavyShot),
        new("H08", "Volcanic Cannon", "Eruption", 7, Ammo.HotChamber),
        new("H09", "Apocalypse", "Powder Trail", 8, Ammo.BloodPowder),
        new("H10", "Fragmentation", "Firestorm Shards", 4, Ammo.BurningOil | Ammo.Splitter),
        new("D01", "Broadside", "Iron Wall", 0, Ammo.IronSalvo),
        new("D02", "Scattershot", "Cross Pattern", 1, Ammo.SplinterShells),
        new("D03", "Frost Battery", "Brittle Hull", 2, Ammo.Shattershot),
        new("D04", "Synchronized Fire", "Echo Volley", 3, Ammo.DeckDrill),
        new("D05", "Tracking Guns", "Long Watch", 4, Ammo.Rangefinder),
        new("D06", "Icebreaker", "Cold Snap", 5, Ammo.TwinSights),
        new("D07", "Man of War", "Fleet Barrage", 6, Ammo.PortsideBattery),
        new("D08", "Hurricane", "Double Spiral", 7, Ammo.ChainLoader),
        new("D09", "Frozen Ocean", "Polar Tide", 8, Ammo.LeviathanSalvo),
        new("D10", "Hurricane", "Cyclone", 7, Ammo.Crossfire | Ammo.SplinterShells),
        new("B01", "Minefield", "Tripwire", 0, Ammo.WideCask),
        new("B02", "Napalm", "Oil Slick", 1, Ammo.FireOil),
        new("B03", "Plague", "Sticky Venom", 2, Ammo.PitchSeal),
        new("B04", "Cluster Keg", "Reserve Charge", 3, Ammo.QuickRack),
        new("B05", "Firebreak", "Flashover", 4, Ammo.EmberDrum),
        new("B06", "Corrosion", "Hull Breach", 5, Ammo.DeepCharge),
        new("B07", "Death Field", "Final Fuse", 6, Ammo.DoomsdayKeg),
        new("B08", "Hellwater", "Molten Wake", 7, Ammo.VolcanicResin),
        new("B09", "Black Death", "Red Plague", 8, Ammo.RedTide),
        new("B10", "Cluster Keg", "Ring of Mines", 3, Ammo.ShortWick | Ammo.BlastRings),
        new("A01", "The Reaper", "Boarding Hook", 0, Ammo.GrapplingClaw),
        new("A02", "Thunder Chain", "Live Wire", 1, Ammo.CopperSpool),
        new("A03", "Kraken", "Tangle", 2, Ammo.TwinPulley),
        new("A04", "Ramming Line", "Steel Sweep", 3, Ammo.SteelCable),
        new("A05", "Arc Relay", "Long Arc", 4, Ammo.LongLine),
        new("A06", "Anchor Lock", "Rebound", 5, Ammo.ReturnSpring),
        new("A07", "Executioner", "Life Line", 6, Ammo.WhalersGear),
        new("A08", "Poseidon's Wrath", "Storm Eye", 7, Ammo.PoseidonsFork),
        new("A09", "Kraken's Grasp", "Deep Grip", 8, Ammo.AbyssalLine),
        new("A10", "Thunder Chain", "Electric Net", 1, Ammo.SteelCable | Ammo.CopperSpool),
        new("M01", "Sharpshooters", "First Blood", 0, Ammo.LongRifle),
        new("M02", "Firing Squad", "Cover Fire", 1, Ammo.PowderPouch),
        new("M03", "Ghost Crew", "Haunted Deck", 2, Ammo.HauntedCoin),
        new("M04", "Marked Prey", "Spotter", 3, Ammo.Spyglass),
        new("M05", "Volley Drill", "Second Rank", 4, Ammo.DrillManual),
        new("M06", "Spectral Rifles", "Phantom Round", 5, Ammo.SilverBullets),
        new("M07", "Royal Guard", "King's Order", 6, Ammo.RoyalSeal),
        new("M08", "Pirate Legion", "Rolling Thunder", 7, Ammo.WarDrum),
        new("M09", "Flying Dutchman", "Ghost Broadside", 8, Ammo.GhostLantern),
        new("M10", "Ghost Crew", "Phantom Watch", 2, Ammo.HauntedCoin | Ammo.SilverBullets),
    };

    private readonly int?[] choices = new int?[3];
    private readonly bool[] selected = new bool[10];
    public WeaponKind Weapon { get; }
    public Ammo Items { get; private set; }

    public ComboTestSelection(WeaponKind weapon) => Weapon = weapon;
    public Recipe Get(int index) => recipes[10 * (int)Weapon + index];

    public bool Active(int index)
    {
        var recipe = Get(index);
        return choices[recipe.Slot / 3] == recipe.Slot % 3 && (Items & recipe.Items) == recipe.Items;
    }

    public void Toggle(int index)
    {
        var recipe = Get(index);
        bool enable = !Active(index);
        for (int i = 0; i < selected.Length; i++)
        {
            var other = Get(i);
            if (other.Slot / 3 != recipe.Slot / 3) continue;
            // Removing an implied combo also removes the secret that requires it.
            if (other.Slot != recipe.Slot || (!enable && (other.Items & recipe.Items) == recipe.Items))
                selected[i] = false;
        }
        selected[index] = enable;
        Items = Ammo.None;
        System.Array.Clear(choices, 0, choices.Length);
        for (int i = 0; i < selected.Length; i++)
        {
            if (!selected[i]) continue;
            var pick = Get(i);
            choices[pick.Slot / 3] = pick.Slot % 3;
            Items |= pick.Items;
        }
    }

    public void Apply(WeaponEvolution state, VoyageMarket market, PlayerStats stats)
    {
        state.ConfigureTest(Weapon, choices[0], choices[1], choices[2]);
        foreach (var item in MerchantItem.Catalog)
            if ((Items & item.Modifier) != 0) market.AddItem(item, stats);
    }
}
