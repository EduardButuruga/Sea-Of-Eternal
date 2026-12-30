using UnityEngine;
using UnityEngine.UI;

public sealed class VoyageHud : MonoBehaviour
{
    private HealthBar bar;
    private PlayerXp player;
    private RawImage badge, liquid, trail, wavePlate;
    private Text number, regen, wave;
    private int level = -1, recovery = -1;
    private float health = -1, remaining, hold;
    private Texture2D coin, glass, rim, plate;

    public static void Build(HealthBar bar)
    {
        var root = (RectTransform)bar.transform;
        var wave = root.parent.Find("TimerText")?.GetComponent<Text>();
        var player = bar.playerStats.GetComponent<PlayerXp>();
        if (!wave || !player) return;
        var hud = root.gameObject.AddComponent<VoyageHud>();
        hud.bar = bar;
        hud.wave = wave;
        hud.player = player;
        hud.Create(root);
    }

    private void Create(RectTransform root)
    {
        coin = VoyageTextures.Medallion();
        glass = VoyageTextures.Liquid();
        rim = VoyageTextures.Frame(630, 78, false);
        plate = VoyageTextures.Frame(570, 54, true);
        bar.slider.interactable = false;
        bar.fill.enabled = false;
        root.Find("Heart").gameObject.SetActive(false);
        root.Find("Border").gameObject.SetActive(false);
        root.anchoredPosition = new Vector2(214, -49);
        root.sizeDelta = new Vector2(315, 39);

        var well = Paint(root, "Hull well", null, 0, 0, 307, 30);
        well.color = new Color32(68, 34, 30, 255);
        trail = Paint(root, "Damage", null, -153, 0, 0, 30);
        trail.color = new Color32(255, 222, 168, 235);
        liquid = Paint(root, "Health liquid", glass, -153, 0, 0, 30);
        liquid.rectTransform.pivot = trail.rectTransform.pivot = new Vector2(0, .5f);
        Paint(root, "Brass rim", rim, 0, 0, 315, 39);
        badge = Paint(root, "Level medallion", coin, -162, 0, 62, 62);
        number = Caption(badge.transform, "Level", 0, 0, 48, 36, 26);
        number.GetComponent<Shadow>().effectDistance = new Vector2(.5f, -.5f);
        number.color = new Color32(81, 46, 26, 255);
        number.GetComponent<Shadow>().effectColor = new Color(1, .9f, .6f, .65f);
        Style(bar.healthText, 24);
        bar.healthText.rectTransform.SetAsLastSibling();
        Place(bar.healthText.rectTransform, 15, 0, 268, 34);

        Style(wave, 19);
        wave.rectTransform.anchoredPosition = new Vector2(229, -92);
        wave.rectTransform.sizeDelta = new Vector2(270, 26);
        wavePlate = Paint(root, "Wave enamel", plate, 15, -43, 285, 27);
        // Keep the existing wave label in its original canvas and above the enamel.
        if (wave.transform.GetSiblingIndex() < root.GetSiblingIndex())
            wave.transform.SetSiblingIndex(root.GetSiblingIndex());

        regen = Caption(root, "Hull regeneration", 31, -73, 260, 30, 19);
        regen.alignment = TextAnchor.MiddleLeft;
        var cross = Paint(root, "Recovery seal", coin, -119, -73, 24, 24);
        Paint(cross.transform, "Vertical", null, 0, 0, 4, 13).color =
            Paint(cross.transform, "Horizontal", null, 0, 0, 13, 4).color = new Color32(47, 119, 72, 255);
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static RawImage Paint(Transform parent, string name, Texture texture, float x, float y, float w, float h)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        image.texture = texture;
        Place(image.rectTransform, x, y, w, h);
        return image;
    }

    private static Text Caption(Transform parent, string name, float x, float y, float w, float h, int size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(parent, false);
        Place(label.rectTransform, x, y, w, h);
        Style(label, size);
        return label;
    }

    private static void Style(Text label, int size)
    {
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = label.fontSize = size;
        label.color = new Color32(255, 238, 204, 255);
        label.raycastTarget = false;
        var shadow = label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Outline>();
        shadow.effectColor = new Color32(55, 33, 25, 235);
        shadow.effectDistance = new Vector2(1, -1.5f);
    }

    private void LateUpdate()
    {
        wavePlate.enabled = wave.isActiveAndEnabled && !string.IsNullOrEmpty(wave.text);
        if (level != player.currentLevel)
        {
            level = player.currentLevel;
            number.text = level.ToString();
        }
        int rate = Mathf.FloorToInt(bar.playerStats.lifeRegen);
        if (rate != recovery)
        {
            recovery = rate;
            regen.text = $"+{rate} HP/s";
            regen.color = rate > 0 ? new Color32(150, 236, 118, 255) : new Color32(255, 238, 204, 255);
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
        badge.rectTransform.localScale = Vector3.one * (1 + pulse * .09f);
        badge.color = Color.Lerp(Color.white, new Color(1, .55f, .48f), pulse);
    }

    private void OnDestroy()
    {
        Destroy(coin);
        Destroy(glass);
        Destroy(rim);
        Destroy(plate);
    }
}
