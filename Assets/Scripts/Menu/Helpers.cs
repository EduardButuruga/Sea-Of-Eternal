using UnityEngine;
using UnityEngine.UI;

public class Helpers : MonoBehaviour
{
    public PlayerCtrl playerCtrl;
    [SerializeField] private RectTransform hud;
    [SerializeField] private Sprite infoIcon;

    private const string HiddenKey = "Port.HideInstructions";
    private Button toggle;
    private bool hidden;
    private bool available;
    private bool CanShow => playerCtrl.isInPort && Time.timeScale > 0;

    private void Awake()
    {
        hidden = PlayerPrefs.GetInt(HiddenKey, 0) != 0;
        var item = new GameObject("Port Info", typeof(RectTransform), typeof(Image), typeof(Button));
        item.layer = hud.gameObject.layer;
        var rect = (RectTransform)item.transform;
        rect.SetParent(hud, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
        rect.anchoredPosition = new Vector2(-72, 76);
        rect.sizeDelta = new Vector2(80, 80);
        var icon = item.GetComponent<Image>();
        icon.sprite = infoIcon;
        toggle = item.GetComponent<Button>();
        toggle.targetGraphic = icon;
        toggle.onClick.AddListener(ToggleInstructions);
    }

    private void OnEnable() => Refresh();

    private void Update()
    {
        if (available != CanShow) Refresh();
    }

    private void ToggleInstructions()
    {
        hidden = !hidden;
        PlayerPrefs.SetInt(HiddenKey, hidden ? 1 : 0);
        VoyageSounds.Current?.MenuClick();
        Refresh();
    }

    private void Refresh()
    {
        available = CanShow;
        toggle.gameObject.SetActive(available);
        toggle.image.color = hidden ? new Color(.69f, .84f, 1f) : Color.white;
        foreach (Transform child in transform)
            child.gameObject.SetActive(available && !hidden);
    }

    private void OnDisable()
    {
        if (toggle) toggle.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (toggle) Destroy(toggle.gameObject);
    }
}
