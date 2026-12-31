using UnityEngine;
using UnityEngine.UI;

public sealed partial class VoyageHud
{
    private static readonly Color32 Brass = new(255, 213, 122, 255);
    private static readonly Color32 Rust = new(139, 43, 26, 255);
    private readonly MerchantShip[] visitors = new MerchantShip[3];
    private readonly RectTransform[] visitButtons = new RectTransform[3];
    private readonly RectTransform[] highlights = new RectTransform[VoyageMarket.Slots];
    private readonly Text[] names = new Text[VoyageMarket.Slots], prices = new Text[VoyageMarket.Slots];
    private readonly RawImage[] symbols = new RawImage[VoyageMarket.Slots];
    private RectTransform shop;
    private RawImage portrait, itemIcon, currency;
    private Texture2D goods, itemAtlas;
    // ItemIcons.png is a 13 x 9 grid, ordered left to right from the top.
    private const int ContractStart = 97, SupplyStart = 107, RelicStart = 111;
    private static int ItemIndex(MerchantItem item) => System.Array.IndexOf(MerchantItem.Catalog, item);

    private void SetItemIcon(RawImage image, int index)
    {
        if (!itemAtlas) itemAtlas = Resources.Load<Texture2D>("Merchant/ItemIcons");
        image.texture = itemAtlas;
        image.uvRect = new Rect(index % 13 / 13f, (8 - index / 13) / 9f, 1f / 13, 1f / 9);
        image.color = Color.white;
    }
    private Text shopTitle, shopGold, shopWave, itemTitle, itemType, itemInfo, actionLabel, hint;
    private UnityEngine.UI.Button action;
    private readonly UnityEngine.UI.Button[] tradeButtons = new UnityEngine.UI.Button[3];
    private readonly Text[] tradeLabels = new Text[3];
    private readonly UnityEngine.UI.Button[] cards = new UnityEngine.UI.Button[VoyageMarket.Slots];
    private bool selling;
    private int pageStart;
    private float saleCooldown;
    private float seaSpeed;
    private int selectedItem;
    private bool hunting;
    private Image keepScroll;
    private Text keepLabel;
    private Text bountyProgress;
    private int shownKills = -1;
    private VoyageMarket market;
    private bool browsingChests, awaitingCard;
    private CanvasGroup shopGroup;
    private RectTransform chestRow;
    private Image chestTab;
    private UnityEngine.UI.Button equipButton;
    private Text equipLabel;
    private readonly VoyageChest[] chests = { VoyageChest.Wood, VoyageChest.Iron, VoyageChest.Gold, VoyageChest.Legendary };
    private readonly Text[] chestPrices = new Text[4];
    private readonly Image[] chestSlots = new Image[4];

    private void AttachVisitor(int index)
    {
        var role = (MerchantShip.Role)index;
        bool hunter = role == MerchantShip.Role.Hunters;
        bool supplier = role == MerchantShip.Role.Supplies;
        string title = hunter ? "Bounty Hunters" : supplier ? "Ship supplies" : "Pirate Merchant";
        var ship = new GameObject(title).AddComponent<MerchantShip>();
        ship.Initialize(player.GetComponent<SpriteRenderer>(), role);
        visitors[index] = ship;
        var canvas = player.levelText.canvas.rootCanvas.transform;
        var target = Block(canvas, hunter ? "Visit hunters" : supplier ? "Visit supplies" : "Visit merchant",
            0, 0, supplier ? 233 : 326, supplier ? 248 : 350, Color.clear);
        visitButtons[index] = target.rectTransform;
        var tag = WoodButton(target.transform, "Sign", 0, supplier ? 89 : 139, hunter ? 266 : supplier ? 218 : 173, 68);
        if (hunter) SpriteIcon(tag.transform, goods, 5, -91, 0, 42);
        else if (supplier) SpriteIcon(tag.transform, goods, 2, -69, 0, 42);
        else CoinIcon(tag.transform, -44, 0, 41);
        ShopLabel(tag.transform, hunter ? title : supplier ? "Supplies" : "Shop", 23, 0,
            hunter ? 183 : supplier ? 132 : 81, 46, 34, Brass);
        Bind(target, () => OpenShop(role));
    }

    private void HideVisitors()
    {
        foreach (var ship in visitors) if (ship && ship.gameObject.activeSelf) ship.gameObject.SetActive(false);
        foreach (var target in visitButtons) if (target && target.gameObject.activeSelf) target.gameObject.SetActive(false);
    }

    private void UpdateMerchant(WaveManager manager)
    {
        var horde = manager ? manager.Horde : null;
        if (horde == null)
        {
            if (bountyProgress) bountyProgress.gameObject.SetActive(false);
            shownKills = -1;
        }
        else if (shownKills != horde.Kills)
        {
            if (!bountyProgress)
            {
                var canvas = player.levelText.canvas.rootCanvas.transform;
                bountyProgress = ShopLabel(canvas, "Bounty progress", 0, 0, 750, 56, 32, Brass);
                var rect = bountyProgress.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                rect.anchoredPosition = new Vector2(0, -58);
                bountyProgress.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
                bountyProgress.raycastTarget = false;
            }
            shownKills = horde.Kills;
            bountyProgress.gameObject.SetActive(true);
            bountyProgress.text = $"{horde.Scroll.Name}    {shownKills} / {horde.Scroll.Count}    •    +{horde.Scroll.Reward} Souls";
        }
        var timer = manager ? manager.Preparation : null;
        if (awaitingCard)
        {
            if (timer != null && timer.Shopping && manager.Run?.Market == market)
            {
                var selection = player.rewardSelection;
                shopGroup.alpha = selection.Choosing ? selection.ReturnProgress : 1;
                shopGroup.blocksRaycasts = !selection.Choosing;
                if (!shop.gameObject.activeSelf && shopGroup.alpha > 0)
                {
                    SelectItem(selectedItem);
                    shop.gameObject.SetActive(true);
                }
                awaitingCard = selection.Choosing;
                return;
            }
            awaitingCard = false;
        }
        if (shop && shop.gameObject.activeSelf)
        {
            if (timer == null || !timer.Shopping || Input.GetKeyDown(KeyCode.Escape)) CloseShop();
            return;
        }

        if (timer == null || (!timer.Active && !timer.Departing) || timer.Shopping || Time.timeScale == 0)
        {
            HideVisitors();
            return;
        }

        market = manager.Run.Market;
        if (!goods) goods = Resources.Load<Texture2D>("Merchant/Goods");
        var parent = (RectTransform)player.levelText.canvas.rootCanvas.transform;
        for (int i = 0; i < (market.CanHunt ? visitors.Length : visitors.Length - 1); i++)
        {
            if (!visitors[i]) AttachVisitor(i);
            var target = visitButtons[i];
            visitors[i].gameObject.SetActive(true);
            target.gameObject.SetActive(timer.Active);
            var point = visitors[i].Sail(Camera.main, timer);
            target.anchoredPosition = new Vector2((point.x - .5f) * parent.rect.width,
                (point.y - .5f) * parent.rect.height + (i == (int)MerchantShip.Role.Supplies ? 77 : 120));
        }
    }

    private void OpenShop(MerchantShip.Role role)
    {
        var manager = WaveManager.Instance;
        if (!manager || !manager.Preparation.Active || manager.Preparation.Shopping || Time.timeScale <= 0) return;
        if (!shop) BuildShop();
        shopGroup.alpha = 1;
        shopGroup.blocksRaycasts = true;
        hunting = role == MerchantShip.Role.Hunters;
        supplying = role == MerchantShip.Role.Supplies;
        selling = false;
        browsingChests = false;
        pageStart = 0;
        portrait.texture = visitors[(int)role].Art;
        shopTitle.text = hunting ? "Bounty Hunters" : "Pirate Merchant";
        shopWave.text = $"Wave {market.Wave}   •   Countdown paused";
        currency.texture = hunting ? VoyageTextures.Soul() : pixelIcons;
        currency.uvRect = hunting ? new Rect(0,0,1,1) : new Rect(1f / 7f,0,1f / 7f,1);
        SelectItem(hunting ? market.ActiveSlot : 0);
        shop.gameObject.SetActive(true);
        shop.SetAsLastSibling();
        foreach (var target in visitButtons) if (target) target.gameObject.SetActive(false);
        manager.Preparation.SetShopping(true);
        seaSpeed = Time.timeScale;
        Time.timeScale = 0;
        VoyageSounds.Current?.MenuClick();
    }

    private void CloseShop()
    {
        if (!shop || (!shop.gameObject.activeSelf && !awaitingCard)) return;
        awaitingCard = false;
        shop.gameObject.SetActive(false);
        var manager = WaveManager.Instance;
        if (manager) manager.Preparation.SetShopping(false);
        if (Time.timeScale == 0 && manager && manager.Run != null) Time.timeScale = seaSpeed;
        VoyageSounds.Current?.MenuClick();
    }

    private void BuildShop()
    {
        var canvas = player.levelText.canvas.rootCanvas.transform;
        var veil = Block(canvas, "Merchant shop", 0, 0, 0, 0, new Color32(7, 13, 30, 180));
        veil.raycastTarget = true;
        shop = veil.rectTransform;
        shopGroup = shop.gameObject.AddComponent<CanvasGroup>();
        shop.anchorMin = Vector2.zero;
        shop.anchorMax = Vector2.one;
        var board = Block(shop, "Trading post", 0, 0, 1368, 813, Color.white);
        board.texture = Resources.Load<Texture2D>("Merchant/Timber");
        var root = board.rectTransform;
        portrait = Block(root, "Galleon", -529, 285, 172, 134, Color.white);
        shopTitle = ShopLabel(root, "Merchant", 0, 302, 770, 100, 79, Brass);
        shopWave = ShopLabel(root, "Next wave", 0, 235, 640, 52, 33, Cream);
        var purse = WoodButton(root, "Balance", 509, 285, 215, 83);
        currency = Block(purse.transform, "Currency", -59, 0, 55, 55, Color.white);
        shopGold = ShopLabel(purse.transform, "Balance", 28, 0, 117, 52, 32, Brass);
        shopGold.font = pixelFont;

        var page = Paper(root, 0, 80, 1198, 222);
        page.pixelsPerUnitMultiplier = .48f;
        var sheet = page.transform;
        itemIcon = SpriteIcon(sheet, goods, 0, -485, 0, 134);
        itemType = ShopLabel(sheet, "Type", -73, 62, 654, 38, 27, Rust);
        itemTitle = ShopLabel(sheet, "Item", -73, 13, 654, 64, 51, Ink);
        itemInfo = ShopLabel(sheet, "Description", -73, -47, 654, 63, 32, Ink);
        var confirm = WoodButton(sheet, "Confirm", 411, 0, 274, 85);
        actionLabel = ShopLabel(confirm.transform, "Action label", 0, 0, 230, 52, 36, Brass);
        Bind(confirm, Confirm);
        action = confirm.GetComponent<UnityEngine.UI.Button>();

        for (int j = 0; j < VoyageMarket.Slots; j++)
        {
            int index = j;
            var slot = WoodButton(root, "Offer " + (j + 1), (j - 1) * 403, -166, 375, 221);
            Bind(slot, () => { SelectItem(index); VoyageSounds.Current?.MenuClick(); });
            cards[j] = slot.GetComponent<UnityEngine.UI.Button>();
            symbols[j] = SpriteIcon(slot.transform, goods, j, 0, 40, 96);
            names[j] = ShopLabel(slot.transform, "Offer", 0, -26, 330, 48, 37, Cream);
            prices[j] = ShopLabel(slot.transform, "Cost", 0, -69, 330, 42, 30, Brass);
            var border = Block(slot.transform, "Selected", 0, 0, 0, 0, Color.clear).rectTransform;
            highlights[j] = border;
            foreach (int side in new[] { -1, 1 })
            foreach (int edge in new[] { -1, 1 })
            {
                Block(border, "Corner", side * 173, edge * 109, 33, 6, Brass);
                Block(border, "Corner", side * 187, edge * 95, 6, 35, Brass);
            }
        }
        hint = ShopLabel(root, "Instructions", -283, -329, 626, 67, 27, Cream);
        keepScroll = WoodButton(root, "Keep scroll", 153, -329, 222, 73);
        keepLabel = ShopLabel(keepScroll.transform, "Keep", 0, 0, 193, 50, 29, Brass);
        Bind(keepScroll, () =>
        {
            var manager = WaveManager.Instance;
            if (!hunting || !manager || !manager.Preparation.Shopping || manager.Run?.Market != market) return;
            if (market.TryKeep(selectedItem)) VoyageSounds.Current?.MenuClick();
            SelectItem(selectedItem);
        });
        for (int i = 0; i < tradeButtons.Length; i++)
        {
            int index = i;
            var button = WoodButton(root, new[] { "Inventory", "Refresh", "Reserve" }[i],
                -489 + i * 216, -329, 212, 73);
            Bind(button, () => Trade(index));
            tradeButtons[i] = button.GetComponent<UnityEngine.UI.Button>();
            tradeLabels[i] = ShopLabel(button.transform, "Trade", 0, 0, 184, 49, 29, Brass);
        }
        var equip = WoodButton(root, "Fit gear", 159, -329, 212, 73);
        equipLabel = ShopLabel(equip.transform, "Equip", 0, 0, 182, 49, 30, Brass);
        Bind(equip, () =>
        {
            var manager = WaveManager.Instance;
            if (!selling || !manager || !manager.Preparation.Shopping || manager.Run?.Market != market) return;
            if (!market.TryEquip(pageStart + selectedItem, player.playerStats)) return;
            VoyageSounds.Current?.Purchase();
            SelectItem(selectedItem);
        });
        equipButton = equip.GetComponent<UnityEngine.UI.Button>();
        chestTab = WoodButton(root, "Chests", 159, -329, 212, 73);
        ShopLabel(chestTab.transform, "Chests", 0, 0, 170, 49, 32, Brass);
        Bind(chestTab, () => { browsingChests = true; SelectItem(0); VoyageSounds.Current?.MenuClick(); });
        chestRow = Block(root, "Chest shelf", 0, 0, 0, 0, Color.clear).rectTransform;
        var back = WoodButton(chestRow, "Back to shop", -456, -329, 276, 73);
        ShopLabel(back.transform, "Back to shop", 0, 0, 226, 49, 32, Brass);
        Bind(back, () => { browsingChests = false; SelectItem(0); VoyageSounds.Current?.MenuClick(); });
        ShopLabel(chestRow, "Choose one card per chest", -20, -329, 529, 50, 30, Cream);
        var atlas = Resources.Load<Texture2D>("Merchant/Chests");
        for (int i = 0; i < chests.Length; i++)
        {
            int index = i;
            var chest = chests[i];
            var slot = chestSlots[i] = WoodButton(chestRow, chest.Name + " stock", (i - 1.5f) * 302, -166, 285, 221);
            Bind(slot, () => { SelectItem(index); VoyageSounds.Current?.MenuClick(); });
            var icon = Block(slot.transform, "Chest icon", 0, 37, 132, 99, Color.white);
            icon.texture = atlas;
            icon.uvRect = new Rect(chest.Icon * .25f, 0, .25f, 1);
            ShopLabel(slot.transform, chest.Name, 0, -26, 241, 46, 36, Cream);
            chestPrices[i] = ShopLabel(slot.transform, "Price", 0, -69, 241, 42, 30, Brass);
        }
        BuildSupplies(root);
        var leave = WoodButton(root, "Leave shop", 431, -329, 309, 73);
        ShopLabel(leave.transform, "Return to sea", 0, 0, 249, 50, 34, Brass);
        Bind(leave, CloseShop);
    }

    private void Trade(int index)
    {
        var manager = WaveManager.Instance;
        if (hunting || !manager || !manager.Preparation.Shopping || manager.Run?.Market != market) return;
        if (index == 0)
        {
            selling = !selling && market.OwnedCount > 0;
            pageStart = 0;
        }
        else if (selling)
        {
            int next = pageStart + (index == 1 ? -1 : 1) * VoyageMarket.Slots;
            if (next < 0 || next >= market.OwnedCount) return;
            pageStart = next;
        }
        else if (index == 1)
        {
            if (!market.TryReroll(player.playerStats, player.rewardSelection.weaponUnlocks, manager.Run.Gold)) return;
        }
        else if (!market.TryReserve(selectedItem)) return;
        VoyageSounds.Current?.MenuClick();
        SelectItem(index == 2 && !selling ? selectedItem : 0);
    }

    private void Confirm()
    {
        var manager = WaveManager.Instance;
        if (!manager || !manager.Preparation.Shopping || manager.Run?.Market != market || awaitingCard) return;
        if (browsingChests)
        {
            if (player.rewardSelection.TryShowChest(chests[selectedItem]))
            {
                awaitingCard = true;
                shop.gameObject.SetActive(false);
            }
            else SelectItem(selectedItem);
            return;
        }
        // After a sale the same button can immediately target another upgrade.
        if (!hunting && Time.unscaledTime < saleCooldown) return;
        if (supplying)
        {
            if (manager.Run.Supplies.TryBuy((Supply)selectedItem, player.playerStats, manager.Run.Gold))
                VoyageSounds.Current?.Purchase();
            SelectItem(selectedItem);
            return;
        }
        bool success = hunting ? market.TryAccept(selectedItem)
                               : selling ? market.TrySell(pageStart + selectedItem, player.playerStats, manager.Run.Gold)
                               : market.TryBuy(selectedItem, player.playerStats, manager.Run.Gold);
        if (success) VoyageSounds.Current?.Purchase();
        if (selling && success)
        {
            saleCooldown = Time.unscaledTime + .35f;
            selling = market.OwnedCount > 0;
            if (pageStart >= market.OwnedCount) pageStart = Mathf.Max(0, pageStart - VoyageMarket.Slots);
            selectedItem = 0;
        }
        SelectItem(selectedItem);
    }

    private void SelectItem(int index)
    {
        selectedItem = index;
        var gold = WaveManager.Instance.Run.Gold;
        shopGold.text = (hunting ? CoinManager.instance.Souls.Balance : gold.Balance).ToString();
        hint.gameObject.SetActive(hunting);
        keepScroll.gameObject.SetActive(hunting);
        supplyRow.gameObject.SetActive(supplying);
        foreach (var button in tradeButtons) button.gameObject.SetActive(!hunting && !supplying && !browsingChests);
        equipButton.gameObject.SetActive(selling);
        chestTab.gameObject.SetActive(!hunting && !supplying && !selling && !browsingChests);
        chestRow.gameObject.SetActive(browsingChests);
        itemIcon.rectTransform.sizeDelta = new Vector2(134, browsingChests ? 101 : 134);
        if (browsingChests)
        {
            foreach (var card in cards) card.gameObject.SetActive(false);
            for (int i = 0; i < chestSlots.Length; i++)
            {
                chestSlots[i].color = i == index ? Brass : Color.white;
                chestPrices[i].text = $"{chests[i].PriceAt(market.Wave)} Gold";
            }
            var chest = chests[index];
            shopTitle.text = "Treasure chests";
            itemIcon.texture = Resources.Load<Texture2D>("Merchant/Chests");
            itemIcon.uvRect = new Rect(chest.Icon * .25f, 0, .25f, 1);
            itemIcon.color = Color.white;
            itemType.text = $"STAT CARD   /   WAVE {market.Wave}";
            itemTitle.text = chest.Name + " Chest";
            itemInfo.text = $"Every card is {chest.Minimum} or better.";
            bool available = player.rewardSelection.HasChoices(chest);
            int cost = chest.PriceAt(market.Wave);
            action.interactable = available && gold.Balance >= cost;
            actionLabel.text = !available ? "No cards" : action.interactable ? $"Buy for {cost}" : "Not enough gold";
            return;
        }
        if (supplying)
        {
            foreach (var card in cards) card.gameObject.SetActive(false);
            ShowSupply((Supply)index);
            return;
        }
        if (!hunting)
        {
            shopTitle.text = selling ? "Equipment" : "Pirate Merchant";
            shopWave.text = selling
                ? $"One fit per slot   •   Page {pageStart / VoyageMarket.Slots + 1} of {(market.OwnedCount - 1) / VoyageMarket.Slots + 1}"
                : $"Wave {market.Wave}   •   Countdown paused";
            tradeLabels[0].text = selling ? "Back to shop" : $"Gear ({market.OwnedCount})";
            tradeLabels[1].text = selling ? "Previous" : $"Reroll   {market.RerollCost} Gold";
            tradeLabels[2].text = selling ? "Next" : market.Reserved == index ? "Release" :
                market.Wave == WaveManager.Instance.waves.Count ? "Hold" : $"Hold for wave {market.Wave + 1}";
            tradeButtons[0].interactable = market.OwnedCount > 0;
            tradeButtons[1].interactable = selling ? pageStart > 0 : gold.Balance >= market.RerollCost;
            tradeButtons[2].interactable = selling ? pageStart + VoyageMarket.Slots < market.OwnedCount : !market.Sold(index);
            for (int i = 0; i < tradeLabels.Length; i++)
                tradeLabels[i].color = tradeButtons[i].interactable ? Brass : new Color32(178, 155, 133, 255);
        }
        for (int i = 0; i < VoyageMarket.Slots; i++)
        {
            bool visible = !selling || pageStart + i < market.OwnedCount;
            cards[i].gameObject.SetActive(visible);
            if (!visible) continue;
            highlights[i].gameObject.SetActive(i == index);
            var item = selling ? market.Owned(pageStart + i) : market.Item(i);
            var scroll = market.Scroll(i);
            names[i].text = hunting ? scroll.Name : item.Name;
            prices[i].text = hunting
                ? (scroll == market.Contract ? "Accepted" : $"+{scroll.Reward} Souls")
                : selling ? (market.EquippedIndex(item.Slot) == pageStart + i ? "Equipped  •  " : "") + item.Slot : market.Sold(i) ? "Sold"
                : market.Reserved == i ? $"Held   •   {item.Price} Gold" : $"{item.Price} Gold";
            if (!hunting && (selling || !market.Sold(i)))
            {
                var after = selling ? market.Without(pageStart + i) : market.Ammunition | item.Modifier;
                var combo = WaveManager.Instance.Run.Log.Preview(after);
                if (combo.Length > 0) prices[i].text = combo + (selling ? "" : $"   •   {item.Price} Gold");
            }
            SetItemIcon(symbols[i], hunting
                ? ContractStart + System.Array.IndexOf(BountyScroll.All, scroll)
                : ItemIndex(item));
        }

        itemIcon.texture = symbols[index].texture;
        itemIcon.uvRect = symbols[index].uvRect;
        itemIcon.color = symbols[index].color;
        itemTitle.text = names[index].text;
        if (hunting)
        {
            var scroll = market.Scroll(index);
            itemType.text = $"{scroll.Risk}    /    +{scroll.Reward} Souls";
            itemInfo.text = $"Defeat {scroll.Count} {scroll.Enemy}   •   Up to {scroll.Limit} at once";
            action.interactable = market.Contract == null;
            actionLabel.text = action.interactable ? "Activate" : scroll == market.Contract ? "Accepted" : "Locked";
            keepScroll.gameObject.SetActive(market.Wave < 29);
            keepScroll.GetComponent<UnityEngine.UI.Button>().interactable = market.Saved == null && market.Contract == null;
            keepLabel.text = market.Saved == scroll ? "Kept" : market.Saved != null ? "Slot full" : "Keep";
            hint.text = market.Contract != null ? $"{market.Contract.Name} active for wave {market.Wave}" :
                market.Saved != null ? $"{market.Saved.Name} kept through wave {market.ExpiresAfter}" :
                market.Wave >= 29 ? "Last hunt   •   Activate one free contract." :
                "Activate one for free or keep it for the next hunt.";
        }
        else if (selling)
        {
            var item = market.Owned(pageStart + index);
            int current = market.EquippedIndex(item.Slot);
            bool active = current == pageStart + index;
            string status = active ? "Equipped" : current < 0 ? "Empty" : "Replaces " + market.Owned(current).Name;
            itemType.text = $"{item.Slot}   /   {status}";
            itemInfo.text = $"{item.Description}\nFit bonus   •   {item.Fitting.label}";
            equipButton.interactable = !active;
            equipLabel.text = active ? "Equipped" : current < 0 ? "Equip" : "Replace";
            action.interactable = true;
            actionLabel.text = $"Sell for {item.Price / 2}";
        }
        else
        {
            var item = market.Item(index);
            itemType.text = $"{item.Category.ToUpperInvariant()}   /   {item.Slot}";
            itemInfo.text = item.Description;
            bool available = !market.Sold(index) && item.CanApply(player.playerStats);
            action.interactable = available && gold.Balance >= item.Price;
            actionLabel.text = market.Sold(index) ? "Sold" : !available ? "Maxed" :
                action.interactable ? $"Buy for {item.Price}" : "Not enough gold";
        }
    }

    private static void Bind(Graphic target, UnityEngine.Events.UnityAction click)
    {
        target.raycastTarget = true;
        var button = target.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = target;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color32(255, 218, 151, 255);
        colors.pressedColor = new Color32(168, 144, 115, 255);
        colors.fadeDuration = .07f;
        button.colors = colors;
        button.onClick.AddListener(click);
    }

    private UnityEngine.UI.Image WoodButton(Transform parent, string title, float x, float y, float w, float h)
    {
        var wood = Paper(parent, x, y, w, h);
        wood.name = title;
        wood.sprite = frame;
        wood.pixelsPerUnitMultiplier = .36f;
        return wood;
    }

    private Text ShopLabel(Transform parent, string text, float x, float y, float w, float h, int size, Color color)
    {
        var label = Caption(parent, text, x, y, w, h, size);
        label.text = text;
        label.color = color;
        return label;
    }

    private void CoinIcon(Transform parent, float x, float y, float size)
    {
        var coin = Block(parent, "Gold", x, y, size, size, Color.white);
        coin.texture = pixelIcons;
        coin.uvRect = new Rect(1f / 7f, 0, 1f / 7f, 1);
    }

    private static RawImage SpriteIcon(Transform parent, Texture2D atlas, int index, float x, float y, float size)
    {
        var icon = Block(parent, "Cargo", x, y, size, size, Color.white);
        icon.texture = atlas;
        icon.uvRect = new Rect(index / 6f, 0, 1f / 6, 1);
        return icon;
    }
}
