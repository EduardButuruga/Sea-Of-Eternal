using UnityEngine;
using UnityEngine.UI;

public sealed class VoyageHud : MaskableGraphic
{
    private Slider hull;
    private PlayerXp xp;
    private Text number;
    private int level = -1;
    private float health = -1, trail, hold, pulse;
    private static readonly Color32 Ink = new(32, 21, 17, 255);
    private static readonly Color32 Bronze = new(150, 88, 42, 255);
    private static readonly Color32 Gold = new(255, 215, 133, 255);

    public static void Build(HealthBar bar)
    {
        var root = (RectTransform)bar.transform;
        var timer = root.parent.Find("TimerText")?.GetComponent<Text>();
        var player = bar.playerStats.GetComponent<PlayerXp>();
        if (!timer || !player) return;

        root.anchoredPosition = new Vector2(247, -68);
        root.sizeDelta = new Vector2(292, 34);
        bar.slider.interactable = false;
        bar.fill.enabled = false;
        root.Find("Heart").gameObject.SetActive(false);
        root.Find("Border").gameObject.SetActive(false);

        var hud = new GameObject("Voyage instruments", typeof(RectTransform), typeof(VoyageHud)).GetComponent<VoyageHud>();
        hud.rectTransform.SetParent(root, false);
        hud.rectTransform.SetAsFirstSibling();
        hud.rectTransform.sizeDelta = new Vector2(400, 100);
        hud.rectTransform.pivot = new Vector2(.125f, .5f);
        hud.rectTransform.anchoredPosition = new Vector2(-178, 0);
        hud.raycastTarget = false;
        hud.xp = player;
        hud.hull = bar.slider;

        hud.number = new GameObject("Level", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        hud.number.rectTransform.SetParent(hud.transform, false);
        hud.number.rectTransform.anchorMin = hud.number.rectTransform.anchorMax = hud.rectTransform.pivot;
        hud.number.rectTransform.anchoredPosition = Vector2.zero;
        hud.number.font = timer.font;
        Label(hud.number, 54, 28, Ink);
        Label(bar.healthText, 276, 22, new Color32(255, 245, 219, 255));
        bar.healthText.rectTransform.anchoredPosition = Vector2.zero;
        bar.healthText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -2);
        Label(timer, 286, 20, Gold);
        timer.rectTransform.anchoredPosition = new Vector2(247, -113);
        timer.GetComponent<Outline>().effectDistance = new Vector2(2, -2);
    }

    private static void Label(Text text, float width, int size, Color32 tint)
    {
        text.rectTransform.sizeDelta = new Vector2(width, 38);
        text.alignment = TextAnchor.MiddleCenter;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = text.fontSize = size;
        text.color = tint;
        text.raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (level != xp.currentLevel)
        {
            level = xp.currentLevel;
            number.text = level.ToString();
        }

        float next = hull.normalizedValue;
        if (next == health && trail == health && pulse == 0 && (next > .4f || next == 0)) return;
        if (next < health) hold = .25f;
        health = next;
        hold -= Time.deltaTime;
        if (health > trail || hold <= 0) trail = Mathf.MoveTowards(trail, health, health > trail ? 1 : Time.deltaTime);
        pulse = health > 0 && health <= .4f ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 9)), 4) : 0;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Strip(20, 334, -25, 24, Ink, Ink);
        Strip(20, 331, -22, 22, Bronze, Gold);
        Strip(20, 328, -19, 19, Ink, Ink);
        Strip(32, 324, -16, 16, new Color32(66, 32, 28, 255), Ink);
        Strip(32, 32 + 292 * trail, -16, 16, Bronze, Gold);
        float end = 32 + 292 * health;
        Strip(32, end, -16, 16, new Color32(93, 8, 24, 255), new Color32(244, 61, 43, 255));
        Strip(32, end, 10, 14, new Color32(255, 183, 116, 10), new Color32(255, 212, 153, 135));
        for (int i = 1; i < 4; i++)
            Strip(31 + 73 * i, 33 + 73 * i, -19, -12, Bronze, Gold);

        float r = 41 + pulse * 3;
        Disc(0, 0, r + 2, Ink, Ink);
        Disc(0, 0, r, Bronze, Gold);
        Disc(0, 0, r - 3, Ink, Bronze);
        Disc(0, 0, 31, Gold, Gold);
        Disc(0, 0, 29, Ink, Ink);
        Disc(0, 0, 27, new Color32(194, 123, 54, 255), new Color32(255, 236, 164, 255));
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6;
            Disc(Mathf.Cos(angle) * 35, Mathf.Sin(angle) * 35, 2, Bronze, Gold, 8);
        }

        void Strip(float left, float right, float bottom, float top, Color32 low, Color32 high)
        {
            if (right <= left) return;
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left, bottom), low, Vector2.zero);
            mesh.AddVert(new Vector2(left, top), high, Vector2.zero);
            mesh.AddVert(new Vector2(right, top), high, Vector2.zero);
            mesh.AddVert(new Vector2(right, bottom), low, Vector2.zero);
            mesh.AddTriangle(n, n+1, n+2);
            mesh.AddTriangle(n, n+2, n+3);
        }

        void Disc(float x, float y, float radius, Color32 low, Color32 high, int segments = 72)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x, y), Color32.Lerp(low, high, .5f), Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float a = i * 2 * Mathf.PI / segments;
                float t = Mathf.Sin(a);
                mesh.AddVert(new Vector2(x + radius * Mathf.Cos(a), y + radius * t),
                    Color32.Lerp(low, high, .5f + .5f * t), Vector2.zero);
                if (i > 0) mesh.AddTriangle(n, n+i+1, n+i);
            }
        }
    }
}
