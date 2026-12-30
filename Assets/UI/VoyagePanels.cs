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
        public Image shortcut, stats;
        public Text heading;
        public Image shop;
        public Text shopHeading;
        public Button close;
        public Stat[] rows;
        public Upgrade[] upgrades;
    }

    [SerializeField] private Sprite parchment;
    [SerializeField] private Font lettering;
    [SerializeField] private Texture2D icons;
    [SerializeField] private RectTransform purse;
    [SerializeField] private Panel[] panels;

    private static readonly Color32 Ink = new(50, 23, 16, 255);
    private static readonly Color32 Teal = new(12, 72, 72, 255);
    private static readonly Color32 Rust = new(131, 46, 22, 255);

    private void Awake()
    {
        // Keep shops above every shortcut, but leave the balance visible.
        foreach (var panel in panels)
            panel.shortcut.transform.SetSiblingIndex(purse.GetSiblingIndex());

        foreach (var panel in panels)
        {
            var weapon = panel.shortcut.GetComponentInChildren<Text>(true) ? null : panel.shortcut.sprite;
            BuildStats(panel, weapon);
            BuildShop(panel, weapon);
            panel.shop.transform.SetSiblingIndex(purse.GetSiblingIndex());
        }
    }

    private void BuildStats(Panel panel, Sprite weapon)
    {
        var key = panel.shortcut;
        float y = key.rectTransform.anchoredPosition.y;
        Place(key.rectTransform, 67, y, 100, 96, Vector2.up);
        Paper(key, 1.15f);
        Icon(key.transform, weapon, 0, weapon ? 0 : 11, weapon ? 82 : 63);
        if (!weapon)
            Print(key.GetComponentInChildren<Text>(true), "Stats", 0, -23, 84, 27, 24, Ink);

        int height = 99 + panel.rows.Length * 34;
        float center = Mathf.Min(y, -175 - height * .5f);
        var sheet = panel.stats;
        Place(sheet.rectTransform, 308, center, 372, height, Vector2.up);
        Paper(sheet, .82f);
        float top = height * .5f;
        Print(panel.heading, panel.title + " stats", 0, top - 42, 325, 46, 34, Ink);
        Rule(sheet.transform, top - 69, 307);
        for (int i = 0; i < panel.rows.Length; i++)
        {
            var stat = panel.rows[i];
            float line = top - 90 - i * 34;
            Label(sheet.transform, stat.label, -49, line, 208, 32, 24, Ink, TextAnchor.MiddleLeft);
            Print(stat.value, stat.value.text, 103, line, 98, 32, 24, Teal, TextAnchor.MiddleRight);
        }
    }

    private void BuildShop(Panel panel, Sprite weapon)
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
        var sheet = New<Image>(root, "Upgrade parchment");
        Place(sheet.rectTransform, 0, 0, 810, height);
        sheet.transform.SetAsFirstSibling();
        Paper(sheet, .48f);
        float top = height * .5f;
        Icon(root, weapon, -302, top - 76, 92);
        Print(panel.shopHeading, panel.title + " upgrades", 33, top - 79, 566, 78, 53, Ink);
        Rule(root, top - 133, 662);
        Label(root, "Upgrade", -160, top - 159, 304, 36, 25, Rust, TextAnchor.MiddleLeft);
        Label(root, "Current", 77, top - 159, 160, 36, 25, Rust);
        Label(root, "Cost", 245, top - 159, 132, 36, 25, Rust);
        for (int i = 0; i < panel.upgrades.Length; i++)
        {
            var item = panel.upgrades[i];
            var row = item.button.transform;
            ButtonStyle(item.button, 0, top - 205 - i * 76, 694, 70);
            Print(item.caption, panel.rows[item.row].label, -160, 0, 304, 50, 32, Ink, TextAnchor.MiddleLeft);
            item.current = Label(row, "", 77, 0, 147, 48, 30, Teal);
            Print(item.cost, item.cost.text, 269, 0, 111, 46, 30, Ink);
            item.cost.GetComponentInChildren<Image>(true).enabled = false;
            Icon(row, null, 192, 0, 48, 1);
        }
        ButtonStyle(panel.close, 0, -top + 68, 242, 68);
        Print(panel.close.GetComponentInChildren<Text>(true), "Back", 0, 0, 180, 51, 35, Ink);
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
        Paper(button.image, 1.16f);
        var colors = button.colors;
        colors.normalColor = new Color32(238, 203, 160, 255);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color32(255, 230, 190, 255);
        colors.pressedColor = new Color32(202, 158, 109, 255);
        button.colors = colors;
    }

    private void Paper(Image image, float scale)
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

    private void Icon(Transform parent, Sprite weapon, float x, float y, float size, int cell = 0)
    {
        if (weapon)
        {
            var image = New<Image>(parent, "Weapon");
            image.sprite = weapon;
            image.preserveAspect = true;
            Place(image.rectTransform, x, y, size, size);
            return;
        }
        var icon = New<RawImage>(parent, cell == 0 ? "Captain" : "Doubloon");
        icon.texture = icons;
        icon.uvRect = new Rect(cell / 3f, 0, 1f / 3f, 1);
        Place(icon.rectTransform, x, y, size, size);
    }

    private static void Rule(Transform parent, float y, float width)
    {
        var line = New<Image>(parent, "Ink line");
        line.color = Rust;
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
