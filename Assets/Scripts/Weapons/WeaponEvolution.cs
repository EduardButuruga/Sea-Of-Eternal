public enum WeaponKind { HandCannon, DoubleCannon, Barrels, Harpoon, Musketeers }

// Owned by a single voyage. Unlocks and permanent port stats live elsewhere.
public sealed class WeaponEvolution
{
    public WeaponKind? Primary { get; private set; }
    public int? Branch { get; private set; }
    public int? Specialization { get; private set; }
    public int? Legendary { get; private set; }

    internal void ConfigureTest(WeaponKind weapon, int? branch, int? specialization, int? legendary)
    {
        Primary = weapon;
        Branch = branch;
        Specialization = specialization;
        Legendary = legendary;
    }

    public bool CanChoose(WeaponKind weapon, int wave)
    {
        if (weapon is not (WeaponKind.HandCannon or WeaponKind.DoubleCannon or WeaponKind.Barrels or WeaponKind.Harpoon or WeaponKind.Musketeers)) return false;
        if (Primary.HasValue && Primary != weapon) return false;
        return wave switch
        {
            5 => !Branch.HasValue,
            15 => Branch.HasValue && !Specialization.HasValue,
            25 => Specialization.HasValue && !Legendary.HasValue,
            _ => false
        };
    }

    public bool TryChoose(WeaponKind weapon, int wave, int option)
    {
        if (option < 0 || option >= 3 || !CanChoose(weapon, wave)) return false;
        switch (wave)
        {
            case 5:
                Primary = weapon;
                Branch = option;
                return true;
            case 15:
                Specialization = option;
                return true;
            case 25:
                Legendary = option;
                return true;
            default:
                return false;
        }
    }
}
