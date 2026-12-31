using System.Collections.Generic;
using UnityEngine;

public sealed class VoyageMarket
{
    public const int Slots = 3;
    private readonly MerchantItem[] stock = new MerchantItem[Slots];
    private readonly bool[] sold = new bool[Slots];
    private readonly List<(MerchantItem item, StatBonus[] bonuses)> cargo = new();
    private readonly HashSet<MerchantItem> purchasedUnique = new();
    private readonly Dictionary<GearSlot, (int index, StatBonus bonus)> equipped = new();
    public int EquippedIndex(GearSlot slot) => equipped.TryGetValue(slot, out var entry) ? entry.index : -1;

    public bool TryEquip(int index, PlayerStats stats)
    {
        if (!stats || !stats.InVoyage || index < 0 || index >= cargo.Count) return false;
        var item = Owned(index);
        if (equipped.TryGetValue(item.Slot, out var previous))
        {
            if (previous.index == index) return false;
            stats.RemoveBonus(previous.bonus);
        }
        var fit = item.Fitting;
        equipped[item.Slot] = (index, stats.AddBonus(fit.stat, fit.amount, BonusSource.Equipment));
        return true;
    }

    internal event System.Action Changed;
    public Ammo Without(int index)
    {
        Ammo flags = Ammo.None;
        for (int i = 0; i < cargo.Count; i++)
            if (i != index) flags |= Owned(i).Modifier;
        return flags;
    }

    public int OwnedCount => cargo.Count;
    public Ammo Ammunition { get; private set; }
    private readonly WeaponEvolution evolution;
    public VoyageMarket(WeaponEvolution evolution = null) => this.evolution = evolution;
    public MerchantItem Owned(int index) => cargo[index].item;
    public int Reserved { get; private set; } = -1;
    public int RerollCost { get; private set; } = 10;
    private readonly System.Random random = new();
    public int Wave { get; private set; }
    private readonly BountyScroll[] offers = new BountyScroll[Slots];
    public BountyScroll Scroll(int slot) => slot >= 0 && slot < Slots ? offers[slot] : null;
    public int ActiveSlot => Contract == null ? 0 : System.Array.IndexOf(offers, Contract);
    public BountyScroll Saved { get; private set; }
    public int ExpiresAfter { get; private set; }
    public bool CanHunt { get; private set; }
    public BountyScroll Contract { get; private set; }
    public MerchantItem Item(int slot) => stock[slot];
    public bool Sold(int slot) => sold[slot];

    public void Prepare(int wave, bool boss, PlayerStats stats, WeaponUnlocks weapons, bool targetsAvailable = true,
        System.Func<BountyScroll, bool> available = null)
    {
        if (wave <= Wave) return;
        Wave = wave;
        Contract = null;
        System.Array.Clear(offers, 0, Slots);
        if (wave > ExpiresAfter) Saved = null;
        CanHunt = targetsAvailable && !boss && wave % 5 != 0;
        if (CanHunt)
        {
            int count = 0;
            if (Saved != null && (available == null || available(Saved))) offers[count++] = Saved;
            int start = available == null ? 0 : Mathf.Max(0, wave - 2 - wave / 5) * Slots;
            for (int i = 0; i < BountyScroll.All.Length && count < Slots; i++)
            {
                var scroll = BountyScroll.All[(start + i) % BountyScroll.All.Length];
                if (scroll != Saved && (available == null || available(scroll))) offers[count++] = scroll;
            }
            CanHunt = count == Slots;
        }
        RerollCost = 10;
        Restock(stats, weapons);
        Reserved = -1;
    }

    public bool TryReserve(int slot)
    {
        if (slot < 0 || slot >= Slots || stock[slot] == null || sold[slot]) return false;
        Reserved = Reserved == slot ? -1 : slot;
        return true;
    }

    public bool TryReroll(PlayerStats stats, WeaponUnlocks weapons, VoyageGold gold)
    {
        if (Wave == 0 || !stats.InVoyage || !gold.TrySpend(RerollCost)) return false;
        RerollCost += RerollCost < 20 ? 5 : 15;
        Restock(stats, weapons);
        return true;
    }

    private void Restock(PlayerStats stats, WeaponUnlocks weapons)
    {
        var available = new List<MerchantItem>();
        var rewards = stats.TryGetComponent<PlayerXp>(out var xp) ? xp.rewardSelection : null;
        bool barrels = rewards ? CardDatabase.Equipped(CardCategory.Barrel, weapons, rewards.checkboxCtrl)
            : weapons && weapons.isBarrelUnlocked;
        bool cannons = !rewards || CardDatabase.Equipped(CardCategory.HandCannon, weapons, rewards.checkboxCtrl)
            || CardDatabase.Equipped(CardCategory.DoubleCannon, weapons, rewards.checkboxCtrl);
        foreach (var item in MerchantItem.Catalog)
        {
            bool unlocked = item.Group switch
            {
                GearGroup.Broadside => weapons && weapons.isDoubleCannonUnlocked,
                GearGroup.Barrel => weapons && weapons.isBarrelUnlocked,
                GearGroup.Musketeers => weapons && weapons.MusketeersActive,
                GearGroup.Harpoon => weapons && weapons.isHarpoonUnlocked,
                _ => true // Every ship starts with the hand cannon.
            };
            if (item.IsAmmo && ((Ammunition & item.Modifier) != 0 ||
                !CannonBuild.Compatible(item.Modifier, evolution, barrels, cannons))) continue;
            if (unlocked && !purchasedUnique.Contains(item) && item.CanApply(stats) &&
                (Reserved < 0 || item != stock[Reserved]))
                available.Add(item);
        }

        // Guarantee a ship upgrade, a weapon upgrade and a flexible slot.
        var previous = (MerchantItem[])stock.Clone();
        for (int slot = 0; slot < Slots; slot++)
        {
            if (slot == Reserved) continue;
            var pool = available.FindAll(item => slot == 2 || (slot == 0) == (item.Group == GearGroup.Ship));
            // Two first draws per voyage help complete direct recipes. Keep reservations intact.
            if (Wave is 12 or 28 && RerollCost == 10 && slot == (Reserved == 1 ? 2 : 1)
                && evolution?.Primary is WeaponKind primary)
            {
                Ammo missing = Ammo.None;
                for (int i = 0; i < 9; i++)
                    if (evolution.Matches(i)) missing |= ComboTestSelection.For(primary, i).Items;
                missing &= ~Ammunition;
                var focused = pool.FindAll(item => (item.Modifier & missing) != 0);
                if (focused.Count > 0) pool = focused;
            }
            var fresh = pool.FindAll(item => System.Array.IndexOf(previous, item) < 0);
            if (fresh.Count > 0) pool = fresh;
            var pick = pool[random.Next(pool.Count)];
            // As the voyage progresses, luck favors the higher tier of two draws.
            if (random.NextDouble() < Mathf.Clamp01((Wave + stats.luck) / 60f))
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
        if (slot == Reserved) Reserved = -1;
        AddItem(item, stats);
        return true;
    }

    internal void AddItem(MerchantItem item, PlayerStats stats)
    {
        if (item.Unique) purchasedUnique.Add(item);
        cargo.Add((item, item.Apply(stats)));
        Ammunition |= item.Modifier;
        Changed?.Invoke();
    }

    public bool TrySell(int index, PlayerStats stats, VoyageGold gold)
    {
        if (!stats.InVoyage || index < 0 || index >= cargo.Count) return false;
        var purchase = cargo[index];
        if (!gold.TryRefund(purchase.item.Price / 2)) return false;
        foreach (GearSlot slot in System.Enum.GetValues(typeof(GearSlot)))
        {
            if (!equipped.TryGetValue(slot, out var fit)) continue;
            if (fit.index == index)
            {
                stats.RemoveBonus(fit.bonus);
                equipped.Remove(slot);
            }
            else if (fit.index > index) equipped[slot] = (fit.index - 1, fit.bonus);
        }
        cargo.RemoveAt(index);
        Ammunition = Without(-1);
        foreach (var bonus in purchase.bonuses) stats.RemoveBonus(bonus);
        Changed?.Invoke();
        return true;
    }

    public bool TryKeep(int slot)
    {
        if (!CanHunt || Wave >= 29 || Contract != null || Saved != null || Scroll(slot) == null) return false;
        Saved = Scroll(slot);
        ExpiresAfter = Wave + (Wave % 5 == 4 ? 2 : 1);
        return true;
    }

    public bool TryAccept(int slot)
    {
        if (!CanHunt || Contract != null || Scroll(slot) == null) return false;
        Contract = Scroll(slot);
        if (Saved == Contract) Saved = null;
        return true;
    }

    public void CloseOffers()
    {
        CanHunt = false;
        if (Wave >= ExpiresAfter) Saved = null;
    }
}
