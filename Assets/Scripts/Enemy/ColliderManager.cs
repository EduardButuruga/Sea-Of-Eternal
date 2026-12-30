using UnityEngine;

public class EnemyColliderManager : MonoBehaviour
{
    [System.Serializable]
    public class DirectionalCollider
    {
        public string spriteName;
        public GameObject colliderObject;
    }

    public DirectionalCollider[] directionalColliders;
    public Collider2D ActiveCollider { get; private set; }

    private string currentSpriteName = "";

    void Start()
    {
        DeactivateAllColliders();
    }

    public void SetDirection(string spriteName)
    {
        if (currentSpriteName == spriteName) return;

        currentSpriteName = spriteName;
        DeactivateAllColliders();
        ActivateCollider(spriteName);
    }

    private void DeactivateAllColliders()
    {
        ActiveCollider = null;
        foreach (var collider in directionalColliders)
        {
            collider.colliderObject.SetActive(false);
        }
    }

    private void ActivateCollider(string spriteName)
    {
        foreach (var collider in directionalColliders)
        {
            if (collider.spriteName == spriteName)
            {
                collider.colliderObject.SetActive(true);
                ActiveCollider = collider.colliderObject.GetComponent<Collider2D>();
                break;
            }
        }
    }
}
