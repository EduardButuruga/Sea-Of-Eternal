using UnityEngine;
using UnityEngine.UI;

public sealed class VoyagePanels : MonoBehaviour
{
    [System.Serializable]
    private class Stat
    {
        public string label;
        public Text value;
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
        public Text heading;
        public Image shop;
        public Text shopHeading;
        public Button close;
        public Stat[] rows;
        public Upgrade[] upgrades;
    }

    [SerializeField] private Sprite frame, parchment;
    [SerializeField] private Font classicFont;
    [SerializeField] private Texture2D classicIcons;
    [SerializeField] private Font lettering;
    [SerializeField] private Texture2D icons;
    [SerializeField] private RectTransform purse;
    [SerializeField] private Panel[] panels;

    private static readonly Color32 Cream = new(255, 242, 207, 255);
    private static readonly Color32 Teal = new(113, 231, 210, 255);
    private static readonly Color32 Gold = new(255, 205, 113, 255);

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
    }

    private void BuildStats(Panel panel)
    {
        var key = panel.shortcut;
        float y = key.rectTransform.anchoredPosition.y;
        Place(key.rectTransform, 67, y, 100, 96, Vector2.up);
        var weapon = key.sprite;
        Frame(key, 1.15f);
        key.sprite = parchment;
        if (panel.iconCell == 0)
        {
            var captain = New<RawImage>(key.transform, "Captain");
            captain.texture = classicIcons;
            captain.uvRect = new Rect(0, 0, 1f / 3f, 1);
            Place(captain.rectTransform, 0, 11, 63, 63);
            var label = key.GetComponentInChildren<Text>(true);
            Print(label, "Stats", 0, -23, 84, 27, 24, new Color32(50, 23, 16, 255));
            label.font = classicFont;
        }
        else
        {
            var image = New<Image>(key.transform, "Weapon");
            image.sprite = weapon;
            image.preserveAspect = true;
            Place(image.rectTransform, 0, 0, 82, 82);
        }

        int height = 99 + panel.rows.Length * 34;
        float center = Mathf.Min(y, -175 - height * .5f);
        var sheet = panel.stats;
        Place(sheet.rectTransform, 308, center, 372, height, Vector2.up);
        Frame(sheet, .36f);
        float top = height * .5f;
        Print(panel.heading, panel.title + " stats", 0, top - 42, 325, 46, 34, Cream);
        Rule(sheet.transform, top - 69, 307);
        for (int i = 0; i < panel.rows.Length; i++)
        {
            var stat = panel.rows[i];
            float line = top - 90 - i * 34;
            Label(sheet.transform, stat.label, -49, line, 208, 32, 24, Cream, TextAnchor.MiddleLeft);
            Print(stat.value, stat.value.text, 103, line, 98, 32, 24, Teal, TextAnchor.MiddleRight);
        }
    }

    private void BuildShop(Panel panel)
    {
        var root = panel.shop.rectTransform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.anchoredPosition = root.sizeDelta = Vector2.zero;
        panel.shop.sprite = null;
        panel.shop.color = new Color32(4, 12, 24, 173);
        // Replace the previous oversized decorative weapon images with a single header icon.
        foreach (Transform child in root)
            if (child.TryGetComponent<Image>(out var image) && !child.GetComponent<Button>())
                image.enabled = false;

        float height = 292 + 76 * panel.upgrades.Length;
        var sheet = New<Image>(root, "Upgrade frame");
        Place(sheet.rectTransform, 0, 0, 810, height);
        sheet.transform.SetAsFirstSibling();
        Frame(sheet, .25f);
        float top = height * .5f;
        Icon(root, panel.iconCell, -302, top - 76, 92);
        Print(panel.shopHeading, panel.title, 33, top - 79, 566, 78, 46, Cream);
        Rule(root, top - 133, 662);
        Label(root, "Upgrade", -160, top - 159, 304, 36, 25, Gold, TextAnchor.MiddleLeft);
        Label(root, "Current", 77, top - 159, 160, 36, 25, Gold);
        Label(root, "Cost", 245, top - 159, 132, 36, 25, Gold);
        for (int i = 0; i < panel.upgrades.Length; i++)
        {
            var item = panel.upgrades[i];
            var row = item.button.transform;
            ButtonStyle(item.button, 0, top - 205 - i * 76, 694, 70);
            Print(item.caption, panel.rows[item.row].label, -160, 0, 304, 50, 32, Cream, TextAnchor.MiddleLeft);
            item.current = Label(row, "", 77, 0, 147, 48, 30, Teal);
            Print(item.cost, item.cost.text, 269, 0, 111, 46, 30, Cream);
            item.cost.GetComponentInChildren<Image>(true).enabled = false;
            Icon(row, 1, 192, 0, 42);
        }
        ButtonStyle(panel.close, 0, -top + 68, 242, 68);
        Print(panel.close.GetComponentInChildren<Text>(true), "Back", 0, 0, 180, 51, 35, Cream);
    }

    private void LateUpdate()
    {
        foreach (var panel in panels)
        {
            if (!panel.shop.isActiveAndEnabled) continue;
            foreach (var item in panel.upgrades)
                item.current.text = panel.rows[item.row].value.text;
        }
    }

    private void ButtonStyle(Button button, float x, float y, float w, float h)
    {
        Place((RectTransform)button.transform, x, y, w, h);
        Frame(button.image, .48f);
        var colors = button.colors;
        colors.normalColor = new Color32(212, 224, 242, 255);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color32(255, 238, 204, 255);
        colors.pressedColor = new Color32(202, 158, 109, 255);
        button.colors = colors;
    }

    private void Frame(Image image, float scale)
    {
        image.sprite = frame;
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

    private void Icon(Transform parent, int cell, float x, float y, float size)
    {
        var icon = New<RawImage>(parent, "Panel icon");
        icon.texture = icons;
        icon.uvRect = new Rect(cell / 7f, 0, 1f / 7f, 1);
        Place(icon.rectTransform, x, y, size, size);
    }

    private static void Rule(Transform parent, float y, float width)
    {
        var line = New<Image>(parent, "Cream line");
        line.color = Gold;
        Place(line.rectTransform, 0, y, width, 3);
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
        text.font = lettering;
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
