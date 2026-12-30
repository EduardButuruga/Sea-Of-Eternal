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
        var pool = allCards.FindAll(card => card && card.rarity >= minimum && IsAvailable(card, unlocks, toggles, stats));
        var rewards = new List<Card>();
        int weaponCount = 0;
        foreach (var type in new[] { CardCategory.HandCannon, CardCategory.DoubleCannon, CardCategory.Barrel })
            if (Equipped(type, unlocks, toggles)) weaponCount++;
        while (rewards.Count < count && pool.Count > 0)
        {
            CardRarity rarity = RollRarity(luck);
            if (rarity < minimum) rarity = minimum;
            var candidates = pool;
            if (weaponCount > 1 && count >= 2 && rewards.Count < 2)
            {
                // Reserve one ship upgrade and one weapon option for mixed loadouts.
                bool shipUpgrade = rewards.Count == 0;
                var subset = pool.FindAll(card => (card.category == CardCategory.OverallStats) == shipUpgrade);
                if (subset.Count > 0) candidates = subset;
            }

            var choices = candidates.FindAll(card => card.rarity == rarity);
            if (choices.Count == 0) choices = candidates;

            var selected = choices[Random.Range(0, choices.Count)];
            rewards.Add(selected);
            pool.RemoveAll(card => card.cardName == selected.cardName);
        }
        return rewards;
    }

    public static bool IsAvailable(Card card, WeaponUnlocks unlocks, checkboxCtrl toggles, PlayerStats stats)
        => card && card.CanApply(stats) && Equipped(card.category, unlocks, toggles);

    private static bool Equipped(CardCategory category, WeaponUnlocks unlocks, checkboxCtrl toggles)
    {
        if (category == CardCategory.OverallStats) return true;
        if (!unlocks || !toggles) return false;
        return category switch
        {
            CardCategory.HandCannon => unlocks.isHandCannonUnlocked && toggles.HandCannon && toggles.HandCannon.isOn,
            CardCategory.DoubleCannon => unlocks.isDoubleCannonUnlocked && toggles.DoubleCannon && toggles.DoubleCannon.isOn,
            CardCategory.Barrel => unlocks.isBarrelUnlocked && toggles.Barrel && toggles.Barrel.isOn,
            _ => false
        };
    }

    private static CardRarity RollRarity(float luck)
    {
        luck = Mathf.Clamp(luck, 0f, 1000f);
        float common = 0.70f - luck * 0.00069f;
        float rare = 0.25f - luck * 0.00021f;
        float epic = 0.04f + luck * 0.00021f;
        float roll = Random.value;
        if (roll < common) return CardRarity.Common;
        if (roll < common + rare) return CardRarity.Rare;
        if (roll < common + rare + epic) return CardRarity.Epic;
        return CardRarity.Legendary;
    }
}
