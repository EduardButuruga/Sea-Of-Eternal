public enum WeaponKind { HandCannon, DoubleCannon, Barrels, Harpoon, Musketeers }

// Owned by a single voyage. Unlocks and permanent port stats live elsewhere.
public sealed class WeaponEvolution
{
    public WeaponKind? Primary { get; private set; }
    public int? Branch { get; private set; }
    public int? Specialization { get; private set; }
    public int? Legendary { get; private set; }

    // The boss screen will supply an equipped weapon and a zero-based option.
    public bool TryChoose(WeaponKind weapon, int wave, int option)
    {
        if (option < 0 || option >= 3 ||
            weapon is not (WeaponKind.HandCannon or WeaponKind.DoubleCannon or WeaponKind.Barrels or WeaponKind.Harpoon))
            return false;
        if (Primary.HasValue && Primary != weapon) return false;
        switch (wave)
        {
            case 5 when !Branch.HasValue:
                Primary = weapon;
                Branch = option;
                return true;
            case 15 when Branch.HasValue && !Specialization.HasValue:
                Specialization = option;
                return true;
            case 25 when Specialization.HasValue && !Legendary.HasValue:
                Legendary = option;
                return true;
            default:
                return false;
        }
    }
}
