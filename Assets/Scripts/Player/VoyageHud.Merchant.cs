using UnityEngine;
using UnityEngine.UI;

public sealed partial class VoyageHud
{
    // Display samples until the wave offer generator and transactions are available.
    private static readonly (string name, string kind, string detail, int price)[] Cargo =
    {
        ("Gold Chest", "Treasure", "Choose a stat card from the treasure inside.", 75),
        ("Repair Kit", "Service", "Restore lost hull health before the next wave.", 20),
        ("Sea Tonic", "Consumable", "Regenerate health over time during the next wave.", 30),
        ("Tide Shield", "Consumable", "Block the first hit you take in the next wave.", 45),
        ("Powder Keg", "Consumable", "Boost weapon damage for the next wave.", 35),
        ("Shark Hunter", "Contract", "Face a swarm of sharks for a bonus reward.", 50)
    };

    private static readonly Color32 Brass = new(255, 213, 122, 255);
    private static readonly Color32 Rust = new(139, 43, 26, 255);
    private MerchantShip merchantShip;
    private RectTransform shopTarget, shop;
    private Text shopGold, shopWave, itemTitle, itemType, itemInfo, itemPrice;
    private RawImage itemIcon;
    private readonly RectTransform[] highlights = new RectTransform[Cargo.Length];
    private float seaSpeed;
    private int selectedItem;

    private void AttachMerchant()
    {
        merchantShip = new GameObject("Pirate Merchant").AddComponent<MerchantShip>();
        merchantShip.Initialize(player.GetComponent<SpriteRenderer>());
        var canvas = player.levelText.canvas.rootCanvas.transform;
        var target = Block(canvas, "Visit merchant", 0, 0, 326, 350, Color.clear);
        shopTarget = target.rectTransform;
        var tag = WoodButton(shopTarget, "Shop sign", 0, 139, 173, 68);
        tag.raycastTarget = false;
        CoinIcon(tag.transform, -44, 0, 41);
        ShopLabel(tag.transform, "Shop", 23, 0, 81, 46, 34, Brass);
        Bind(target, OpenShop);
        shopTarget.gameObject.SetActive(false);
    }

    private void UpdateMerchant(WaveManager manager)
    {
        bool ready = manager && manager.Preparation.Active;
        if (shop && shop.gameObject.activeSelf)
        {
            if (!ready || !manager.Preparation.Shopping || Input.GetKeyDown(KeyCode.Escape))
                CloseShop();
            return;
        }

        bool visible = ready && !manager.Preparation.Shopping && Time.timeScale > 0;
        if (!visible)
        {
            if (shopTarget && shopTarget.gameObject.activeSelf) shopTarget.gameObject.SetActive(false);
            if (merchantShip && merchantShip.gameObject.activeSelf) merchantShip.gameObject.SetActive(false);
            return;
        }

        if (!merchantShip) AttachMerchant();
        if (!shopTarget.gameObject.activeSelf)
        {
            merchantShip.gameObject.SetActive(true);
            shopTarget.gameObject.SetActive(true);
        }
        var canvas = player.levelText.canvas.rootCanvas;
        var point = merchantShip.Sail(Camera.main, WavePreparation.Duration - manager.Preparation.Remaining);
        var parent = (RectTransform)canvas.transform;
        shopTarget.anchoredPosition = new Vector2((point.x - .5f) * parent.rect.width,
            (point.y - .5f) * parent.rect.height + 120);
    }

    private void OpenShop()
    {
        var manager = WaveManager.Instance;
        if (!manager || !manager.Preparation.Active || manager.Preparation.Shopping || Time.timeScale <= 0) return;
        if (!shop) BuildShop();
        shopGold.text = manager.Run.Gold.Balance.ToString();
        shopWave.text = $"Wave {manager.currentWave + 2}   •   Countdown paused";
        SelectItem(selectedItem);
        shop.gameObject.SetActive(true);
        shop.SetAsLastSibling();
        shopTarget.gameObject.SetActive(false);
        manager.Preparation.SetShopping(true);
        seaSpeed = Time.timeScale;
        Time.timeScale = 0;
        VoyageSounds.Current?.MenuClick();
    }

    private void CloseShop()
    {
        if (!shop || !shop.gameObject.activeSelf) return;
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
        shop.anchorMin = Vector2.zero;
        shop.anchorMax = Vector2.one;
        var board = Block(shop, "Trading post", 0, 0, 1368, 813, Color.white);
        board.texture = Resources.Load<Texture2D>("Merchant/Timber");
        var root = board.rectTransform;
        Block(root, "Galleon", -529, 285, 172, 134, Color.white).texture = merchantShip.Art;
        ShopLabel(root, "Pirate Merchant", 0, 302, 770, 100, 79, Brass);
        shopWave = ShopLabel(root, "Next wave", 0, 235, 640, 52, 33, Cream);
        var purse = WoodButton(root, "Voyage gold", 509, 285, 215, 83);
        CoinIcon(purse.transform, -59, 0, 55);
        shopGold = ShopLabel(purse.transform, "Gold", 28, 0, 117, 52, 32, Brass);
        shopGold.font = pixelFont;
        Block(root, "Brass rule", 0, 192, 1208, 3, new Color32(208, 126, 67, 255));
        var atlas = Resources.Load<Texture2D>("Merchant/Goods");
        for (int j = 0; j < Cargo.Length; j++)
        {
            int index = j;
            float x = -491 + j % 3 * 244, y = 52 - j / 3 * 240;
            var slot = WoodButton(root, Cargo[j].name, x, y, 229, 226);
            slot.pixelsPerUnitMultiplier = .27f;
            Bind(slot, () => { SelectItem(index); VoyageSounds.Current?.MenuClick(); });
            SpriteIcon(slot.transform, atlas, j, 0, 39, 101);
            ShopLabel(slot.transform, Cargo[j].name, 0, -26, 194, 44, 33, Cream);
            CoinIcon(slot.transform, -29, -70, 32);
            ShopLabel(slot.transform, Cargo[j].price.ToString(), 17, -70, 59, 40, 31, Brass);
            var border = Block(slot.transform, "Selected", 0, 0, 0, 0, Color.clear).rectTransform;
            highlights[j] = border;
            foreach (int side in new[] { -1, 1 })
            foreach (int edge in new[] { -1, 1 })
            {
                Block(border, "Corner", side * 99, edge * 112, 33, 6, Brass);
                Block(border, "Corner", side * 114, edge * 97, 6, 35, Brass);
            }
        }

        var page = Paper(root, 379, -63, 493, 466);
        page.pixelsPerUnitMultiplier = .48f;
        var sheet = page.transform;
        itemType = ShopLabel(sheet, "Type", 0, 176, 340, 42, 27, Rust);
        itemIcon = SpriteIcon(sheet, atlas, 0, 0, 88, 132);
        itemTitle = ShopLabel(sheet, "Item", 0, -8, 406, 69, 51, Ink);
        itemInfo = ShopLabel(sheet, "Description", 0, -83, 375, 92, 33, Ink);
        Block(sheet, "Rule", 0, -141, 327, 3, new Color32(161, 88, 41, 195));
        CoinIcon(sheet, -39, -176, 46);
        itemPrice = ShopLabel(sheet, "Price", 24, -176, 75, 58, 42, Rust);
        ShopLabel(root, "Preview only  •  Select an item to inspect it", -250, -338, 720, 49, 28, Cream);
        var leave = WoodButton(root, "Leave shop", 379, -338, 292, 68);
        ShopLabel(leave.transform, "Return to sea", 0, 0, 238, 50, 34, Brass);
        Bind(leave, CloseShop);
    }

    private void SelectItem(int index)
    {
        selectedItem = index;
        for (int i = 0; i < highlights.Length; i++)
            highlights[i].gameObject.SetActive(i == index);
        var product = Cargo[index];
        itemTitle.text = product.name;
        itemType.text = product.kind.ToUpperInvariant();
        itemInfo.text = product.detail;
        itemPrice.text = product.price.ToString();
        itemIcon.uvRect = new Rect(index / 6f, 0, 1f / 6, 1);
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
