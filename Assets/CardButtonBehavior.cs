using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardButtonBehavior : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform rect;
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Outline glow;
    private Image flash;
    private bool hovering;
    private bool selected;
    private bool hasSelection;
    private float scale = 1f;
    private float selectedAt;
    private float phase;
    private bool dealing;
    private float dealStart;
    private Vector2 destination;

    public void Deal(float delay)
    {
        destination = rect.anchoredPosition;
        dealStart = Time.unscaledTime + delay;
        dealing = true;
        Update();
    }

    private void Awake()
    {
        rect = (RectTransform)transform;
        baseScale = rect.localScale;
        baseRotation = rect.localRotation;
        phase = rect.GetSiblingIndex() * 2.1f;

        glow = gameObject.AddComponent<Outline>();
        glow.effectDistance = new Vector2(6f, -6f);
        glow.enabled = false;

        flash = new GameObject("SelectionFlash", typeof(Image)).GetComponent<Image>();
        flash.raycastTarget = false;
        flash.rectTransform.SetParent(rect, false);
        flash.rectTransform.SetAsFirstSibling();
        flash.rectTransform.anchorMin = Vector2.zero;
        flash.rectTransform.anchorMax = Vector2.one;
        flash.rectTransform.sizeDelta = Vector2.zero;
        flash.enabled = false;
    }

    public void ShowOffer()
    {
        selected = hasSelection = false;
        scale = 1f;
        rect.localScale = baseScale;
        rect.localRotation = baseRotation;
        glow.enabled = flash.enabled = false;
        flash.sprite = GetComponent<Image>().sprite;
    }

    public void SetSelection(bool chosen)
    {
        if (chosen && !selected)
        {
            selectedAt = Time.unscaledTime;
            VoyageSounds.Current?.CardLift();
        }
        selected = chosen;
        hasSelection = true;
        glow.enabled = chosen;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hovering) return;
        hovering = true;
        VoyageSounds.Current?.CardHover();
    }

    public void OnPointerExit(PointerEventData eventData) => hovering = false;
    private void OnDisable()
    {
        hovering = false;
        if (!dealing) return;
        dealing = false;
        rect.anchoredPosition = destination;
        rect.localScale = baseScale;
        rect.localRotation = baseRotation;
    }

    private void Update()
    {
        float time = Time.unscaledTime;
        if (dealing)
        {
            float t = Mathf.SmoothStep(0, 1, (time - dealStart) / .72f);
            float arc = Mathf.Sin(t * Mathf.PI);
            rect.anchoredPosition = destination * t + Vector2.up * (45 * (1 - t) + 165 * arc);
            rect.localRotation = baseRotation * Quaternion.Euler(0, 0, -destination.x * .04f * arc);
            rect.localScale = baseScale * t;
            dealing = t < 1;
            return;
        }
        float blend = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        float target = hasSelection ? 0.86f : 1f;
        if (hovering) target += 0.08f;
        if (selected)
        {
            float age = time - selectedAt;
            target = 1.16f + 0.09f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / 0.24f));
            glow.effectColor = new Color(1f, 0.78f, 0.25f, 0.76f + 0.18f * Mathf.Cos(age * 5f));
            flash.color = new Color(1f, 0.93f, 0.59f, 0.38f * Mathf.Clamp01(1f - age / 0.32f));
        }
        flash.enabled = selected && time - selectedAt < 0.32f;

        float shake = hovering || selected ? 0f : 0.8f * Mathf.Sin(time * 5f + phase)
            + 0.25f * Mathf.Sin(time * 13f + phase);
        scale = Mathf.Lerp(scale, target, blend);
        rect.localScale = baseScale * scale;
        rect.localRotation = Quaternion.Lerp(rect.localRotation,
            baseRotation * Quaternion.Euler(0f, 0f, shake), blend);
    }
}
