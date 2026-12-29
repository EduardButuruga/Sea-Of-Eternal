using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class SeaAtmosphere : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sea;
    [SerializeField] private Shader waterShader;
    [SerializeField] private Shader mistShader;

    private Camera view;
    private Material original, water, mist;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        if (sea && waterShader && waterShader.isSupported)
        {
            original = sea.sharedMaterial;
            water = new Material(waterShader);
            sea.sharedMaterial = water;
        }
        if (mistShader && mistShader.isSupported)
            mist = new Material(mistShader);
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!mist)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Vector3 center = view.transform.position;
        float height = 2f * view.orthographicSize;
        mist.SetVector("_View", new Vector4(center.x, center.y, height * view.aspect, height));
        Graphics.Blit(source, destination, mist);
    }

    private void OnDisable()
    {
        if (sea && water && sea.sharedMaterial == water)
            sea.sharedMaterial = original;
        Destroy(water);
        Destroy(mist);
    }
}
