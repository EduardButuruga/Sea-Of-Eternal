using UnityEngine;

public class AuxiliarObjects : MonoBehaviour
{
    public GameObject foam;
    public PlayerCtrl playerCtrl;
    [SerializeField] private Shader wakeShader;
    private Material wakeMaterial;
    private ParticleSystem wake;
    private ShipMotion motion;
    private Vector2 previous;
    private float remainder;
    private Unity.Mathematics.Random random;

    private void Start()
    {
        previous = transform.position;
        motion = GetComponent<ShipMotion>();
        random = new Unity.Mathematics.Random(1739);
        if (!foam) return;
        // The animated foam object uses mesh particles. Keep its saved settings intact.
        foam.SetActive(false);
        var emitter = new GameObject("Wake");
        emitter.transform.SetParent(transform, false);
        wake = emitter.AddComponent<ParticleSystem>();
        wake.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = wake.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 900;
        main.gravityModifier = 0;
        var shape = wake.shape;
        shape.enabled = false;
        var emission = wake.emission;
        emission.enabled = false;
        var size = wake.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
            new Keyframe(0, .45f), new Keyframe(.24f, 1), new Keyframe(1, .2f)));
        var fade = wake.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(.5f, .4f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var particles = wake.GetComponent<ParticleSystemRenderer>();
        if (wakeShader && wakeShader.isSupported)
        {
            wakeMaterial = new Material(wakeShader);
            particles.sharedMaterial = wakeMaterial;
        }
        particles.renderMode = ParticleSystemRenderMode.Billboard;
        particles.alignment = ParticleSystemRenderSpace.View;
        particles.sortingOrder = -1;
        wake.Play();
    }

    private void OnDestroy()
    {
        if (wake) Destroy(wake.gameObject);
        Destroy(wakeMaterial);
    }

    private void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 delta = position - previous;
        previous = position;
        float distance = delta.magnitude;
        bool enemy = motion && motion.IsEnemy;
        if (!wake || (enemy ? !motion.Visible : !playerCtrl || playerCtrl.isInPort) || Time.deltaTime <= 0 ||
            distance < .04f * Time.deltaTime || distance > 1f) return;

        Vector2 forward = delta / distance;
        Vector2 side = new Vector2(-forward.y, forward.x);
        float speed = Mathf.Clamp01(distance / Time.deltaTime / 2f);
        // The hull sits below the sprite pivot, especially in the broadside views.
        float waterline = Mathf.Lerp(.5f, .98f, forward.x * forward.x);
        float scale = enemy ? motion.HullScale : 1;
        Vector2 center = enemy ? motion.ContactPoint(Vector2.down * motion.Waterline)
                               : position + Vector2.down * waterline;
        // Emit by distance so the trail stays continuous at different frame rates.
        remainder += distance;
        while (remainder >= .026f)
        {
            remainder -= .026f;
            Vector2 origin = center - forward * (remainder + .55f * scale);
            for (int lane = -1; lane <= 1; lane++)
            {
                float offset = (lane * .24f + random.NextFloat(-.16f, .16f)) * scale;
                var bubble = new ParticleSystem.EmitParams
                {
                    rotation3D = Vector3.zero,
                    position = origin + side * offset,
                    velocity = side * (lane * random.NextFloat(.22f, .45f) + random.NextFloat(-.1f, .1f))
                               - forward * random.NextFloat(.04f, .24f),
                    startSize = random.NextFloat(.09f, .31f) * (.6f + .4f * speed) * Mathf.Sqrt(scale),
                    startLifetime = random.NextFloat(1.05f, 2.45f),
                    startColor = new Color(.73f, .96f, 1, lane == 0 ? .42f : .61f)
                };
                wake.Emit(bubble, 1);
            }
        }
    }
}
