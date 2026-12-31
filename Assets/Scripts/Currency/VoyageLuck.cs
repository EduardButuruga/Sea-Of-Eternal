using UnityEngine;

public static class VoyageLuck
{
    // Early points matter more. Hell Gambler can take luck below zero.
    private static float Influence(float luck)
    {
        luck = Mathf.Clamp(luck, -150f, 1000f);
        return luck < 0 ? luck / 150f : 1.25f * luck / (luck + 250f);
    }

    public static float GoldMultiplier(float luck) =>
        1f + Influence(luck) * (luck < 0 ? .25f : .5f);

    private static readonly float[] GoldRates = { .25f, .15f, .10f, .08f, .07f, .05f };

    public static int GoldDrop(int amount, float luck, float roll, int wave, bool boss = false, bool bounty = false)
    {
        if (amount <= 0) return 0;
        float chance = boss ? 1f : .35f;
        if (!boss && roll >= chance) return 0;
        int tier = Mathf.Clamp((wave - 1) / 5, 0, GoldRates.Length - 1);
        float rate = boss ? .5f : bounty ? .05f : GoldRates[tier];
        // Reuse the conditional roll for unbiased rounding, including rewards below one gold.
        float scaled = amount * rate * GoldMultiplier(luck) / chance;
        int whole = Mathf.FloorToInt(scaled);
        return whole + (roll / chance < scaled - whole ? 1 : 0);
    }

    // Relative weights in CardRarity order, before eligibility and duplicate filtering.
    public static Vector4 CardWeights(CardRarity minimum, float luck)
    {
        float influence = Influence(luck);
        return minimum switch
        {
            CardRarity.Common => influence < 0
                ? Vector4.Lerp(new(70, 25, 4, 1), new(80, 17, 2.5f, .5f), -influence)
                : Vector4.Lerp(new(70, 25, 4, 1), new(30, 42, 22, 6), influence),
            CardRarity.Rare => influence < 0
                ? Vector4.Lerp(new(0, 78, 18, 4), new(0, 86, 12, 2), -influence)
                : Vector4.Lerp(new(0, 78, 18, 4), new(0, 45, 40, 15), influence),
            CardRarity.Epic => new(0, 0, 85 - influence * (influence < 0 ? 5 : 30),
                15 + influence * (influence < 0 ? 5 : 30)),
            CardRarity.Legendary => new(0, 0, 0, 100),
            _ => throw new System.ArgumentOutOfRangeException(nameof(minimum))
        };
    }
}
