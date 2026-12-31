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
            new("Explosive Shot", "Cannonballs explode on impact.", 0),
            new("Rapid Fire", "Hold the fire button to keep shooting.", 1),
            new("Piercing Shot", "Each shot pierces three targets.", 2)
        },
        new Choice[] {
            new("Incendiary", "Impacts leave burning embers for 3 seconds.", 3),
            new("Fragmentation", "The first impact scatters four shards.", 4),
            new("Implosion", "Impacts pull nearby enemies inward.", 5)
        },
        new Choice[] {
            new("Meteor Cannon", "Every fifth shot calls down a meteor.", 6),
            new("Volcanic Cannon", "Impacts leave a pool of lava.", 7),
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
        var offers = new System.Collections.Generic.List<EvolutionOffer>(2);
        if (state.CanChoose(WeaponKind.HandCannon, wave) &&
            CardDatabase.Equipped(CardCategory.HandCannon, unlocks, equipment))
            offers.Add(new EvolutionOffer(state, wave, WeaponKind.HandCannon, "Hand Cannon", HandCannon));
        if (state.CanChoose(WeaponKind.DoubleCannon, wave) &&
            CardDatabase.Equipped(CardCategory.DoubleCannon, unlocks, equipment))
            offers.Add(new EvolutionOffer(state, wave, WeaponKind.DoubleCannon, "Double Cannon", DoubleCannon));
        return offers.ToArray();
    }
}
