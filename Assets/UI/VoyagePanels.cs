using UnityEngine;
using UnityEngine.UI;

public sealed class VoyagePanels : MonoBehaviour
{
    [System.Serializable]
    private class Stat
    {
        public string label;
        public Emoji emoji;
        public Text value;
    }

    private enum Emoji
    {
        Damage, AttackSpeed, ShotSpeed, CriticalChance, CriticalDamage, ShotsPerSide,
        BlastRadius, Cooldown, LaunchSpeed, ReturnSpeed, Range, Luck, Armor, Regeneration, MaxHealth, MoveSpeed,
        XpMultiplier, DamageMultiplier, PickupRadius, Health
    }

    [System.Serializable]
    private class Upgrade
    {
        public int row;
        public Button button;
        public Text caption, cost;
        [System.NonSerialized] public Text current;
    }

    [System.Serializable]
    private class Panel
    {
        public string title;
        [Range(0, 6)] public int iconCell;
        public Image shortcut, stats;
        public Toggle cardSet;
        public Button unlock;
        [System.NonSerialized] public Text owned;
        [System.NonSerialized] public Text weaponName;
        [System.NonSerialized] public RawImage weaponIcon;
        public Text heading;
        public Image shop;
        public Text shopHeading;
        public Button close;
        public Stat[] rows;
        public Upgrade[] upgrades;
    }

    [SerializeField] private Sprite parchment;
    [SerializeField] private Font classicFont;
    [SerializeField] private Texture2D classicIcons;
    [SerializeField] private Texture2D icons, upgradeEmoji;
    [SerializeField] private Image armory;
    [SerializeField] private Button armoryClose;
    [SerializeField] private Text armoryBalance, armoryBack;
    [SerializeField] private RectTransform purse;
    [SerializeField] private Panel[] panels;

    private static readonly Color32 Ink = new(49, 23, 16, 255);
    private static readonly Color32 GreenInk = new(21, 76, 62, 255);
    private static readonly Color32 RedInk = new(128, 40, 25, 255);

    private void Awake()
    {
        // Keep shops above every shortcut, but leave the balance visible.
        foreach (var panel in panels)
            panel.shortcut.transform.SetSiblingIndex(purse.GetSiblingIndex());

        foreach (var panel in panels)
        {
            BuildStats(panel);
            BuildShop(panel);
            panel.shop.transform.SetSiblingIndex(purse.GetSiblingIndex());
        }
        BuildArmory();
    }

    private void DrawEmoji(Transform parent, Emoji symbol, float x, float y)
    {
        var image = New<RawImage>(parent, "Stat emoji");
        image.texture = upgradeEmoji;
        float cell = (float)upgradeEmoji.height / upgradeEmoji.width;
        image.uvRect = new Rect((int)symbol * cell, 0, cell, 1);
        Place(image.rectTransform, x, y, 48, 48);
    }

    private void BuildStats(Panel panel)
    {
        var key = panel.shortcut;
        float y = key.rectTransform.anchoredPosition.y;
        Place(key.rectTransform, 67, y, 100, 96, Vector2.up);
        var weapon = key.sprite;
        Frame(key, 1.15f);
        if (panel.iconCell == 0)
        {
            var captain = New<RawImage>(key.transform, "Captain");
            captain.texture = classicIcons;
            captain.uvRect = new Rect(0, 0, 1f / 3f, 1);
            Place(captain.rectTransform, 0, 11, 63, 63);
            var label = key.GetComponentInChildren<Text>(true);
            Print(label, "Stats", 0, -23, 84, 27, 24, Ink);
        }
        else
        {
            var image = New<Image>(key.transform, "Weapon");
            image.sprite = weapon;
            image.preserveAspect = true;
            Place(image.rectTransform, 0, 0, 82, 82);
        }

        int height = 114 + panel.rows.Length * 54;
        float center = Mathf.Clamp(y, -800 + height * .5f, -175 - height * .5f);
        var sheet = panel.stats;
        Place(sheet.rectTransform, 360, center, 470, height, Vector2.up);
        Frame(sheet, .83f);
        float top = height * .5f;
        Print(panel.heading, panel.title + " stats", 0, top - 45, 380, 48, 36, RedInk);
        Rule(sheet.transform, top - 73, 380);
        for (int i = 0; i < panel.rows.Length; i++)
        {
            var stat = panel.rows[i];
            float line = top - 105 - i * 54;
            DrawEmoji(sheet.transform, stat.emoji, -170, line);
            Label(sheet.transform, stat.label, -19, line, 232, 36, 27, Ink, TextAnchor.MiddleLeft);
            Print(stat.value, stat.value.text, 147, line, 100, 36, 28, GreenInk, TextAnchor.MiddleRight);
        }
    }

    private UnlockManager armorer;
    private Button crewBuy;
    private Toggle crewToggle;
    private RawImage crewIcon;
    private Text crewName, crewOwned;

    private void BuildCrewRow(Transform root, float y)
    {
        armorer = FindAnyObjectByType<UnlockManager>(FindObjectsInactive.Include);
        crewIcon = New<RawImage>(root, "Musketeer emblem");
        crewIcon.texture = MusketeerArt.Soldier.texture;
        Place(crewIcon.rectTransform, -360, y, 65, 65);
        crewName = Label(root, "???", -156, y, 304, 56, 34, Ink, TextAnchor.MiddleLeft);
        crewOwned = Label(root, "Owned", 304, y, 206, 54, 34, GreenInk);
        var image = New<Image>(root, "Unlock Musketeers");
        image.raycastTarget = true;
        crewBuy = image.gameObject.AddComponent<Button>();
        crewBuy.targetGraphic = image;
        ButtonStyle(crewBuy, 304, y, 210, 66);
        Label(image.transform, "Buy", -53, 0, 76, 46, 31, Ink);
        SoulIcon(image.transform, 4, 0, 38);
        Label(image.transform, UnlockManager.CrewPrice.ToString(), 59, 0, 72, 48, 30, Ink);
        crewBuy.onClick.AddListener(armorer.BuyCrew);

        var sample = System.Array.Find(panels, panel => panel.cardSet).cardSet;
        crewToggle = Instantiate(sample, root, false);
        crewToggle.name = "Equip Musketeers";
        crewToggle.group = null;
        crewToggle.onValueChanged = new Toggle.ToggleEvent();
        crewToggle.onValueChanged.AddListener(value => armorer.weaponUnlocks.equipMusketeers = value);
        Place((RectTransform)crewToggle.transform, 74, y, 80, 72);
        RefreshCrew();
    }

    private void RefreshCrew()
    {
        var weapons = armorer.weaponUnlocks;
        bool owned = weapons.isMusketeersUnlocked;
        crewBuy.gameObject.SetActive(!owned);
        crewOwned.enabled = crewIcon.enabled = owned;
        crewName.text = owned ? UnlockManager.CrewName : "???";
        crewToggle.gameObject.SetActive(owned);
        crewToggle.SetIsOnWithoutNotify(weapons.equipMusketeers);
    }

    private void BuildArmory()
    {
        var root = armory.rectTransform;
        root.SetSiblingIndex(purse.GetSiblingIndex());
        armory.sprite = null;
        armory.color = new Color32(5, 13, 30, 196);
        var sheet = New<Image>(root, "Armory parchment");
        sheet.transform.SetAsFirstSibling();
        Place(sheet.rectTransform, 0, 0, 960, 704);
        Frame(sheet, .51f);
        Icon(root, 0, -367, 263, 94);
        Label(root, "Weapon shop", 0, 261, 500, 80, 56, RedInk);
        Rule(root, 205, 804);

        var wallet = armoryBalance.transform.parent.GetComponent<Image>();
        wallet.enabled = false;
        Place(wallet.rectTransform, 324, 261, 176, 60);
        SoulIcon(wallet.transform, -60, 0, 52);
        Print(armoryBalance, armoryBalance.text, 28, 0, 126, 54, 35, Ink);

        Label(root, "Weapon", -237, 167, 320, 42, 31, RedInk, TextAnchor.MiddleLeft);
        Label(root, "Equip weapon", 74, 167, 238, 42, 31, RedInk);
        Label(root, "Unlock", 304, 167, 200, 42, 31, RedInk);

        float y = 104;
        foreach (var panel in panels)
        {
            if (!panel.unlock) continue;
            var weapon = panel.unlock.transform.parent.GetComponent<Image>();
            weapon.enabled = false;
            Place(weapon.rectTransform, 0, y, 810, 72);
            var price = weapon.GetComponentInChildren<Text>(true);
            panel.weaponIcon = Icon(weapon.transform, panel.iconCell, -360, 0, 68);
            panel.weaponName = Label(weapon.transform, "???", -156, 0, 304, 56, 34, Ink, TextAnchor.MiddleLeft);

            var toggle = panel.cardSet;
            Place((RectTransform)toggle.transform, 74, y, 80, 72);
            toggle.GetComponentInChildren<Text>(true).enabled = false;
            var box = toggle.targetGraphic.GetComponent<Image>();
            Place(box.rectTransform, 0, 0, 50, 50);
            box.color = new Color32(236, 177, 108, 255);
            toggle.graphic.color = GreenInk;
            Place(toggle.graphic.rectTransform, 0, 0, 46, 46);

            ButtonStyle(panel.unlock, 304, 0, 210, 66);
            price.transform.SetParent(panel.unlock.transform, false);
            Print(price, price.text, 59, 0, 72, 48, 30, Ink);
            Label(panel.unlock.transform, "Buy", -53, 0, 76, 46, 31, Ink);
            SoulIcon(panel.unlock.transform, 4, 0, 38);
            panel.owned = Label(weapon.transform, "Owned", 304, 0, 206, 54, 34, GreenInk);
            RefreshWeapon(panel);
            y -= 72;
        }
        BuildCrewRow(root, y);
        Rule(root, -221, 804);
        ButtonStyle(armoryClose, 0, -275, 242, 68);
        armoryBack.transform.SetParent(armoryClose.transform, false);
        Print(armoryBack, "Back", 0, 0, 180, 51, 35, RedInk);
    }

    private void BuildShop(Panel panel)
    {
        var root = panel.shop.rectTransform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.anchoredPosition = root.sizeDelta = Vector2.zero;
        panel.shop.sprite = null;
        panel.shop.color = new Color32(5, 13, 30, 196);
        // Replace the previous oversized decorative weapon images with a single header icon.
        foreach (Transform child in root)
            if (child.TryGetComponent<Image>(out var image) && !child.GetComponent<Button>())
                image.enabled = false;

        float height = 292 + 76 * panel.upgrades.Length;
        var sheet = New<Image>(root, "Upgrade parchment");
        Place(sheet.rectTransform, 0, 0, 810, height);
        sheet.transform.SetAsFirstSibling();
        Frame(sheet, .51f);
        float top = height * .5f;
        Icon(root, panel.iconCell, -302, top - 76, 92);
        Print(panel.shopHeading, panel.title, 33, top - 79, 566, 78, 54, RedInk);
        Rule(root, top - 123, 666);
        Label(root, "Upgrade", -160, top - 148, 304, 40, 29, RedInk, TextAnchor.MiddleLeft);
        Label(root, "Current", 77, top - 148, 160, 40, 29, RedInk);
        Label(root, "Souls", 245, top - 148, 132, 40, 29, RedInk);
        for (int i = 0; i < panel.upgrades.Length; i++)
        {
            var item = panel.upgrades[i];
            var row = item.button.transform;
            ButtonStyle(item.button, 0, top - 207 - i * 76, 694, 70);
            var stat = panel.rows[item.row];
            DrawEmoji(row, stat.emoji, -293, 0);
            Print(item.caption, stat.label, -131, 0, 254, 50, 33, Ink, TextAnchor.MiddleLeft);
            item.current = Label(row, "", 77, 0, 147, 48, 34, GreenInk);
            Print(item.cost, item.cost.text, 266, 0, 111, 48, 32, Ink);
            item.cost.GetComponentInChildren<Image>(true).enabled = false;
            SoulIcon(row, 192, 0, 42);
        }
        ButtonStyle(panel.close, 0, -top + 68, 242, 68);
        Print(panel.close.GetComponentInChildren<Text>(true), "Back", 0, 0, 180, 51, 35, RedInk);
    }

    private static void RefreshWeapon(Panel panel)
    {
        bool owned = !panel.unlock.gameObject.activeSelf;
        panel.owned.enabled = owned;
        panel.weaponIcon.enabled = owned;
        panel.weaponName.text = owned ? panel.title : "???";
        panel.cardSet.gameObject.SetActive(owned);
    }

    private void LateUpdate()
    {
        if (armory.isActiveAndEnabled && (crewBuy.gameObject.activeSelf == armorer.weaponUnlocks.isMusketeersUnlocked ||
            crewToggle.isOn != armorer.weaponUnlocks.equipMusketeers)) RefreshCrew();
        foreach (var panel in panels)
        {
            if (armory.isActiveAndEnabled && panel.owned && panel.owned.enabled == panel.unlock.gameObject.activeSelf)
                RefreshWeapon(panel);
            if (!panel.shop.isActiveAndEnabled) continue;
            foreach (var item in panel.upgrades)
                item.current.text = panel.rows[item.row].value.text;
        }
    }

    private void ButtonStyle(Button button, float x, float y, float w, float h)
    {
        Place((RectTransform)button.transform, x, y, w, h);
        Frame(button.image, 1.12f);
        var colors = button.colors;
        colors.normalColor = new Color32(244, 211, 165, 255);
        colors.highlightedColor = new Color(1.12f, 1.09f, 1.05f);
        colors.selectedColor = new Color32(255, 237, 199, 255);
        colors.pressedColor = new Color32(202, 158, 109, 255);
        button.colors = colors;
    }

    private void Frame(Image image, float scale)
    {
        image.sprite = parchment;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = scale;
        image.color = Color.white;
    }

    private static T New<T>(Transform parent, string name) where T : Graphic
    {
        var graphic = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
        graphic.gameObject.layer = parent.gameObject.layer;
        graphic.transform.SetParent(parent, false);
        graphic.raycastTarget = false;
        return graphic;
    }

    private static void SoulIcon(Transform parent, float x, float y, float size)
    {
        var icon = New<RawImage>(parent, "Soul");
        icon.texture = VoyageTextures.Soul();
        Place(icon.rectTransform, x, y, size, size);
    }

    private RawImage Icon(Transform parent, int cell, float x, float y, float size)
    {
        var icon = New<RawImage>(parent, "Panel icon");
        icon.texture = icons;
        icon.uvRect = new Rect(cell / 7f, 0, 1f / 7f, 1);
        Place(icon.rectTransform, x, y, size, size);
        return icon;
    }

    private static void Rule(Transform parent, float y, float width)
    {
        var line = New<Image>(parent, "Ink line");
        line.color = RedInk;
        Place(line.rectTransform, 0, y, width, 2);
        foreach (int side in new[] { -1, 1 })
        {
            var end = New<Image>(parent, "Diamond");
            end.color = RedInk;
            Place(end.rectTransform, side * width * .5f, y, 8, 8);
            end.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
    }

    private Text Label(Transform parent, string caption, float x, float y, float w, float h, int size,
        Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var label = New<Text>(parent, caption);
        Print(label, caption, x, y, w, h, size, color, alignment);
        return label;
    }

    private void Print(Text text, string caption, float x, float y, float w, float h, int size,
        Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        Place(text.rectTransform, x, y, w, h);
        text.text = caption;
        text.font = classicFont;
        text.fontStyle = FontStyle.Normal;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = text.fontSize = size;
        if (text.TryGetComponent<Shadow>(out var shadow)) shadow.enabled = false;
    }

    private static void Place(RectTransform rect, float x, float y, float w, float h, Vector2? anchor = null)
    {
        rect.anchorMin = rect.anchorMax = anchor ?? new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
    }
}
