using UnityEngine;
using UnityEngine.UI;

public sealed partial class VoyageHud
{
    private bool supplying;
    private RectTransform supplyRow;
    private readonly Text[] supplyPrices = new Text[VoyageSupplies.Catalog.Length];
    private readonly Text[] timers = new Text[VoyageSupplies.Catalog.Length];
    private readonly int[] lastSeconds = new int[VoyageSupplies.Catalog.Length];

    private void BuildSupplies(RectTransform root)
    {
        supplyRow = Block(root, "Supplies shelf", 0, 0, 0, 0, Color.clear).rectTransform;
        ShopLabel(supplyRow, "One of each per wave   •   Effects start in combat", -180, -329, 805, 48, 31, Cream);
        for (int i = 0; i < supplyPrices.Length; i++)
        {
            int index = i;
            var product = VoyageSupplies.Catalog[i];
            var card = WoodButton(supplyRow, "Supply " + i, (i - 1.5f) * 302, -166, 285, 221);
            Bind(card, () => { SelectItem(index); VoyageSounds.Current?.MenuClick(); });
            SpriteIcon(card.transform, goods, product.icon, 0, 42, 94);
            ShopLabel(card.transform, product.name, 0, -26, 241, 46, 36, Cream);
            supplyPrices[i] = ShopLabel(card.transform, "Cost", 0, -69, 241, 42, 30, Brass);
        }
    }

    private void ShowSupply(Supply supply)
    {
        var run = WaveManager.Instance.Run;
        var stats = player.playerStats;
        var product = VoyageSupplies.Catalog[(int)supply];
        shopTitle.text = "Ship supplies";
        shopWave.text = $"Wave {market.Wave}   •   Hull {stats.currentHealth} / {stats.maxHealth} HP";
        for (int i = 0; i < supplyPrices.Length; i++)
        {
            var price = supplyPrices[i];
            price.transform.parent.GetComponent<Image>().color = i == (int)supply ? Brass : Color.white;
            price.text = run.Supplies.Purchased((Supply)i) ? (i == 0 ? "Repaired" : "Ready")
                : $"{VoyageSupplies.Catalog[i].cost} Gold";
        }
        itemIcon.texture = goods;
        itemIcon.uvRect = new Rect(product.icon / 6f, 0, 1f / 6f, 1);
        itemIcon.color = Color.white;
        itemTitle.text = product.name;
        itemType.text = supply == Supply.Repair ? "INSTANT" : $"WAVE {market.Wave}   •   {product.seconds} SECONDS";
        itemInfo.text = supply switch
        {
            Supply.Repair => $"Repair up to {VoyageSupplies.RepairPercent}% of max HP immediately.",
            Supply.Regeneration => $"Restore {VoyageSupplies.HealingPerSecond} HP each second.",
            Supply.Fury => $"+{VoyageSupplies.FuryPercent}% damage for cannons and barrels.",
            _ => "Block all incoming damage."
        };
        bool bought = run.Supplies.Purchased(supply);
        bool full = supply == Supply.Repair && stats.currentHealth >= stats.maxHealth;
        action.interactable = !bought && !full && run.Gold.Balance >= product.cost;
        actionLabel.text = bought ? supplyPrices[(int)supply].text : full ? "Hull full" :
            action.interactable ? $"Buy for {product.cost}" : "Not enough gold";
    }

    private void UpdateSupplyTimers(VoyageSupplies supplies)
    {
        int position = 0;
        for (int i = 1; i < timers.Length; i++)
        {
            int seconds = Mathf.CeilToInt(supplies?.Remaining((Supply)i) ?? 0);
            if (seconds == 0 && lastSeconds[i] == 0) continue;
            if (!timers[i])
            {
                var panel = WoodButton(transform, "Timed supply", 0, 0, 124, 62);
                SpriteIcon(panel.transform, goods, VoyageSupplies.Catalog[i].icon, -27, 0, 36);
                timers[i] = ShopLabel(panel.transform, "Time", 20, 0, 57, 38, 27, Brass);
            }
            var root = (RectTransform)timers[i].transform.parent;
            if (lastSeconds[i] != seconds)
            {
                root.gameObject.SetActive(seconds > 0);
                timers[i].text = $"{seconds}s";
                lastSeconds[i] = seconds;
            }
            if (seconds > 0) root.anchoredPosition = new Vector2(-75 + 128 * position++, -156);
        }
    }
}
