using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public sealed class VoyageScreens
{
    [SerializeField] private Sprite frame, parchment;
    [SerializeField] private Font font, classicFont;
    [SerializeField] private Texture2D art;
    [SerializeField] private Button reroll, respawn;
    [SerializeField] private Image deathPanel;
    [SerializeField] private Text tip;

    private static readonly Color32 Ink = new(49, 23, 16, 255);
    private static readonly Color32 RedInk = new(142, 35, 29, 255);
    private static readonly Color32 Gold = new(255, 215, 132, 255);
    private static readonly Color32 Cream = new(255, 243, 208, 255);
    private static readonly Color32 Coral = new(255, 111, 91, 255);
    private RawImage[] tokens;
    private Image[] rules;
    private Text heading, count;

    public void Build(RewardSelection rewards)
    {
        var root = rewards.rewardPanel.transform;
        Shade(root.GetComponent<Image>());
        var banner = Add<Image>(root, "Level banner");
        Place(banner, 0, 336, 790, 94);
        Frame(banner, .88f, parchment);
        heading = Label(banner.transform, "Level", 0, 0, 690, 70, 49, Ink);
        heading.font = classicFont;
        var buttons = rewards.rewardButtons;
        tokens = new RawImage[buttons.Length];
        rules = new Image[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            Place(button.image, 0, 0, 380, 442);
            Frame(button.image, .76f, parchment);
            tokens[i] = Token(button.transform, 0, 112, 144);
            Style(rewards.rarity[i], 0, 16, 300, 36, 29, Ink, classicFont);
            Style(rewards.names[i], 0, -30, 318, 52, 40, Ink, classicFont);
            rules[i] = Add<Image>(button.transform, "Rarity rule");
            Place(rules[i], 0, -66, 268, 4);
            Style(rewards.rewardDescriptions[i], 0, -128, 298, 114, 28, Ink, classicFont);
        }
        Action(rewards.confirmButton, 166, -330, 300);
        Action(reroll, -166, -330, 300);
        Token(reroll.transform, -95, 0, 48).uvRect = Cell(9);
        count = Label(reroll.transform, "Rerolls", 24, 0, 186, 48, 31, Ink);
        count.font = classicFont;
        reroll.onClick.AddListener(rewards.Reroll);

        Shade(deathPanel);
        var plaque = Add<Image>(deathPanel.transform, "Shipwreck");
        plaque.transform.SetAsFirstSibling();
        Place(plaque, 0, 0, 870, 660);
        Frame(plaque, .23f, frame);
        Token(plaque.transform, 0, 178, 200).uvRect = Cell(10);
        Label(plaque.transform, "Ship sunk", 0, 29, 780, 78, 64, Coral);
        tip.text = "Spend your coins at the harbor.\nShip and weapon upgrades bought there are permanent.";
        Style(tip, 0, -87, 732, 148, 29, Cream);
        Action(respawn, 0, -223, 380);
    }

    public void Offer(RewardSelection rewards, int offered)
    {
        heading.text = $"Level {rewards.playerXP.currentLevel}   •   Choose a card";
        int left = rewards.playerStats.rerolls;
        count.text = $"Reroll ({left})";
        reroll.interactable = left > 0;
        rewards.confirmButton.interactable = false;
        for (int i = 0; i < offered; i++)
            rewards.rewardButtons[i].image.rectTransform.anchoredPosition =
                new Vector2((i - (offered - 1) * .5f) * 456, 0);
    }

    public void ShowCard(int index, Card card, Text rarity)
    {
        tokens[index].uvRect = Cell(Emblem(card));
        rarity.color = rules[index].color = card.RarityLabel switch
        {
            "Rare" => new Color32(15, 73, 132, 255),
            "Epic" => new Color32(101, 40, 135, 255),
            "Legendary" => new Color32(145, 66, 6, 255),
            "Demonic" => RedInk,
            _ => new Color32(27, 85, 67, 255)
        };
    }

    public void Highlight(Text[] titles, int chosen)
    {
        for (int i = 0; i < titles.Length; i++)
            titles[i].color = i == chosen ? RedInk : Ink;
    }

    private static int Emblem(Card card) => card.cardName switch
    {
        "Huge Cannons" => 0,
        "Stone Skin" or "Painful Tastes" => 2,
        "Blood Bag" => 3,
        "Scorbut Imunity" => 4,
        "Fast Learner" => 6,
        "Rabbit's Paw" or "Lucky Pact" => 7,
        "Ball Speed" or "Heavy Balls" or "Fire balls" => 8,
        _ when card.RarityLabel == "Demonic" => 10,
        _ when card.category == CardCategory.Barrel => 1,
        _ when card.category == CardCategory.OverallStats => 5,
        _ => 0
    };

    private static void Shade(Image image)
    {
        image.sprite = null;
        image.color = new Color32(5, 13, 30, 211);
    }

    private static void Frame(Image image, float scale, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = scale;
        image.color = Color.white;
    }

    private void Action(Button button, float x, float y, float width)
    {
        bool classic = button != respawn;
        Frame(button.image, classic ? .89f : .4f, classic ? parchment : frame);
        Place(button.image, x, y, width, 86);
        var text = button.GetComponentInChildren<Text>(true);
        if (text) Style(text, 0, 0, width - 58, 52, classic ? 37 : 33, classic ? Ink : Gold, classic ? classicFont : font);
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.3f, 1.25f, 1.1f);
        colors.pressedColor = new Color32(153, 167, 193, 255);
        colors.disabledColor = new Color32(117, 129, 152, 255);
        button.colors = colors;
    }

    private static Rect Cell(int index) => new(index / 11f, 0, 1f / 11f, 1);

    private RawImage Token(Transform parent, float x, float y, float size)
    {
        var token = Add<RawImage>(parent, "Emblem");
        token.texture = art;
        Place(token, x, y, size, size);
        return token;
    }

    private Text Label(Transform parent, string name, float x, float y, float w, float h, int size, Color color)
    {
        var text = Add<Text>(parent, name);
        text.text = name;
        Style(text, x, y, w, h, size, color);
        return text;
    }

    private void Style(Text text, float x, float y, float w, float h, int size, Color color, Font face = null)
    {
        Place(text, x, y, w, h);
        text.font = face ? face : font;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = text.fontSize = size;
        text.raycastTarget = false;
        if (text.TryGetComponent<Shadow>(out var shadow)) shadow.enabled = false;
    }

    private static T Add<T>(Transform parent, string name) where T : Graphic
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
        item.gameObject.layer = parent.gameObject.layer;
        item.transform.SetParent(parent, false);
        item.raycastTarget = false;
        return item;
    }

    private static void Place(Graphic item, float x, float y, float width, float height)
    {
        var rect = item.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
