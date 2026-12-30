using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class MenuSeascape : MonoBehaviour
{
    [SerializeField] private Sprite title;
    [SerializeField] private Shader seaShader;
    private static readonly int MenuTime = Shader.PropertyToID("_MenuTime");
    private Material sea;

    private void Awake()
    {
        var logo = new GameObject("Sea Of Eternal", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        logo.gameObject.layer = gameObject.layer;
        logo.transform.SetParent(transform, false);
        logo.transform.SetAsFirstSibling();
        logo.sprite = title;
        logo.preserveAspect = true;
        logo.raycastTarget = false;
        var rect = logo.rectTransform;
        rect.anchorMin = new Vector2(0.19f, 0.59f);
        rect.anchorMax = new Vector2(0.87f, 0.98f);
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;

        sea = new Material(seaShader);
        GetComponent<Image>().material = sea;
    }

    private void Update()
    {
        sea.SetFloat(MenuTime, Time.unscaledTime);
    }

    private void OnDestroy()
    {
        Destroy(sea);
    }
}
