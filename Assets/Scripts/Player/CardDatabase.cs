using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CardDatabase", menuName = "ScriptableObjects/CardDatabase", order = 1)]
public class CardDatabase : ScriptableObject
{
    public List<Card> allCards = new List<Card>();

    public List<Card> GetRandomCards(int count, float luck, WeaponUnlocks unlocks, checkboxCtrl toggles,
        PlayerStats stats, CardRarity minimum = CardRarity.Common)
    {
        // Filter before splitting by weapon so every fallback respects the chest guarantee.
        var pool = allCards.FindAll(card => IsAvailable(card, unlocks, toggles, stats, minimum));
        var rewards = new List<Card>();
        var weights = VoyageLuck.CardWeights(minimum, luck);
        int weaponCount = 0;
        foreach (var type in new[] { CardCategory.HandCannon, CardCategory.DoubleCannon, CardCategory.Barrel, CardCategory.Musketeers })
            if (Equipped(type, unlocks, toggles)) weaponCount++;
        while (rewards.Count < count && pool.Count > 0)
        {
            var candidates = pool;
            if (weaponCount > 1 && count >= 2 && rewards.Count < 2)
            {
                // Reserve one ship upgrade and one weapon option for mixed loadouts.
                bool shipUpgrade = rewards.Count == 0;
                var subset = pool.FindAll(card => (card.category == CardCategory.OverallStats) == shipUpgrade);
                if (subset.Count > 0) candidates = subset;
            }

            var rarity = RollRarity(candidates, weights);
            var choices = candidates.FindAll(card => card.rarity == rarity);

            var selected = choices[Random.Range(0, choices.Count)];
            rewards.Add(selected);
            pool.RemoveAll(card => card.cardName == selected.cardName);
        }
        return rewards;
    }

    public static bool IsAvailable(Card card, WeaponUnlocks unlocks, checkboxCtrl toggles, PlayerStats stats,
        CardRarity minimum = CardRarity.Common)
        => card && card.rarity >= minimum && (minimum != CardRarity.Legendary || !card.IsDemonic)
            && card.CanApply(stats) && Equipped(card.category, unlocks, toggles);

    public static bool Equipped(CardCategory category, WeaponUnlocks unlocks, checkboxCtrl toggles)
    {
        if (category == CardCategory.OverallStats) return true;
        if (category == CardCategory.Musketeers) return unlocks && unlocks.MusketeersActive;
        if (!unlocks || !toggles) return false;
        return category switch
        {
            CardCategory.HandCannon => unlocks.isHandCannonUnlocked && toggles.HandCannon && toggles.HandCannon.isOn,
            CardCategory.DoubleCannon => unlocks.isDoubleCannonUnlocked && toggles.DoubleCannon && toggles.DoubleCannon.isOn,
            CardCategory.Barrel => unlocks.isBarrelUnlocked && toggles.Barrel && toggles.Barrel.isOn,
            _ => false
        };
    }

    private static CardRarity RollRarity(List<Card> candidates, Vector4 weights)
    {
        // Each eligible rarity receives its weight once, regardless of how many cards it has.
        Vector4 available = Vector4.zero;
        foreach (var card in candidates) available[(int)card.rarity] = weights[(int)card.rarity];
        float roll = Random.value * (available.x + available.y + available.z + available.w);
        var last = candidates[0].rarity;
        for (int i = 0; i < 4; i++)
        {
            if (available[i] <= 0) continue;
            last = (CardRarity)i;
            roll -= available[i];
            if (roll < 0) return last;
        }
        return last; // Random.value can equal 1.
    }
}
