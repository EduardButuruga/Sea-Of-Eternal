using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DamagePopUP : MonoBehaviour
{
    private HordePool pool;
    private GameObject sourcePrefab;

    private static DamagePopUP Spawn(Vector3 point)
    {
        var prefab = GameAssets.i.pfDamagePopup.gameObject;
        var pool = WaveManager.Instance?.Horde;
        var item = pool != null ? pool.Rent(prefab, point, Quaternion.identity, out _)
            : Instantiate(prefab, point, Quaternion.identity);
        var popup = item.GetComponent<DamagePopUP>();
        popup.pool = pool;
        popup.sourcePrefab = prefab;
        return popup;
    }

    public static DamagePopUP Create(Vector3 position, int damageAmount, bool isCriticalHit, Vector3 offset)
    {
        var damagePopup = Spawn(position + offset);
        damagePopup.Setup(damageAmount, isCriticalHit);
        return damagePopup;
    }

    public static DamagePopUP Create(Vector3 position, int damageAmount, Vector3 offset)
    {
        var damagePopup = Spawn(position + offset);
        damagePopup.Setup(damageAmount);
        return damagePopup;
    }

    private static int sortingOrder;
    private const float DISSAPEAR_TIMER_MAX = 0.3f;
    private TextMeshPro textMesh;
    private float dissapearTimer;
    private Color textColor;
    private Vector3 moveVector;

    private void Awake()
    {
        textMesh = transform.GetComponent<TextMeshPro>();
    }

    public void Setup(int damageAmount, bool isCriticalHit)
    {
        textMesh.SetText(damageAmount.ToString());
        if (!isCriticalHit)
        {
            //Normal hit
            textMesh.fontSize = 8.5f;
            textColor = Color.yellow;
        }
        else
        {
            //Critical hit
            textMesh.fontSize = 11f;
            ColorUtility.TryParseHtmlString("#b20000", out textColor);
        }
        textMesh.color = textColor;
        dissapearTimer = DISSAPEAR_TIMER_MAX;
        sortingOrder++;
        textMesh.sortingOrder = sortingOrder;
        moveVector = new Vector3(0.7f, 1) * 10f;
    }

    public void Setup(int damageAmount)
    {
        textMesh.SetText(damageAmount.ToString());
            //Normal hit
            textMesh.fontSize = 8.5f;
            textColor = Color.yellow;
        

        textMesh.color = textColor;
        dissapearTimer = DISSAPEAR_TIMER_MAX;
        sortingOrder++;
        textMesh.sortingOrder = sortingOrder;
        moveVector = new Vector3(0.7f, 1) * 10f;
    }

    private void Update()
    {
        transform.position += moveVector * Time.deltaTime;
        moveVector -= moveVector * 8f * Time.deltaTime;
        if (dissapearTimer > DISSAPEAR_TIMER_MAX * .5f)
        {
            //First half of the popup
            float increaseScaleAmount = 1f;
            transform.localScale += Vector3.one * increaseScaleAmount * Time.deltaTime;
        }
        else
        {
            //Second half of the popup
            float decreaseScaleAmount = 1f;
            transform.localScale -= Vector3.one * decreaseScaleAmount * Time.deltaTime;
        }
        dissapearTimer -= Time.deltaTime;
        if (dissapearTimer < 0)
        {
            //Start dissapearing
            float dissapearSpeed = 10f;
            textColor.a -= dissapearSpeed * Time.deltaTime;
            textMesh.color = textColor;
            if (textColor.a < 0)
            {
                if (pool == null) Destroy(gameObject);
                else pool.Return(sourcePrefab, gameObject);
            }
        }
    }
}
