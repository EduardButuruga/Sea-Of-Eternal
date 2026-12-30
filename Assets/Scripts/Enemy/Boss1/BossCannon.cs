using System.Collections;
using UnityEngine;

[System.Serializable]
public class CannonSettings
{
    public Transform bulletSpawnPoint;
    public int numberOfBullets = 5;
    public float bulletSpeed = 10f;
    public float attackSpeed = 1f; // Viteza de atac pentru tun
    public float damage = 10f; // Daunele tunului
    public float bulletSpread = 10f; // Unghiul de dispersie a ghiulelelor
}

public class BossCannon : MonoBehaviour
{
    public CannonSettings leftCannon;
    public CannonSettings rightCannon;
    public GameObject bulletPrefab;
    [SerializeField, Min(1)] private int minimumDamage = 1;
    private bool isFiring = false;
    public Animator boatAnimator; // Referința la Animator-ul bărcii

    private CannonBlast blast;

    void Start()
    {
        blast = GetComponent<CannonBlast>();
        StartFiring();
    }

    private void Fire(CannonSettings cannon, Vector2 baseDirection)
    {
        for (int i = 0; i < cannon.numberOfBullets; i++)
        {
            float angleOffset = (i - (cannon.numberOfBullets - 1) / 2f) * (cannon.bulletSpread / cannon.numberOfBullets); // Distribuie unghiul pe mai multe ghiulele
            Vector2 fireDirection = Quaternion.Euler(0, 0, angleOffset) * baseDirection;
            Renderer foreground = null;
            Vector3 muzzle = blast ? blast.FireBroadside(cannon, i, baseDirection, out foreground) : cannon.bulletSpawnPoint.position;
            FireBullet(muzzle, fireDirection, cannon.bulletSpeed, cannon.damage, foreground);
        }
    }

    private void FireBullet(Vector3 origin, Vector2 direction, float bulletSpeed, float damage, Renderer foreground)
    {
        Quaternion rotation = Quaternion.LookRotation(Vector3.forward, direction);
        Transform bulletTransform = Instantiate(bulletPrefab, origin, rotation).transform;
        if (foreground && bulletTransform.TryGetComponent(out SpriteRenderer shot))
        {
            shot.sortingLayerID = foreground.sortingLayerID;
            shot.sortingOrder = foreground.sortingOrder + 1;
        }

        Rigidbody2D rb = bulletTransform.GetComponent<Rigidbody2D>();
        rb.linearVelocity = direction * bulletSpeed;

        EnemyBullet cannonballScript = bulletTransform.GetComponent<EnemyBullet>();
        if (cannonballScript != null)
        {
            cannonballScript.SetDamage(damage, minimumDamage);
        }
    }

    private IEnumerator AutoFire()
    {
        while (isFiring)
        {
            float horizontal = boatAnimator.GetFloat("Horizontal");
            float vertical = boatAnimator.GetFloat("Vertical");

            Vector2 direction = new Vector2(horizontal, vertical).normalized;
            if (direction == Vector2.zero)
            {
                yield return null;
                continue;
            }

            // Calculează direcțiile de tragere pentru tunuri
            Vector2 leftDirection = Quaternion.Euler(0, 0, 90) * direction;
            Vector2 rightDirection = Quaternion.Euler(0, 0, -90) * direction;

            Fire(leftCannon, leftDirection);
            Fire(rightCannon, rightDirection);
            yield return new WaitForSeconds(1f / Mathf.Min(leftCannon.attackSpeed, rightCannon.attackSpeed));
        }
    }

    public void StartFiring()
    {
        isFiring = true;
        StartCoroutine(AutoFire());
    }

    public void StopFiring()
    {
        isFiring = false;
        StopCoroutine(AutoFire());
    }
}
