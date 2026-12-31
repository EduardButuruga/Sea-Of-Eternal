using System.Collections.Generic;

public sealed class VoyageRelics
{
    public sealed class Relic
    {
        public readonly string Name, Description;
        public readonly int Icon;
        internal readonly ShipStat Stat;
        internal readonly float Amount;

        internal Relic(string name, string description, int icon, ShipStat stat, float amount)
        {
            Name = name;
            Description = description;
            Icon = icon;
            Stat = stat;
            Amount = amount;
        }
    }

    private readonly Relic[] deck =
    {
        new("Kraken Fang", "+0.25 to the damage multiplier of all weapons.", 2, ShipStat.DmgMultiplier, .25f),
        new("Coral Crown", "Regenerate 1 HP every second.", 7, ShipStat.LifeRegen, 1),
        new("Iron Scale", "Gain 3 armor against incoming attacks.", 5, ShipStat.Armor, 3),
        new("Golden Eye", "Gain 10 luck for loot and merchant offers.", 0, ShipStat.Luck, 10),
        new("Tide Stone", "Collect drops from 3 units farther away.", 6, ShipStat.PickupRadius, 3),
        new("Star Chart", "+0.35 to the experience multiplier.", 8, ShipStat.XpMultiplier, .35f)
    };
    private readonly List<Relic> owned = new(2);
    public IReadOnlyList<Relic> Owned => owned.AsReadOnly();
    private int lastWave;

    public VoyageRelics()
    {
        var random = new System.Random();
        for (int i = deck.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }

    public IReadOnlyList<Relic> Offer(int wave)
    {
        if (wave is not (10 or 20) || wave <= lastWave) return System.Array.Empty<Relic>();
        return new System.ArraySegment<Relic>(deck, wave == 10 ? 0 : 3, 3);
    }

    public bool TryChoose(int wave, int index, PlayerStats stats)
    {
        var options = Offer(wave);
        if (!stats || !stats.InVoyage || index < 0 || index >= options.Count) return false;
        var relic = options[index];
        stats.AddBonus(relic.Stat, relic.Amount, BonusSource.Relic);
        owned.Add(relic);
        lastWave = wave;
        return true;
    }
}
