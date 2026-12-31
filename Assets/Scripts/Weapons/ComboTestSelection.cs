public sealed class ComboTestSelection
{
    public readonly struct Recipe
    {
        public readonly string Id, Evolution, Name;
        public readonly int Slot;
        public readonly Ammo Items;

        public string Description => Id switch
        {
            "H01" => "The edge of the explosion pushes small enemies back.",
            "H02" => "An extra projectile lets your next shot skip reloading. Triggers once every 2 seconds.",
            "H03" => "The third enemy hit by a piercing shot takes a guaranteed critical hit.",
            "H04" => "The first enemy you ignite spreads the fire to a nearby enemy.",
            "H05" => "Each fragment bounces once toward another enemy.",
            "H06" => "The implosion pulls nearby enemies in again after half a second.",
            "H07" => "Each meteor sends out a delayed shockwave for 40% of its damage.",
            "H08" => "Each lava pool fires 3 projectiles when it expires.",
            "H09" => "When a bleeding enemy explodes, fire spreads in a line toward the nearest enemy.",
            "H10" => "Fragments set the water on fire for 2 seconds.",
            "D01" => "The first hit of each volley knocks its target back.",
            "D02" => "The outer shots curve back toward the center of the volley.",
            "D03" => "Three hits on the same enemy freeze it for 1 second.",
            "D04" => "Every third volley fires again for 40% damage.",
            "D05" => "The first long-range hit marks its target for 2 seconds.",
            "D06" => "The first hit on a frozen enemy releases 3 ice spikes.",
            "D07" => "Every other volley fires 2 extra heavy cannonballs.",
            "D08" => "Every other volley adds a reverse spiral for 35% damage.",
            "D09" => "Shards from shattered enemies slow nearby enemies for 2 seconds.",
            "D10" => "The outer ring pushes enemies back toward the center of the volley.",
            "B01" => "Enemies trigger nearby mines by crossing the line between them.",
            "B02" => "The first enemy to leave the flames trails burning embers.",
            "B03" => "Poison lasts 2 more seconds after an enemy leaves the cloud.",
            "B04" => "Each explosion drops an extra mine at its center.",
            "B05" => "The ring of fire contracts and hits again for 30% damage.",
            "B06" => "The first hit on a corroded enemy deals 40% extra damage instead of 20%.",
            "B07" => "The last explosion sends out an extra pulse that cannot start another chain.",
            "B08" => "Fire trails slow enemies by 20%.",
            "B09" => "The first time poison spreads, it infects 2 extra enemies.",
            "B10" => "Small mines form a ring and explode one after another.",
            "A01" => "A hooked enemy collides with the first enemy in its path as you reel it in.",
            "A02" => "Chain lightning strikes 2 additional enemies.",
            "A03" => "Landing two hooks holds their targets in place for 1 second.",
            "A04" => "The cable slows enemies it passes through.",
            "A05" => "The last lightning jump reaches 50% farther.",
            "A06" => "The returning harpoon hits each enemy in its path once for 65% damage.",
            "A07" => "Executing an enemy restores 2 HP, up to once every 2 seconds.",
            "A08" => "The lightning storm follows its first target for 3 seconds.",
            "A09" => "An extra tentacle grabs the nearest free enemy.",
            "A10" => "The electrified cable shocks each enemy it crosses once.",
            "M01" => "The first shot against an enemy at full health always deals critical damage.",
            "M02" => "One musketeer fires a shot halfway through the squad's reload.",
            "M03" => "The first ghost summoned each wave fires an extra burst.",
            "M04" => "When a marked enemy dies, the mark transfers to a nearby enemy for its remaining duration.",
            "M05" => "The last 2 musketeers repeat their shots for 50% damage.",
            "M06" => "The spectral rifleman's bullet pierces one extra enemy.",
            "M07" => "Switching priority targets triggers an instant volley, up to once every 5 seconds.",
            "M08" => "The second volley critically hits enemies struck by the first.",
            "M09" => "The ghost ship fires a broadside as it disappears.",
            "M10" => "The first ghost summoned each wave fires in two directions.",
            _ => string.Empty
        };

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
    public static Recipe For(WeaponKind weapon, int index) => recipes[10 * (int)weapon + index];
    public Recipe Get(int index) => For(Weapon, index);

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
        stats.IncreaseMaxHealth(2000 - stats.maxHealth);
        stats.currentHealth = stats.maxHealth;
        stats.IncreaseLifeRegen(50 - stats.lifeRegen);
        state.ConfigureTest(Weapon, choices[0], choices[1], choices[2]);
        foreach (var item in MerchantItem.Catalog)
            if ((Items & item.Modifier) != 0) market.AddItem(item, stats);
    }
}
