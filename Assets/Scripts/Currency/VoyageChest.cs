public sealed class VoyageChest
{
    public static readonly VoyageChest Wood = new("Wood", 30, CardRarity.Common, 0);
    public static readonly VoyageChest Iron = new("Iron", 60, CardRarity.Rare, 1);
    public static readonly VoyageChest Gold = new("Gold", 100, CardRarity.Epic, 2);
    public static readonly VoyageChest Legendary = new("Legendary", 160, CardRarity.Legendary, 3);

    public string Name { get; }
    public int Price { get; }
    public CardRarity Minimum { get; }
    public int Icon { get; }

    public static VoyageChest FloatingReward(int wave)
    {
        if (wave < 1 || wave > 30 || (wave - 1) % 3 != 0) return null;
        if (wave < 10) return Wood;
        if (wave < 19) return Iron;
        return wave < 28 ? Gold : Legendary;
    }

    private VoyageChest(string name, int price, CardRarity minimum, int icon)
    {
        Name = name;
        Price = price;
        Minimum = minimum;
        Icon = icon;
    }
}
