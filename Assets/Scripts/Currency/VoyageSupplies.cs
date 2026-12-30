using UnityEngine;

public enum Supply { Repair, Regeneration, Fury, Shield }

public sealed class VoyageSupplies
{
    public const int RepairPercent = 30;
    public const int HealingPerSecond = 2;
    public const int FuryPercent = 50;
    public static readonly (string name, int icon, int cost, int seconds)[] Catalog =
    {
        ("Hull repair", 1, 15, 0),
        ("Regeneration", 2, 20, 10),
        ("Fury", 4, 25, 12),
        ("Shield", 3, 30, 6)
    };

    private readonly bool[] purchased = new bool[Catalog.Length];
    private PlayerStats ship;
    private StatBonus fury;
    private float elapsed;

    public bool Purchased(Supply supply) => purchased[(int)supply];
    public float Remaining(Supply supply) => ship && Purchased(supply)
        ? Mathf.Max(0, Catalog[(int)supply].seconds - elapsed) : 0;
    public bool Shielded => Remaining(Supply.Shield) > 0;
    public static int RepairAmount(PlayerStats stats) =>
        Mathf.Min(stats.maxHealth - stats.currentHealth, Mathf.CeilToInt(stats.maxHealth * RepairPercent / 100f));

    public bool TryBuy(Supply supply, PlayerStats stats, VoyageGold gold)
    {
        if ((uint)supply >= Catalog.Length || ship || !stats.InVoyage || stats.currentHealth <= 0 ||
            Purchased(supply) || (supply == Supply.Repair && RepairAmount(stats) <= 0) ||
            !gold.TrySpend(Catalog[(int)supply].cost)) return false;
        purchased[(int)supply] = true;
        if (supply == Supply.Repair) stats.currentHealth += RepairAmount(stats);
        return true;
    }

    public void StartWave(PlayerStats stats)
    {
        if (ship) return;
        ship = stats;
        if (Purchased(Supply.Fury))
            fury = ship.AddBonus(ShipStat.DmgMultiplier, ship.dmgMultiplier * FuryPercent / 100f, BonusSource.Temporary);
    }

    public void Tick(float seconds)
    {
        if (!ship || seconds <= 0) return;
        float previous = elapsed;
        elapsed += seconds;
        if (Purchased(Supply.Regeneration) && ship.currentHealth > 0)
        {
            int duration = Catalog[(int)Supply.Regeneration].seconds;
            int ticks = Mathf.Min(duration, Mathf.FloorToInt(elapsed)) - Mathf.Min(duration, Mathf.FloorToInt(previous));
            if (ticks > 0)
                ship.currentHealth = Mathf.Min(ship.maxHealth, ship.currentHealth + ticks * HealingPerSecond);
        }
        if (fury != null && Remaining(Supply.Fury) <= 0) RemoveFury();
    }

    private void RemoveFury()
    {
        if (ship && fury != null) ship.RemoveBonus(fury);
        fury = null;
    }

    public void EndWave()
    {
        RemoveFury();
        ship = null;
        elapsed = 0;
        System.Array.Clear(purchased, 0, purchased.Length);
    }
}
