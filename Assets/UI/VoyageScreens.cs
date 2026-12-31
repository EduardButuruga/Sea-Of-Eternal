using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public sealed class VoyageScreens
{
    [SerializeField] private Sprite parchment;
    [SerializeField] private Font classicFont;
    [SerializeField] private Texture2D art;
    [SerializeField] private Button reroll, respawn;
    [SerializeField] private Image deathPanel;
    [SerializeField] private Text tip;
    [SerializeField] private Image victoryPanel;
    [SerializeField] private Text victoryTitle, victorySummary;
    [SerializeField] private Button returnToPort;
    [SerializeField] private Texture2D trophy;

    private RectTransform sheet;

    private static readonly Color32 Ink = new(49, 23, 16, 255);
    private static readonly Color32 RedInk = new(142, 35, 29, 255);
    private static readonly Color32 GreenInk = new(21, 76, 62, 255);
    private Text duration, wave, level, coins, souls, experience, cards, healthLost, maxHealth, armor, damage, luck, speed;
    private RawImage[] tokens;
    private Image[] rules;
    private Text heading, count, offerDetails, chestValue, baseOdds;
    private RawImage chestIcon;

    public void Build(RewardSelection rewards)
    {
        var root = rewards.rewardPanel.transform;
        Shade(root.GetComponent<Image>());
        var banner = Add<Image>(root, "Card banner");
        Place(banner, 0, 336, 790, 94);
        Frame(banner, .88f, parchment);
        heading = Label(banner.transform, "Card choice", 0, 13, 690, 50, 44, Ink);
        offerDetails = Label(banner.transform, "Duration", 0, -23, 680, 32, 25, GreenInk);
        chestIcon = Add<RawImage>(banner.transform, "Chest");
        Place(chestIcon, -295, 0, 100, 75);
        chestIcon.texture = Resources.Load<Texture2D>("Merchant/Chests");
        chestValue = Label(banner.transform, "Chest value", 283, 0, 150, 68, 29, RedInk);
        baseOdds = Label(root, "Base odds", 0, 261, 1320, 46, 28, new Color32(255, 230, 169, 255));
        var buttons = rewards.rewardButtons;
        tokens = new RawImage[buttons.Length];
        rules = new Image[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            Place(button.image, 0, 0, 380, 442);
            Frame(button.image, .76f, parchment);
            tokens[i] = Token(button.transform, 0, 112, 144);
            Style(rewards.rarity[i], 0, 16, 300, 36, 29, Ink);
            Style(rewards.names[i], 0, -30, 318, 52, 40, Ink);
            rules[i] = Add<Image>(button.transform, "Rarity rule");
            Place(rules[i], 0, -66, 268, 4);
            Style(rewards.rewardDescriptions[i], 0, -128, 298, 114, 28, Ink);
        }
        Action(rewards.confirmButton, 166, -330, 300);
        Action(reroll, -166, -330, 300);
        Token(reroll.transform, -95, 0, 48).uvRect = Cell(9);
        count = Label(reroll.transform, "Rerolls", 24, 0, 186, 48, 31, Ink);
        reroll.onClick.AddListener(rewards.Reroll);

        BuildReport();
    }

    private void BuildReport()
    {
        Shade(deathPanel);
        var plaque = Add<Image>(deathPanel.transform, "Voyage report");
        sheet = plaque.rectTransform;
        sheet.SetAsFirstSibling();
        Place(plaque, 0, 0, 1020, 760);
        Frame(plaque, .47f, parchment);
        Token(deathPanel.transform, -238, 274, 128).uvRect = Cell(10);
        Label(deathPanel.transform, "Ship sunk", 6, 277, 440, 90, 72, RedInk);

        Rule(sheet, 202);
        duration = Metric(sheet, "Time at sea", -346);
        wave = Metric(sheet, "Wave", -165);
        level = Metric(sheet, "Level", -22);
        coins = Metric(sheet, "Gold earned", 139);
        souls = Metric(sheet, "Souls earned", 335);
        souls.color = GreenInk;
        var spirit = Add<RawImage>(sheet, "Sea spirit");
        spirit.texture = VoyageTextures.Soul();
        Place(spirit, 290, 115, 56, 56);
        Place(souls, 366, 115, 115, 58);
        Rule(sheet, 76);

        experience = Row(sheet, "XP earned", -224, 29);
        cards = Row(sheet, "Cards chosen", -224, -18);
        healthLost = Row(sheet, "HP lost", -224, -65);
        luck = Row(sheet, "Luck", -224, -112);
        maxHealth = Row(sheet, "Max health", 224, 29);
        armor = Row(sheet, "Armor", 224, -18);
        damage = Row(sheet, "Damage multiplier", 224, -65);
        speed = Row(sheet, "Move speed", 224, -112);
        var divider = Add<Image>(sheet, "Divider");
        divider.color = RedInk;
        Place(divider, 0, -42, 2, 164);
        Rule(sheet, -158);

        tip.text = "Ship and weapon upgrades bought at the harbor are permanent.";
        Style(tip, 0, -203, 860, 64, 27, Ink);
        ReportButton(respawn, 356);

        Shade(victoryPanel);
        var cup = Token(victoryPanel.transform, -238, 274, 128);
        cup.texture = trophy;
        victoryTitle.text = "Victory";
        Style(victoryTitle, 6, 277, 440, 90, 72, GreenInk);
        Style(victorySummary, 0, -203, 860, 64, 27, Ink);
        ReportButton(returnToPort, 446);
    }

    private void ReportButton(Button button, float width)
    {
        Action(button, 0, -291, width);
        var colors = button.colors;
        colors.normalColor = new Color32(244, 211, 165, 255);
        button.colors = colors;
    }

    private static void Rule(Transform sheet, float y)
    {
        var line = Add<Image>(sheet, "Rule");
        line.color = RedInk;
        Place(line, 0, y, 858, 2);
        foreach (int side in new[] { -1, 1 })
        {
            var end = Add<Image>(sheet, "Diamond");
            end.color = RedInk;
            Place(end, side * 429, y, 9, 9);
            end.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
    }

    private Text Metric(Transform sheet, string caption, float x)
    {
        Label(sheet, caption, x, 165, 208, 40, 29, Ink);
        return Label(sheet, caption + " value", x, 115, 174, 58, 46, RedInk);
    }

    private Text Row(Transform sheet, string caption, float x, float y)
    {
        var key = Label(sheet, caption, x - 56, y, 266, 44, 30, Ink);
        key.alignment = TextAnchor.MiddleLeft;
        var value = Label(sheet, caption + " value", x + 135, y, 108, 44, 31, GreenInk);
        value.alignment = TextAnchor.MiddleRight;
        return value;
    }

    public void ShowReport(PlayerHealth player)
    {
        // Read the voyage earnings, independently of any previous port balance.
        sheet.SetParent(player.HasWon ? victoryPanel.transform : deathPanel.transform, false);
        sheet.SetAsFirstSibling();
        var waves = WaveManager.Instance;
        var run = waves.Run;
        if (player.healthBar.TryGetComponent(out VoyageHud hud)) hud.CaptureReport(run, sheet);
        int unspent = run?.Gold.Balance ?? 0;
        if (player.HasWon)
            victorySummary.text = $"Hell Boss defeated   •   {waves.waves.Count} waves cleared   •   Unspent Gold: {unspent}";
        else
            tip.text = $"Unspent Gold: {unspent}   •   Gold resets after each voyage.";
        if (run != null)
        {
            var summary = player.HasWon ? victorySummary : tip;
            summary.text = $"{run.Log.Primary}   •   {run.Log.Choices}\n{unspent} Gold left   •   {run.Log.Completed} contracts   /   +{run.Log.Prizes} Souls";
        }
        var stats = player.playerStats;
        int seconds = run?.Seconds ?? 0;
        duration.text = seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60:00}:{seconds % 60:00}";
        wave.text = (run == null ? 0 : waves.currentWave + 1).ToString();
        level.text = player.playerXp.currentLevel.ToString();
        coins.text = (run?.Gold.Earned ?? 0).ToString();
        souls.text = (run?.Souls.Earned ?? 0).ToString();
        experience.text = (run?.Experience ?? 0).ToString();
        cards.text = (run?.Cards ?? 0).ToString();
        healthLost.text = (run?.HealthLost ?? 0).ToString();
        luck.text = stats.luck.ToString("0.##");
        maxHealth.text = stats.maxHealth.ToString();
        armor.text = stats.armor.ToString("0.##");
        damage.text = stats.dmgMultiplier.ToString("0.##");
        speed.text = stats.moveSpeed.ToString("0.##");
    }

    public void Offer(RewardSelection rewards, int offered, VoyageChest chest, bool salvaged)
    {
        chestIcon.gameObject.SetActive(chest != null);
        chestValue.gameObject.SetActive(chest != null);
        baseOdds.gameObject.SetActive(chest != null);
        if (chest != null)
        {
            float currentLuck = rewards.playerStats.luck;
            var weights = VoyageLuck.CardWeights(chest.Minimum, currentLuck);
            baseOdds.text = $"Luck {currentLuck:0.#}   /   Base odds";
            for (int i = 0; i < 4; i++)
                if (weights[i] > 0) baseOdds.text += $"     {(CardRarity)i} {weights[i]:0.#}%";
            chestIcon.uvRect = new Rect(chest.Icon * .25f, 0, .25f, 1);
            heading.text = $"{chest.Name} Chest";
            offerDetails.text = $"Choose one   /   {chest.Minimum} or better";
            chestValue.text = salvaged ? "Salvaged\nFree" : $"Paid\n{rewards.ChestPaid} Gold";
        }
        else
        {
            heading.text = "Choose a voyage card";
            offerDetails.text = "Lasts until you return to port";
        }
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

    private readonly System.Collections.Generic.List<GameObject> hiddenForChest = new();

    public void RestoreOffer(GameObject panel)
    {
        Shade(panel.GetComponent<Image>());
        foreach (var item in hiddenForChest) if (item) item.SetActive(true);
        hiddenForChest.Clear();
    }

    public GameObject OpenChest(Transform parent, VoyageChest chest)
    {
        foreach (Transform child in parent)
        {
            if (!child.gameObject.activeSelf) continue;
            hiddenForChest.Add(child.gameObject);
            child.gameObject.SetActive(false);
        }
        parent.GetComponent<Image>().color = new Color(.02f, .05f, .12f, .3f);
        var veil = Add<Image>(parent, "Opening chest");
        veil.rectTransform.anchorMin = Vector2.zero;
        veil.rectTransform.anchorMax = Vector2.one;
        veil.rectTransform.sizeDelta = Vector2.zero;
        veil.color = Color.clear;
        veil.raycastTarget = true;
        var title = Label(veil.transform, chest.Name + " Chest", 0, 235, 710, 76, 57, new Color32(255, 219, 136, 255));
        title.gameObject.AddComponent<Outline>().effectDistance = new Vector2(4, -4);
        return veil.gameObject;
    }

    public System.Collections.IEnumerator AnimateChest(Transform root, VoyageChest chest, Button[] cards, int count)
    {
        Color tint = chest.Icon switch
        {
            0 => new Color(1, .54f, .23f),
            1 => new Color(.29f, .86f, 1),
            2 => new Color(1, .8f, .12f),
            _ => new Color(.86f, .39f, 1)
        };
        var title = root.GetChild(0).gameObject;
        var sparks = new Image[18 + chest.Icon * 12];
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = Add<Image>(root, "Spark");
            sparks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        var box = Add<Image>(root, "Treasure");
        Place(box, 0, 0, 384, 288);
        box.color = Color.clear;
        box.raycastTarget = true;
        var open = box.gameObject.AddComponent<Button>();
        open.targetGraphic = box;
        open.navigation = new Navigation { mode = Navigation.Mode.None };
        var prompt = Label(root, "Click to open", 0, -201, 680, 65, 43, Color.white);
        prompt.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
        var lid = Add<RawImage>(box.transform, "Lid");
        var rays = new Image[23];
        for (int i = 0; i < rays.Length; i++)
        {
            rays[i] = Add<Image>(box.transform, "Light");
            Place(rays[i], 0, 0, 0, 0);
        }
        var body = Add<RawImage>(box.transform, "Base");
        lid.texture = body.texture = chestIcon.texture;
        lid.uvRect = new Rect(chest.Icon * .25f, .5f, .25f, .5f);
        body.uvRect = new Rect(chest.Icon * .25f, 0, .25f, .5f);
        Place(lid, 0, 72, 384, 144);
        Place(body, 0, -72, 384, 144);
        bool clicked = false;
        open.onClick.AddListener(() => clicked = true);
        while (root && !clicked)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                float phase = Mathf.Repeat(i * .618f + Time.unscaledTime * (.33f + i % 4 * .078f), 1);
                float size = (7 + i % 4 * 3) * Mathf.Sin(phase * Mathf.PI);
                float x = Mathf.Sin(i * 2.4f + phase * .42f) * (194 + i % 5 * 30);
                Place(sparks[i], x, -152 + 353 * phase, size, size);
                sparks[i].color = Color.Lerp(tint, Color.white, .4f * phase);
            }
            box.transform.localScale = Vector3.one * (1 + .03f * Mathf.Sin(Time.unscaledTime * 4));
            yield return null;
        }
        if (!root) yield break;
        open.interactable = false;
        prompt.enabled = false;
        title.SetActive(false);
        VoyageSounds.Current?.ChestOpen();
        bool lifted = false;
        for (float t = 0; root && t < 1.42f; t += Time.unscaledDeltaTime)
        {
            float rise = Mathf.SmoothStep(0, 1, (t - .17f) / .32f);
            float burst = Mathf.Clamp01((t - .24f) / .85f);
            if (!lifted && t >= .4f)
            {
                lifted = true;
                VoyageSounds.Current?.CardLift();
                for (int i = 0; i < count; i++)
                {
                    cards[i].transform.SetAsLastSibling();
                    cards[i].gameObject.SetActive(true);
                    cards[i].image.raycastTarget = false;
                    cards[i].GetComponent<CardButtonBehavior>().Deal(i * .105f);
                }
            }
            box.transform.localScale = Vector3.one * Mathf.SmoothStep(1, 0, (t - .78f) / .43f);
            box.rectTransform.anchoredPosition = Vector2.down * Mathf.SmoothStep(0, 268, (t - .42f) / .62f);
            box.transform.localRotation = Quaternion.Euler(0, 0, 5 * Mathf.Sin(t * 43) * (1 - rise));
            Place(lid, 0, 72 + 65 * rise, 384, 144 - 66 * rise);
            for (int i = 0; i < rays.Length; i++)
            {
                float x = i - 11;
                float shine = .5f + .5f * Mathf.Sin(i * 35 + t * 9);
                float height = rise * (97 + (1 - Mathf.Abs(x) / 11) * shine * 106);
                Place(rays[i], x * 12, height * .5f, 13, height);
                var color = Color.Lerp(tint, Color.white, shine * .62f);
                color.a = .42f + .35f * shine;
                rays[i].color = color;
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = i * 2.4f;
                float radius = (175 + i % 7 * 48) * (1 - (1 - burst) * (1 - burst));
                float size = (7 + i % 4 * 4) * Mathf.Sin(burst * Mathf.PI);
                Place(sparks[i], Mathf.Cos(angle) * radius, 45 + Mathf.Sin(angle) * radius * .72f,
                    size, size);
                sparks[i].color = i % 4 == 0 ? Color.white : tint;
            }
            yield return null;
        }
    }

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
        Frame(button.image, .89f, parchment);
        Place(button.image, x, y, width, 86);
        var text = button.GetComponentInChildren<Text>(true);
        if (text) Style(text, 0, 0, width - 58, 52, 37, Ink);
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

    private void Style(Text text, float x, float y, float w, float h, int size, Color color)
    {
        Place(text, x, y, w, h);
        text.font = classicFont;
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
