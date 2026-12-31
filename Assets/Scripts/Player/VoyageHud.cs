using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(HealthBar))]
public sealed partial class VoyageHud : MonoBehaviour
{
    [SerializeField] private Sprite parchment, frame;
    [SerializeField] private Font pixelFont;
    [SerializeField] private Texture2D pixelIcons;
    [SerializeField] private Font lettering;
    [SerializeField] private Texture2D icons;
    [SerializeField] private Text wave, coins, announcement, warning;

    private static readonly Color32 Ink = new(49, 23, 16, 255);
    private static readonly Color32 Cream = new(255, 242, 207, 255);
    private HealthBar bar;
    private PlayerXp player;
    private RawImage heart, liquid, trail;
    private Text regen, experience;
    private Image soulFrame;
    private Text soulBalance;
    private Image coinFrame;
    private Text lootRate;
    private float shownLuck = float.NaN;
    private int shownSouls = -1;
    private int level = -1, recovery = int.MinValue, xp = -1, target = -1;
    private float health = -1, remaining, hold;
    private Texture2D glass;
    private RectTransform notice;
    private CanvasGroup noticeGroup;
    private Text heading, combat, hull, mastery;
    private Camera view;
    private float noticeStart;
    private RectTransform preparation, timeLeft;
    private Text waveReward, waveCleared, waveCountdown;
    private int shownWave = -1, shownSeconds = -1;

    private void Start()
    {
        bar = GetComponent<HealthBar>();
        player = bar.playerStats.GetComponent<PlayerXp>();
        var root = (RectTransform)transform;
        bar.slider.interactable = false;
        bar.fill.enabled = false;
        root.Find("Heart").gameObject.SetActive(false);
        root.Find("Border").gameObject.SetActive(false);
        Place(root, 265, -54, 314, 38);
        Paper(root, -34, -38, 446, 158);
        Icon(root, "Captain", 0, -204, -15, 80);
        Label(player.levelText, root, -204, -67, 94, 34, 26);

        glass = VoyageTextures.Liquid();
        Block(root, "Hull well", 0, 0, 314, 38, Ink);
        trail = Block(root, "Damage", -153, 0, 0, 30, new Color32(164, 83, 39, 255));
        liquid = Block(root, "Health liquid", -153, 0, 0, 30, Color.white);
        liquid.texture = glass;
        liquid.rectTransform.pivot = trail.rectTransform.pivot = new Vector2(0, .5f);
        heart = Icon(root, "Hull", 2, -135, 0, 52);
        Label(bar.healthText, root, 6, 0, 232, 34, 26, true);
        bar.healthText.transform.SetAsLastSibling();

        var meter = player.xpSlider;
        var track = (RectTransform)meter.transform;
        Center(track, root);
        Place(track, 0, -39, 314, 24);
        meter.interactable = false;
        var background = track.Find("Background").GetComponent<Image>();
        background.sprite = null;
        background.color = Ink;
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        Place(background.rectTransform, 0, 0, 0, 0);
        var fill = meter.fillRect.GetComponent<Image>();
        fill.sprite = null;
        fill.color = new Color32(15, 145, 147, 255);
        // Keep the fill in its own inset area so zero XP never leaves a visible sliver.
        var area = new GameObject("XP track", typeof(RectTransform)).GetComponent<RectTransform>();
        Center(area, track);
        Place(area, 0, 0, 308, 18);
        meter.fillRect = null;
        fill.rectTransform.SetParent(area, false);
        Place(fill.rectTransform, 0, 0, 0, 0);
        meter.fillRect = fill.rectTransform;
        experience = Caption(track, "Experience", 0, 0, 285, 24, 21, true);
        Label(wave, root, -73, -76, 182, 34, 25);
        regen = Caption(root, "Hull regeneration", 97, -76, 130, 34, 24);
        Block(root, "Divider", 23, -76, 2, 20, new Color32(121, 71, 37, 160));

        var purse = (RectTransform)coins.transform.parent;
        purse.GetComponent<Image>().enabled = false;
        Place(purse, -113, -52, 200, 74);
        coinFrame = Paper(purse, 0, 0, 200, 74);
        coinFrame.sprite = frame;
        coinFrame.pixelsPerUnitMultiplier = .36f;
        var coin = Block(coinFrame.transform, "Doubloon", -55, 0, 54, 54, Color.white);
        coin.texture = pixelIcons;
        coin.uvRect = new Rect(1f / 7f, 0, 1f / 7f, 1);
        Label(coins, coinFrame.transform, 30, 0, 110, 52, 30);
        coins.font = pixelFont;
        coins.color = new Color32(255, 223, 145, 255);
        var loot = WoodButton(coinFrame.transform, "Enemy gold", -54, -63, 308, 56);
        lootRate = ShopLabel(loot.transform, "Luck bonus", 0, 0, 269, 38, 25, Brass);
        soulFrame = Paper(purse, -26, 0, 250, 74);
        soulFrame.name = "Port souls";
        soulFrame.sprite = frame;
        soulFrame.pixelsPerUnitMultiplier = coinFrame.pixelsPerUnitMultiplier;
        Block(soulFrame.transform, "Sea spirit", -84, 0, 52, 52, Color.white).texture = VoyageTextures.Soul();
        soulBalance = Caption(soulFrame.transform, "Souls", 27, 0, 156, 52, 29);
        soulBalance.font = pixelFont;
        soulBalance.color = new Color32(133, 255, 232, 255);
        Style(announcement, 54, true);
        Style(warning, 46, true);
        foreach (var boss in root.parent.GetComponentsInChildren<BossHealthBar>(true))
            StyleBoss(boss);
        player.LevelGained += ShowBonuses;
    }

    private void BuildPreparation()
    {
        var paper = Paper(player.levelText.canvas.rootCanvas.transform, 0, 112, 720, 150);
        preparation = paper.rectTransform;
        preparation.name = "Wave preparation";
        preparation.anchorMin = preparation.anchorMax = new Vector2(.5f, 0);
        preparation.SetAsLastSibling();

        Block(preparation, "Wave reward", -277, 19, 58, 58, Color.white).texture = VoyageTextures.Soul();
        waveReward = Caption(preparation, "Souls", -277, -22, 96, 38, 29);
        waveReward.font = pixelFont;
        Block(preparation, "Divider", -214, 0, 3, 83, new Color32(139, 66, 31, 175));

        waveCleared = Caption(preparation, "Cleared", -51, 26, 302, 49, 40);
        waveCountdown = Caption(preparation, "Incoming", -51, -14, 302, 38, 30);
        Block(preparation, "Countdown track", -51, -42, 262, 11, Ink);
        timeLeft = Block(preparation, "Time left", -179, -42, 256, 5,
            new Color32(255, 215, 83, 255)).rectTransform;
        timeLeft.pivot = new Vector2(0, .5f);

        var wood = Paper(preparation, 216, 0, 216, 84);
        wood.name = "Start next wave";
        wood.sprite = frame;
        wood.pixelsPerUnitMultiplier = .36f;
        wood.raycastTarget = true;
        var start = wood.gameObject.AddComponent<UnityEngine.UI.Button>();
        start.targetGraphic = wood;
        start.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = start.colors;
        colors.highlightedColor = new Color32(255, 227, 159, 255);
        colors.pressedColor = new Color32(160, 148, 135, 255);
        colors.fadeDuration = .07f;
        start.colors = colors;
        start.onClick.AddListener(() =>
        {
            if (Time.timeScale > 0 && WaveManager.Instance.Preparation.TryStartNow())
                VoyageSounds.Current?.MenuClick();
        });
        var caption = Caption(wood.transform, "Start", 0, 0, 178, 52, 33);
        caption.text = "Start now";
        caption.color = new Color32(255, 229, 155, 255);
    }

    private void UpdatePreparation()
    {
        var manager = WaveManager.Instance;
        UpdateMerchant(manager);
        var timer = manager ? manager.Preparation : null;
        if (timer == null || !timer.Active || timer.Shopping || Time.timeScale == 0f)
        {
            if (preparation && preparation.gameObject.activeSelf) preparation.gameObject.SetActive(false);
            return;
        }

        if (!preparation) BuildPreparation();
        int waveNumber = manager.currentWave + 1;
        int seconds = Mathf.CeilToInt(timer.Remaining);
        if (!preparation.gameObject.activeSelf || shownWave != waveNumber)
        {
            preparation.gameObject.SetActive(true);
            shownWave = waveNumber;
            shownSeconds = -1;
            waveCleared.text = $"Wave {waveNumber} cleared";
            waveReward.text = $"+{timer.Reward}";
        }
        if (shownSeconds != seconds)
        {
            shownSeconds = seconds;
            bool boss = waveNumber < manager.waves.Count && manager.waves[waveNumber]?.bossPrefab;
            waveCountdown.color = boss ? new Color32(148, 32, 18, 255) : Ink;
            waveCountdown.text = boss ? $"Boss wave {waveNumber + 1} in {seconds}s" : $"Wave {waveNumber + 1} in {seconds}s";
        }
        timeLeft.sizeDelta = new Vector2(256 * timer.Remaining / WavePreparation.Duration, 5);
    }

    private void BuildNotice()
    {
        notice = new GameObject("Level bonuses", typeof(RectTransform), typeof(CanvasGroup))
            .GetComponent<RectTransform>();
        Center(notice, player.levelText.canvas.rootCanvas.transform);
        notice.sizeDelta = new Vector2(510, 160);
        noticeGroup = notice.GetComponent<CanvasGroup>();
        noticeGroup.blocksRaycasts = noticeGroup.interactable = false;
        var gold = new Color32(255, 220, 86, 255);
        heading = Caption(notice, "Level", 0, 52, 248, 56, 42, true);
        heading.color = gold;
        heading.font = pixelFont;
        combat = Caption(notice, "Weapons", 0, 7, 495, 42, 32, true);
        hull = Caption(notice, "Health", 0, -30, 495, 42, 31, true);
        hull.color = new Color32(159, 255, 189, 255);
        mastery = Caption(notice, "Primary", 0, -68, 495, 42, 31, true);
        mastery.color = gold;
        foreach (var label in new[] { combat, hull, mastery })
            label.GetComponent<Outline>().effectDistance = new Vector2(2, -2);
        for (int side = -1; side <= 1; side += 2)
        {
            Block(notice, "Rule", side * 155, 52, 60, 3, gold);
            Block(notice, "Diamond", side * 191, 52, 10, 10, gold)
                .rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
    }

    private void ShowBonuses(LevelBonuses.Summary gain)
    {
        if (!isActiveAndEnabled) return;
        if (!notice) BuildNotice();
        view = Camera.main;
        heading.text = $"LEVEL {player.currentLevel}";
        combat.text = $"+{gain.Levels * LevelBonuses.DamagePercent}% Damage    +{gain.Levels * LevelBonuses.RatePercent}% Fire Rate";
        string capacity = gain.ExtraHealth > 0 ? $"+{gain.ExtraHealth} Max HP" : "";
        string heal = gain.Restored > 0 ? $"+{gain.Restored} HP" : "";
        hull.text = (capacity + "    " + heal).Trim();
        string weapon = gain.Weapon switch
        {
            ShipStat.HandCannonDamage => "Hand Cannon",
            ShipStat.DoubleCannonDamage => "Side Cannons",
            ShipStat.BarrelDamage => "Barrel",
            _ => null
        };
        mastery.text = weapon == null ? "" : $"+{gain.PrimaryDamage}% {weapon} Damage";
        mastery.rectTransform.anchoredPosition = new Vector2(0, hull.text.Length == 0 ? -30 : -68);
        noticeStart = Time.time;
        notice.gameObject.SetActive(true);
        UpdateNotice();
    }

    private void UpdateNotice()
    {
        float age = Time.time - noticeStart;
        if (!view || age >= 2.4f || !player.playerStats.InVoyage || player.playerStats.currentHealth <= 0 ||
            (PlayerHealth.Instance && PlayerHealth.Instance.HasWon))
        {
            notice.gameObject.SetActive(false);
            return;
        }

        var canvas = (RectTransform)notice.parent;
        Vector3 point = view.WorldToViewportPoint(player.transform.position);
        float rise = Mathf.SmoothStep(0, 1, age / .32f);
        // Keep the last line above the expanding gold ring, even on milestone levels.
        float offset = string.IsNullOrEmpty(mastery.text) ? 268 : 332;
        float y = (point.y - .5f) * canvas.rect.height + offset + 28 * rise + 12 * age;
        float limit = Mathf.Max(0, canvas.rect.height * .5f - 94);
        notice.anchoredPosition = new Vector2((point.x - .5f) * canvas.rect.width, Mathf.Min(y, limit));
        notice.localScale = Vector3.one * Mathf.Lerp(.86f, 1, rise);
        noticeGroup.alpha = Mathf.Clamp01(.4f + age * 6) * Mathf.SmoothStep(1, 0, (age - 1.85f) / .55f);
    }

    private RectTransform mapPanel;
    private VoyageMap chart;
    private Text damageRate, enemiesLeft;
    private float nextMapUpdate;

    private void UpdateMap()
    {
        var waves = WaveManager.Instance;
        bool show = waves && waves.Run != null && waves.CombatActive && !book && Time.timeScale > 0;
        if (!show)
        {
            if (mapPanel && mapPanel.gameObject.activeSelf) mapPanel.gameObject.SetActive(false);
            return;
        }
        if (!mapPanel)
        {
            var canvas = player.levelText.canvas.rootCanvas.transform;
            mapPanel = Paper(canvas, -134, 168, 242, 310).rectTransform;
            mapPanel.name = "Combat map";
            mapPanel.anchorMin = mapPanel.anchorMax = new Vector2(1, 0);
            mapPanel.SetAsLastSibling();
            chart = new GameObject("Minimap", typeof(RectTransform), typeof(VoyageMap)).GetComponent<VoyageMap>();
            chart.raycastTarget = false;
            var rect = chart.rectTransform;
            Center(rect, mapPanel);
            Place(rect, 0, 36, 280, 280);
            rect.localScale = Vector3.one * .7f;

            var divider = new Color32(121, 71, 37, 160);
            Block(mapPanel, "Rule", 0, -70, 194, 2, divider);
            Block(mapPanel, "Divider", -10, -104, 2, 48, divider);
            ShopLabel(mapPanel, "DPS", -55, -89, 84, 26, 22, Ink);
            ShopLabel(mapPanel, "Enemies left", 45, -89, 104, 26, 22, Ink);
            damageRate = Caption(mapPanel, "Damage per second", -55, -118, 84, 32, 28);
            enemiesLeft = Caption(mapPanel, "Remaining enemies", 45, -118, 104, 32, 28);
        }
        if (mapPanel.gameObject.activeSelf && Time.time < nextMapUpdate) return;
        mapPanel.gameObject.SetActive(true);
        nextMapUpdate = Time.time + .1f;
        enemiesLeft.text = chart.Refresh(waves, player.transform.position).ToString();
        damageRate.text = waves.Run.Log.Dps(Time.time).ToString("N0");
    }

    private void OnDisable()
    {
        if (mapPanel) mapPanel.gameObject.SetActive(false);
        CloseLog();
        CloseComboMenu();
        CloseEvolution();
        CloseShop();
        HideVisitors();
        if (notice) notice.gameObject.SetActive(false);
        if (preparation) preparation.gameObject.SetActive(false);
    }

    private void StyleBoss(BossHealthBar boss)
    {
        var root = (RectTransform)boss.transform;
        var border = root.Find("Border");
        if (!border || !boss.fill) return;
        border.gameObject.SetActive(false);
        root.sizeDelta = new Vector2(930, 32);
        var well = Block(root, "Boss hull", 0, 0, 942, 42, Ink);
        well.transform.SetAsFirstSibling();
        Paper(root, 0, 0, 1000, 80);
        Place(boss.fill.rectTransform, 0, 0, 0, 0);
        if (root.Find("Image") is RectTransform portrait)
            Place(portrait, -480, 12, 144, 144);
    }

    private Image Paper(Transform parent, float x, float y, float width, float height)
    {
        var image = new GameObject("Parchment", typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.transform.SetAsFirstSibling();
        image.raycastTarget = false;
        image.sprite = parchment;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = .78f;
        Place(image.rectTransform, x, y, width, height);
        return image;
    }

    private RawImage Icon(Transform parent, string name, int index, float x, float y, float size)
    {
        var image = Block(parent, name, x, y, size, size, Color.white);
        image.texture = icons;
        image.uvRect = new Rect(index / 3f, 0, 1f / 3f, 1);
        return image;
    }

    private static RawImage Block(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = new GameObject(name, typeof(RawImage)).GetComponent<RawImage>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        image.color = color;
        Place(image.rectTransform, x, y, w, h);
        return image;
    }

    private static void Center(RectTransform rect, Transform parent)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private Text Caption(Transform parent, string name, float x, float y, float w, float h, int size, bool light = false)
    {
        var label = new GameObject(name, typeof(Text)).GetComponent<Text>();
        Label(label, parent, x, y, w, h, size, light);
        return label;
    }

    private void Label(Text label, Transform parent, float x, float y, float w, float h, int size, bool light = false)
    {
        Center(label.rectTransform, parent);
        Place(label.rectTransform, x, y, w, h);
        Style(label, size, light);
    }

    private void Style(Text label, int size, bool light)
    {
        label.font = lettering;
        label.fontStyle = FontStyle.Normal;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = label.fontSize = size;
        label.color = light ? Cream : Ink;
        label.raycastTarget = false;
        var outline = label.GetComponent<Outline>();
        if (light && !outline) outline = label.gameObject.AddComponent<Outline>();
        if (!outline) return;
        outline.enabled = light;
        outline.effectColor = Ink;
        outline.effectDistance = Vector2.one * (size >= 40 ? 2 : 1);
    }

    private Text chestHint;

    private void UpdateChestHint()
    {
        var chest = WaveManager.Instance?.WaterChest;
        if (!chest || chest.Targeted || Time.timeScale <= 0)
        {
            if (chestHint) chestHint.transform.parent.gameObject.SetActive(false);
            return;
        }
        var canvas = (RectTransform)player.levelText.canvas.rootCanvas.transform;
        if (!chestHint)
        {
            var sign = WoodButton(canvas, "Floating chest", 0, 0, 264, 56);
            chestHint = ShopLabel(sign.transform, "Harpoon hint", 0, 0, 236, 44, 27, Brass);
        }
        var root = (RectTransform)chestHint.transform.parent;
        var point = Camera.main.WorldToViewportPoint(chest.transform.position);
        root.gameObject.SetActive(point.x > 0 && point.x < 1 && point.y > 0 && point.y < 1);
        root.anchoredPosition = new Vector2((point.x - .5f) * canvas.rect.width,
            (point.y - .5f) * canvas.rect.height + 78);
        bool near = Vector2.Distance(chest.transform.position, player.transform.position) <= new HarpoonStats(player.playerStats).Reach;
        chestHint.text = near ? $"{chest.Reward.Name}  /  Right click" : "Move closer";
    }

    private void LateUpdate()
    {
        bool inPort = !player.playerStats.InVoyage;
        if (comboPanel && (!inPort || Time.timeScale <= 0)) CloseComboMenu();
        if (Debug.isDebugBuild && inPort && Time.timeScale > 0 && Input.GetKeyDown(KeyCode.F2)) ToggleComboMenu();
        if (coinFrame.gameObject.activeSelf == inPort) coinFrame.gameObject.SetActive(!inPort);
        if (!inPort && shownLuck != player.playerStats.luck)
        {
            shownLuck = player.playerStats.luck;
            float bonus = (VoyageLuck.GoldMultiplier(shownLuck) - 1f) * 100f;
            lootRate.text = $"Luck {shownLuck:0.#}   /   Gold {bonus:+0.#;-0.#;0}%";
        }
        if (soulFrame.gameObject.activeSelf != inPort) soulFrame.gameObject.SetActive(inPort);
        if (inPort && CoinManager.instance && shownSouls != CoinManager.instance.Souls.Balance)
        {
            shownSouls = CoinManager.instance.Souls.Balance;
            soulBalance.text = $"Souls {shownSouls}";
        }
        UpdateLog();
        UpdateMap();
        UpdatePreparation();
        UpdateChestHint();
        UpdateSupplyTimers(WaveManager.Instance?.Run?.Supplies);
        if (notice && notice.gameObject.activeSelf) UpdateNotice();
        if (level != player.currentLevel)
        {
            level = player.currentLevel;
            player.levelText.text = $"Lv. {level}";
        }
        if (xp != player.currentXP || target != player.xpToNextLevel)
        {
            xp = player.currentXP;
            target = player.xpToNextLevel;
            experience.text = $"XP   {xp} / {target}";
        }
        int rate = Mathf.FloorToInt(bar.playerStats.lifeRegen);
        if (rate != recovery)
        {
            recovery = rate;
            regen.text = $"{rate:+0;-0;0} HP/s";
            regen.color = rate > 0 ? new Color32(21, 86, 54, 255) : Ink;
        }
        float next = bar.slider.normalizedValue;
        if (next < health) hold = .25f;
        health = next;
        hold -= Time.deltaTime;
        if (health > remaining) remaining = health;
        else if (hold <= 0) remaining = Mathf.MoveTowards(remaining, health, Time.deltaTime);
        trail.rectTransform.sizeDelta = new Vector2(306 * remaining, 30);
        liquid.rectTransform.sizeDelta = new Vector2(306 * health, 30);
        liquid.uvRect = new Rect(Time.time * .07f % 1, 0, health, 1);
        float pulse = health > 0 && health <= .4f ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 9)), 4) : 0;
        heart.rectTransform.localScale = Vector3.one * (1 + pulse * .09f);
        heart.color = Color.Lerp(Color.white, new Color(1, .55f, .48f), pulse);
    }

    private void OnDestroy()
    {
        if (mapPanel) Destroy(mapPanel.gameObject);
        if (secretLine) Destroy(secretLine.gameObject);
        if (player) player.LevelGained -= ShowBonuses;
        if (notice) Destroy(notice.gameObject);
        if (preparation) Destroy(preparation.gameObject);
        foreach (var ship in visitors) if (ship) Destroy(ship.gameObject);
        foreach (var target in visitButtons) if (target) Destroy(target.gameObject);
        if (shop) Destroy(shop.gameObject);
        Destroy(glass);
    }
}
