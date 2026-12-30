using System.Collections.Generic;
using UnityEngine;

public sealed class VoyageMarket
{
    public const int Slots = 3;
    private readonly MerchantItem[] stock = new MerchantItem[Slots];
    private readonly bool[] sold = new bool[Slots];
    private readonly System.Random random = new();
    public int Wave { get; private set; }
    public bool CanHunt { get; private set; }
    public BountyScroll Contract { get; private set; }
    public MerchantItem Item(int slot) => stock[slot];
    public bool Sold(int slot) => sold[slot];

    public void Prepare(int wave, bool boss, PlayerStats stats, WeaponUnlocks weapons, bool targetsAvailable = true)
    {
        if (wave <= Wave) return;
        Wave = wave;
        CanHunt = targetsAvailable && !boss && wave % 5 != 0;
        Contract = null;
        var available = new List<MerchantItem>();
        foreach (var item in MerchantItem.Catalog)
        {
            bool unlocked = item.Group switch
            {
                GearGroup.Broadside => weapons && weapons.isDoubleCannonUnlocked,
                GearGroup.Barrel => weapons && weapons.isBarrelUnlocked,
                GearGroup.Harpoon => weapons && weapons.isHarpoonUnlocked,
                _ => true // Every ship starts with the hand cannon.
            };
            if (unlocked && item.CanApply(stats)) available.Add(item);
        }

        // Guarantee a ship upgrade, a weapon upgrade and a flexible slot.
        var previous = (MerchantItem[])stock.Clone();
        for (int slot = 0; slot < Slots; slot++)
        {
            var pool = available.FindAll(item => slot == 2 || (slot == 0) == (item.Group == GearGroup.Ship));
            var fresh = pool.FindAll(item => System.Array.IndexOf(previous, item) < 0);
            if (fresh.Count > 0) pool = fresh;
            var pick = pool[random.Next(pool.Count)];
            // As the voyage progresses, luck favors the higher tier of two draws.
            if (random.NextDouble() < Mathf.Clamp01((wave + stats.luck) / 60f))
            {
                var other = pool[random.Next(pool.Count)];
                if (other.Price > pick.Price) pick = other;
            }
            stock[slot] = pick;
            sold[slot] = false;
            available.Remove(pick);
        }
    }

    public bool TryBuy(int slot, PlayerStats stats, VoyageGold gold)
    {
        if (slot < 0 || slot >= Slots || stock[slot] == null || sold[slot] || !stats.InVoyage) return false;
        var item = stock[slot];
        if (!item.CanApply(stats) || !gold.TrySpend(item.Price)) return false;
        sold[slot] = true;
        item.Apply(stats);
        return true;
    }

    public bool TryAccept(int slot)
    {
        if (!CanHunt || Contract != null || slot < 0 || slot >= Slots) return false;
        Contract = BountyScroll.All[slot];
        return true;
    }
}

public sealed class BountyScroll
{
    public readonly string Name, Enemy, PrefabName;
    public readonly int Count, Reward;
    private BountyScroll(string name, string enemy, string prefabName, int count, int reward)
    {
        Name = name;
        Enemy = enemy;
        PrefabName = prefabName;
        Count = count;
        Reward = reward;
    }

    public static readonly BountyScroll[] All =
    {
        new("Shark Hunter", "sharks", "Enemy 3", 400, 25),
        new("Piranha Frenzy", "piranhas", "Enemy 2", 180, 12),
        new("Orca Hunt", "orcas", "Enemy 1", 90, 15)
    };
}
