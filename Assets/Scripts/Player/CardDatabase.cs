using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CardDatabase", menuName = "ScriptableObjects/CardDatabase", order = 1)]
public class CardDatabase : ScriptableObject
{
    public List<Card> allCards = new List<Card>();

    public List<Card> GetRandomCards(int count, float luck, WeaponUnlocks unlocks, checkboxCtrl toggles, PlayerStats stats)
    {
        var pool = allCards.FindAll(card => card != null && IsAvailable(card, unlocks, toggles, stats));
        var rewards = new List<Card>();
        int weaponCount = (unlocks.isHandCannonUnlocked && toggles.HandCannon.isOn ? 1 : 0)
            + (unlocks.isDoubleCannonUnlocked && toggles.DoubleCannon.isOn ? 1 : 0)
            + (unlocks.isBarrelUnlocked && toggles.Barrel.isOn ? 1 : 0);
        while (rewards.Count < count && pool.Count > 0)
        {
            CardRarity rarity = RollRarity(luck);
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

    private static bool IsAvailable(Card card, WeaponUnlocks unlocks, checkboxCtrl toggles, PlayerStats stats)
    {
        if ((card.cardName == "Rabbit's Paw" || card.cardName == "Lucky Pact") && stats.luck >= 1000f) return false;
        if (card.cardName == "Heavy Balls" && stats.HandCannonCriticalStrikeChance <= 0f) return false;
        if (card.cardName == "Fire balls" && stats.HandCannonCriticalStrikeChance >= 1f) return false;
        if (card.cardName == "Ship Destroyer" && stats.criticalStrikeChance <= 0f) return false;
        if (card.cardName == "Fine pipe" && stats.criticalStrikeChance >= 1f) return false;
        if (card.cardName == "Barrel Mania" && stats.barrelCooldown <= 0.5f) return false;

        switch (card.category)
        {
            case CardCategory.OverallStats:
                return true;
            case CardCategory.HandCannon:
                return unlocks.isHandCannonUnlocked && toggles.HandCannon.isOn;
            case CardCategory.DoubleCannon:
                return unlocks.isDoubleCannonUnlocked && toggles.DoubleCannon.isOn;
            case CardCategory.Barrel:
                return unlocks.isBarrelUnlocked && toggles.Barrel.isOn;
            default:
                return false;
        }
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
