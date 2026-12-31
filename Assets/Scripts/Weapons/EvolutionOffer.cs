public sealed class EvolutionOffer
{
    public readonly struct Choice
    {
        public readonly string Name, Description;
        public readonly int Icon;

        public Choice(string name, string description, int icon)
        {
            Name = name;
            Description = description;
            Icon = icon;
        }
    }

    // Order matches the zero-based choices in the voyage and H01–H09 in COMBOS.md.
    private static readonly Choice[][] HandCannon =
    {
        new Choice[] {
            new("Explosive Shot", "Impacts deal 50% splash damage.", 0),
            new("Rapid Fire", "Hold to fire 25% faster.", 1),
            new("Piercing Shot", "+3 pierce. +10% damage per pass, up to 40%.", 2)
        },
        new Choice[] {
            new("Incendiary", "Burns for 3s. Two stacks per shot.", 3),
            new("Fragmentation", "Four shards. Two seek nearby targets.", 4),
            new("Implosion", "Pulls enemies in. Center deals 25% damage.", 5)
        },
        new Choice[] {
            new("Meteor Cannon", "Every fifth shot drops a 450% damage meteor.", 6),
            new("Volcanic Cannon", "Lava lasts 4s. Two stacks per shot.", 7),
            new("Apocalypse", "Direct kills trigger an explosion.", 8)
        }
    };

    private static readonly Choice[][] DoubleCannon =
    {
        new Choice[] {
            new("Broadside", "Add two guns on each side.", 0),
            new("Scattershot", "Each gun fires a fan of three shots.", 4),
            new("Frost Battery", "Hits slow enemies for 2 seconds.", 5)
        },
        new Choice[] {
            new("Synchronized Fire", "Fire both sides together, 20% faster.", 1),
            new("Tracking Guns", "Aim each side at the largest cluster.", 2),
            new("Icebreaker", "Every third volley freezes targets.", 5)
        },
        new Choice[] {
            new("Man of War", "Fire eight guns on each side.", 6),
            new("Hurricane", "Fire rotating volleys in all directions.", 8),
            new("Frozen Ocean", "Freeze in 3 hits. Frozen foes shatter on death.", 7)
        }
    };

    private static readonly Choice[][] Barrels =
    {
        new Choice[] {
            new("Minefield", "Barrels explode when enemies approach.", 0),
            new("Napalm", "Set the water on fire for 4 seconds.", 3),
            new("Plague", "Leave a toxic cloud after each blast.", 5)
        },
        new Choice[] {
            new("Cluster Keg", "Scatter three small mines on detonation.", 4),
            new("Firebreak", "Send an expanding ring of fire across the water.", 6),
            new("Corrosion", "Enemies take 20% more damage for 3 seconds.", 2)
        },
        new Choice[] {
            new("Death Field", "Trigger nearby mines and barrels.", 8),
            new("Hellwater", "Burning enemies leave trails of fire.", 7),
            new("Black Death", "Poison spreads when infected enemies die.", 5)
        }
    };

    private static readonly Choice[][] Harpoon =
    {
        new Choice[] {
            new("The Reaper", "Pull a small enemy toward the ship.", 2),
            new("Thunder Chain", "Shock the target and a nearby enemy.", 6),
            new("Kraken", "Cast three hooks at nearby enemies.", 4)
        },
        new Choice[] {
            new("Ramming Line", "Drag enemies through their allies.", 0),
            new("Arc Relay", "Lightning jumps to five enemies.", 1),
            new("Anchor Lock", "Pin hooked enemies for 2 seconds.", 5)
        },
        new Choice[] {
            new("Executioner", "Execute normal enemies below 25% HP.", 3),
            new("Poseidon's Wrath", "Call a lightning storm on impact.", 8),
            new("Kraken's Grasp", "Summon tentacles to crush enemies.", 7)
        }
    };

    private static readonly Choice[][] Musketeers =
    {
        new Choice[] {
            new("Sharpshooters", "Focus the enemy with the most HP.", 2),
            new("Firing Squad", "Add two musketeers to the crew.", 4),
            new("Ghost Crew", "Direct kills can summon ghost gunners.", 6)
        },
        new Choice[] {
            new("Marked Prey", "Critical hits mark prey for +20% damage for 3s.", 0),
            new("Volley Drill", "Fire the whole rank in unison.", 1),
            new("Spectral Rifles", "Summon a ghost every third volley.", 5)
        },
        new Choice[] {
            new("Royal Guard", "All attacks deal +30% to the priority target.", 3),
            new("Pirate Legion", "Ten gunners alternate in two ranks.", 7),
            new("Flying Dutchman", "Call a ghost ship every 10 seconds.", 8)
        }
    };

    public WeaponKind Weapon { get; }
    public string WeaponName { get; }
    public int Wave { get; }
    public string PreviousChoices { get; }
    public System.Collections.Generic.IReadOnlyList<Choice> Choices { get; }

    private EvolutionOffer(WeaponEvolution state, int wave, WeaponKind weapon, string name, Choice[][] tiers)
    {
        Weapon = weapon;
        WeaponName = name;
        Wave = wave;
        Choices = tiers[wave == 5 ? 0 : wave == 15 ? 1 : 2];
        PreviousChoices = state.Branch.HasValue ? tiers[0][state.Branch.Value].Name : "";
        if (state.Specialization.HasValue)
            PreviousChoices += "   /   " + tiers[1][state.Specialization.Value].Name;
    }

    // Only weapons with a complete three-tier catalog may occupy the primary slot.
    public static EvolutionOffer[] Available(WeaponEvolution state, int wave, WeaponUnlocks unlocks, checkboxCtrl equipment)
    {
        var offers = new System.Collections.Generic.List<EvolutionOffer>(5);
        if (state.CanChoose(WeaponKind.HandCannon, wave) &&
            CardDatabase.Equipped(CardCategory.HandCannon, unlocks, equipment))
            offers.Add(new EvolutionOffer(state, wave, WeaponKind.HandCannon, "Hand Cannon", HandCannon));
        if (state.CanChoose(WeaponKind.DoubleCannon, wave) &&
            CardDatabase.Equipped(CardCategory.DoubleCannon, unlocks, equipment))
            offers.Add(new EvolutionOffer(state, wave, WeaponKind.DoubleCannon, "Double Cannon", DoubleCannon));
        if (state.CanChoose(WeaponKind.Barrels, wave) &&
            CardDatabase.Equipped(CardCategory.Barrel, unlocks, equipment))
            offers.Add(new EvolutionOffer(state, wave, WeaponKind.Barrels, "Barrels", Barrels));
        // Harpoon has no separate equipment toggle.
        if (state.CanChoose(WeaponKind.Harpoon, wave) && unlocks && unlocks.isHarpoonUnlocked)
            offers.Add(new EvolutionOffer(state, wave, WeaponKind.Harpoon, "Harpoon", Harpoon));
        if (state.CanChoose(WeaponKind.Musketeers, wave) && unlocks && unlocks.MusketeersActive)
            offers.Add(new EvolutionOffer(state, wave, WeaponKind.Musketeers, "Musketeers", Musketeers));
        return offers.ToArray();
    }
}
