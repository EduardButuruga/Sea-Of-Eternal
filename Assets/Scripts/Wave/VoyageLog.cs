using System.Collections.Generic;
using UnityEngine;
using Recipe = ComboTestSelection.Recipe;

public sealed class VoyageLog
{
    private readonly WeaponEvolution state;
    private readonly VoyageMarket market;
    private readonly HashSet<string> discovered = new();
    public readonly List<string> Cards = new();
    public readonly List<string> Hunts = new();
    public readonly float[] Damage = new float[5];
    private const float Window = 5f;
    private readonly Queue<(float time, float amount)> hits = new();
    private double recentDamage;

    public void RecordDamage(WeaponKind source, float amount, float time)
    {
        if (amount <= 0) return;
        Damage[(int)source] += amount;
        ExpireHits(time);
        hits.Enqueue((time, amount));
        recentDamage += amount;
    }

    public float Dps(float time)
    {
        ExpireHits(time);
        return (float)(recentDamage / Window);
    }

    private void ExpireHits(float time)
    {
        while (hits.Count > 0 && hits.Peek().time <= time - Window)
            recentDamage -= hits.Dequeue().amount;
        if (hits.Count == 0) recentDamage = 0;
    }
    public string Secret { get; private set; }
    public int Completed { get; private set; }
    public int Prizes { get; private set; }

    public VoyageLog(WeaponEvolution state, VoyageMarket market)
    {
        this.state = state;
        this.market = market;
        state.Changed += Refresh;
        market.Changed += Refresh;
    }

    public static string Weapon(WeaponKind weapon) => weapon switch
    {
        WeaponKind.HandCannon => "Hand Cannon",
        WeaponKind.DoubleCannon => "Double Cannon",
        _ => weapon.ToString()
    };

    public string Primary => state.Primary.HasValue ? Weapon(state.Primary.Value) : "No primary";
    public string Tier => state.Legendary.HasValue ? "Legendary" : state.Specialization.HasValue ?
        "Specialized" : state.Branch.HasValue ? "Branch" : "Starter";

    public string Choices
    {
        get
        {
            if (!state.Primary.HasValue) return "No evolution chosen";
            var names = new List<string>();
            for (int i = 0; i < 9; i++)
                if (state.Matches(i)) names.Add(ComboTestSelection.For(state.Primary.Value, i).Evolution);
            return string.Join("  /  ", names);
        }
    }

    public bool Active(int index, Ammo items)
    {
        if (!state.Primary.HasValue || index < 0 || index >= 10) return false;
        var recipe = ComboTestSelection.For(state.Primary.Value, index);
        return state.Matches(recipe.Slot) && (items & recipe.Items) == recipe.Items;
    }

    private void Refresh()
    {
        if (!state.Primary.HasValue) return;
        for (int i = 0; i < 10; i++)
        {
            if (!Active(i, market.Ammunition)) continue;
            var recipe = ComboTestSelection.For(state.Primary.Value, i);
            if (discovered.Add(recipe.Id) && i == 9) Secret = recipe.Name;
        }
    }

    public string Preview(Ammo after)
    {
        for (int i = 0; i < 9; i++)
        {
            bool active = Active(i, market.Ammunition);
            if (active == Active(i, after)) continue;
            return (active ? "Lose " : "Unlock ") + ComboTestSelection.For(state.Primary.Value, i).Name;
        }
        return "";
    }

    public IEnumerable<Recipe> Discovered()
    {
        if (!state.Primary.HasValue) yield break;
        for (int i = 0; i < 10; i++)
        {
            var recipe = ComboTestSelection.For(state.Primary.Value, i);
            if (discovered.Contains(recipe.Id)) yield return recipe;
        }
    }

    public void Hunt(int wave, BountyScroll scroll, bool paid)
    {
        if (paid) { Completed++; Prizes += scroll.Reward; }
        Hunts.Add($"Wave {wave}   /   {scroll.Name}   /   " + (paid ? $"+{scroll.Reward} Souls" : "Failed"));
    }
}

public static class VoyageDamage
{
    // Count actual HP lost after resistances, marks and the remaining-health cap.
    public static void StrikeFrom(this IFlatDamageTarget target, WeaponKind source, float amount, bool? critical = null)
    {
        var log = WaveManager.Instance?.Run?.Log;
        float before = target.CurrentHealth;
        if (critical.HasValue) target.TakeDamage(amount, critical.Value);
        else target.TakeFlatDamage(amount);
        log?.RecordDamage(source, before - Mathf.Max(0, target.CurrentHealth), Time.time);
    }
}
