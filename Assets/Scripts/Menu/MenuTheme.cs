using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public sealed class MenuTheme
{
    [SerializeField] private Sprite frame;
    [SerializeField] private Font lettering;
    [SerializeField] private Texture2D symbols;
    private static readonly Color32 Gold = new(255, 219, 137, 255);
    private static readonly Color32 Cream = new(255, 243, 204, 255);
    private static readonly Color32 Aqua = new(99, 222, 207, 255);

    public void Apply(Transform main, Transform pause, Transform options)
    {
        main.Find("ActionBar").GetComponent<Image>().color = new Color32(9, 20, 38, 218);
        main.Find("ActionBar/Trim").GetComponent<Image>().color = Gold;
        foreach (var panel in new[] {main, pause})
        {
            StyleButton(panel == main ? main.Find("Play") : pause.Find("Resume"), 0);
            StyleButton(panel.Find("Options"), 1);
            StyleButton(panel.Find("Quit"), 2);
        }

        pause.GetComponent<Image>().color = new Color32(6, 14, 33, 176);
        options.GetComponent<Image>().color = new Color32(6, 14, 33, 226);
        Panel(pause.Find("PausePanel"), pause.Find("Heading"), 6);
        Panel(options.Find("OptionsPanel"), options.Find("OptionsHeading"), 1);
        StyleButton(options.Find("Save"), 3, 23);
        StyleButton(options.Find("Load"), 4, 23);
        StyleButton(options.Find("Quit (1)"), 5, 28);
        StyleText(options.Find("confirmation").GetComponent<Text>(), 26, Aqua);
        Volume(options.Find("Music"), options.Find("Text (Legacy)"));
        Volume(options.Find("Sound"), options.Find("Text (Legacy) (1)"));
    }

    private void Panel(Transform panel, Transform heading, int cell)
    {
        Frame(panel.GetComponent<Image>(), .25f);
        StyleText(heading.GetComponent<Text>(), 52, Gold);
        foreach (int side in new[] {-1, 1})
            Symbol(heading, cell, side * 182, 0, 40);
    }

    private void Frame(Image image, float scale)
    {
        image.sprite = frame;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = scale;
        image.color = Color.white;
    }

    private void StyleButton(Transform root, int cell, int size = 34)
    {
        var button = root.GetComponent<Button>();
        Frame(root.GetComponent<Image>(), .38f);
        var colors = button.colors;
        colors.normalColor = cell == 0 ? Color.white : new Color32(207, 219, 236, 255);
        colors.highlightedColor = new Color(1.35f, 1.28f, 1.12f);
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color32(164, 174, 193, 255);
        button.colors = colors;

        var text = root.GetComponentInChildren<Text>(true);
        StyleText(text, size, cell == 0 ? Gold : Cream);
        var rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(size + 34, 8);
        rect.offsetMax = new Vector2(-20, -8);
        root.GetComponent<ButtonHover>().hoverScale = 1.08f;
        float inset = size < 26 ? 38 : 46;
        Symbol(root, cell, inset - ((RectTransform)root).sizeDelta.x / 2, 0, size + 4);
    }

    private void StyleText(Text text, int size, Color color)
    {
        text.font = lettering;
        text.fontStyle = FontStyle.Normal;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        if (text.TryGetComponent<Shadow>(out var shadow)) shadow.enabled = false;
    }

    private void Volume(Transform root, Transform caption)
    {
        var slider = root.GetComponent<Slider>();
        var label = caption.GetComponent<Text>();
        StyleText(label, 28, Cream);
        label.alignment = TextAnchor.MiddleLeft;
        var percent = Add<Text>(caption, "Percentage");
        StyleText(percent, 26, Aqua);
        percent.alignment = TextAnchor.MiddleRight;
        percent.rectTransform.sizeDelta = label.rectTransform.sizeDelta;
        void Refresh(float value) => percent.text = Mathf.RoundToInt(slider.normalizedValue * 100) + "%";
        slider.onValueChanged.AddListener(Refresh);
        Refresh(slider.value);

        var track = root.Find("Background").GetComponent<Image>();
        track.sprite = null;
        track.color = new Color32(8, 15, 30, 255);
        track.rectTransform.sizeDelta = new Vector2(8, 8);
        var fill = slider.fillRect.GetComponent<Image>();
        fill.sprite = null;
        fill.color = Aqua;
        var knob = slider.handleRect.GetComponent<Image>();
        knob.sprite = null;
        knob.color = Color.clear;
        knob.rectTransform.sizeDelta = new Vector2(38, -8);
        slider.targetGraphic = Symbol(knob.transform, 7, 0, 0, 40);
    }

    private RawImage Symbol(Transform parent, int cell, float x, float y, float size)
    {
        var image = Add<RawImage>(parent, "Symbol");
        image.texture = symbols;
        image.uvRect = new Rect(cell / 8f, 0, 1f / 8f, 1);
        image.rectTransform.anchoredPosition = new Vector2(x, y);
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    private static T Add<T>(Transform parent, string name) where T : Graphic
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
        item.gameObject.layer = parent.gameObject.layer;
        item.transform.SetParent(parent, false);
        item.raycastTarget = false;
        return item;
    }
}
