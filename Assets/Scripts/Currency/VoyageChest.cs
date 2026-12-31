public sealed class VoyageChest
{
    public static readonly VoyageChest Wood = new("Wood", 60, 10, CardRarity.Common, 0);
    public static readonly VoyageChest Iron = new("Iron", 140, 25, CardRarity.Rare, 1);
    public static readonly VoyageChest Gold = new("Gold", 300, 60, CardRarity.Epic, 2);
    public static readonly VoyageChest Legendary = new("Legendary", 600, 130, CardRarity.Legendary, 3);

    public string Name { get; }
    private readonly int basePrice, increase;
    public int PriceAt(int wave) => basePrice + increase * UnityEngine.Mathf.Clamp((wave - 1) / 5, 0, 5);
    public CardRarity Minimum { get; }
    public int Icon { get; }

    public static VoyageChest FloatingReward(int wave)
    {
        if (wave < 1 || wave > 30 || (wave - 1) % 3 != 0) return null;
        if (wave < 10) return Wood;
        if (wave < 19) return Iron;
        return wave < 28 ? Gold : Legendary;
    }

    private VoyageChest(string name, int price, int increase, CardRarity minimum, int icon)
    {
        Name = name;
        basePrice = price;
        this.increase = increase;
        Minimum = minimum;
        Icon = icon;
    }
}
