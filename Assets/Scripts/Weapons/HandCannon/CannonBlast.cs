using UnityEngine;

[RequireComponent(typeof(ShipMotion))]
public sealed class CannonBlast : MonoBehaviour
{
    [SerializeField] private CannonController cannon;
    [SerializeField] private Shader blastShader;
    private EnemyBattery battery;
    private ParticleSystemRenderer nearFlash;
    private ShipMotion motion;
    private ParticleSystem smoke, fire, farSmoke, farFire;
    private Material smokeMaterial, fireMaterial;
    private Unity.Mathematics.Random random;
    private bool pending;
    private Vector2 aim;
    private float elapsed = 1;

    private void Awake()
    {
        motion = GetComponent<ShipMotion>();
        if (motion.IsEnemy && TryGetComponent<BossCannon>(out _))
            battery = new EnemyBattery(motion);
        if ((!cannon && battery == null) || !blastShader || !blastShader.isSupported) return;
        random = new Unity.Mathematics.Random(7481);
        smokeMaterial = new Material(blastShader);
        fireMaterial = new Material(blastShader);
        smokeMaterial.EnableKeyword("PIXEL_MUZZLE");
        fireMaterial.EnableKeyword("PIXEL_MUZZLE");
        fireMaterial.SetFloat("_Fire", 1);
        smoke = MakeEmitter("Powder Smoke", smokeMaterial, false);
        fire = MakeEmitter("Muzzle Flash", fireMaterial, true);
        if (battery != null)
        {
            nearFlash = fire.GetComponent<ParticleSystemRenderer>();
            // Separate particle budgets keep a full broadside from clipping the other side.
            farSmoke = MakeEmitter("Far Powder Smoke", smokeMaterial, false, true);
            farFire = MakeEmitter("Far Muzzle Flash", fireMaterial, true, true);
        }
    }

    private ParticleSystem MakeEmitter(string label, Material material, bool fiery, bool behindHull = false)
    {
        var item = new GameObject(label);
        item.transform.SetParent(transform, false);
        item.layer = gameObject.layer;
        var system = item.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = battery == null ? 160 : 256;
        var shape = system.shape;
        shape.enabled = false;
        var emission = system.emission;
        emission.enabled = false;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        var curve = fiery
            ? new AnimationCurve(new Keyframe(0,.64f), new Keyframe(.33f,1), new Keyframe(1,.08f))
            : new AnimationCurve(new Keyframe(0,.14f), new Keyframe(.26f,.64f), new Keyframe(1,1.22f));
        size.size = new ParticleSystem.MinMaxCurve(1,curve);
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
            new[] { new GradientAlphaKey(fiery ? 1 : .22f,0), new GradientAlphaKey(1,.13f),
                    new GradientAlphaKey(.54f,.48f), new GradientAlphaKey(0,1) });
        fade.color = gradient;
        if (!fiery)
        {
            var drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.8f;
            var wind = system.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = .27f;
            wind.y = .58f;
            var spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-.67f,.67f);
        }
        var renderer = item.GetComponent<ParticleSystemRenderer>();
        var gun = cannon ? cannon.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        renderer.sortingLayerID = gun.sortingLayerID;
        int offset = behindHull ? -3 : battery == null ? 0 : 2;
        renderer.sortingOrder = gun.sortingOrder + offset + (fiery ? 2 : 1);
        renderer.sharedMaterial = material;
        system.Play();
        return system;
    }

    private void OnEnable()
    {
        if (cannon) cannon.Fired += QueueBlast;
    }

    private void OnDisable()
    {
        if (cannon) cannon.Fired -= QueueBlast;
        pending = false;
        elapsed = 1;
    }

    private void QueueBlast(Vector2 direction)
    {
        aim = direction;
        pending = true;
    }

    private void LateUpdate()
    {
        if (battery != null) return;
        // ShipMotion has already applied this frame's roll and reset the visual mount.
        var gun = motion.MountedCannon;
        if (!gun || !gun.enabled || !motion.isActiveAndEnabled || !fire)
        {
            pending = false;
            return;
        }
        elapsed = pending ? 0 : elapsed + Time.deltaTime;
        if (elapsed >= .42f) return;
        Transform mount = gun.transform;
        var shotRotation = Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
        bool wasLeft = mount.right.x < 0;
        mount.rotation = Quaternion.Slerp(shotRotation,mount.rotation,
            Mathf.SmoothStep(0,1,(elapsed-.06f)/.12f));
        if (wasLeft != (mount.right.x < 0)) gun.flipY = !gun.flipY;
        if (pending)
        {
            pending = false;
            Burst(mount.TransformPoint(new Vector3(gun.sprite.bounds.max.x,0,0)), aim, fire, smoke);
        }
        // Short impulse followed by a damped return. Keep the actual projectile origin fixed.
        mount.position -= mount.right * Recoil(elapsed);
    }

    internal static float Recoil(float seconds)
    {
        float travel = seconds/.052f;
        return .145f*travel*Mathf.Exp(1-travel);
    }

    public Vector3 FireBroadside(CannonSettings side, int shot, Vector2 direction, out Renderer foreground)
    {
        foreground = null;
        if (battery == null) return side.bulletSpawnPoint.position;
        Vector3 muzzle = battery.Fire(side, shot, direction, out bool first);
        // Classify the whole broadside before spread rotates individual rounds.
        bool far = direction.y > 0 && motion.Facing != "UP" && motion.Facing != "Down";
        if (!far) foreground = nearFlash;
        if (first && fire && motion.Visible)
        {
            Burst(muzzle, direction, far ? farFire : fire, far ? farSmoke : smoke);
        }
        return muzzle;
    }

    private void Burst(Vector2 muzzle, Vector2 aim, ParticleSystem fire, ParticleSystem smoke)
    {
        Vector2 side = Vector2.Perpendicular(aim);
        Emit(fire,muzzle,Vector2.zero,1.44f,.13f,.19f);
        for (int i=0; i<10; i++)
        {
            float jet = random.NextFloat(.08f,.75f);
            Emit(fire,muzzle+aim*jet*.34f,aim*(jet*6)+side*random.NextFloat(-.94f,.94f),
                .62f-.34f*jet,random.NextFloat(.085f,.19f),.86f);
        }
        for (int i=0; i<16; i++)
            Emit(fire,muzzle,aim*random.NextFloat(2,6)+side*random.NextFloat(-2,2),
                random.NextFloat(.025f,.075f),random.NextFloat(.12f,.34f),1, spark: true);
        for (int i=0; i<15; i++)
            Emit(smoke,muzzle+aim*random.NextFloat(.02f,.22f),
                aim*random.NextFloat(.58f,3.8f)+side*random.NextFloat(-1.25f,1.25f),
                random.NextFloat(.76f,1.45f),random.NextFloat(1.05f,2.1f),random.NextFloat(.32f,.62f));
    }

    private void Emit(ParticleSystem system, Vector2 position, Vector2 velocity, float size, float life, float alpha, bool spark = false)
    {
        system.Emit(new ParticleSystem.EmitParams
        {
            position = position, velocity = velocity, startSize = size, startLifetime = life,
            // Blue selects the spark silhouette within the shared fire emitter.
            rotation = random.NextFloat(0,360), startColor = new Color(1,1,spark ? 0 : 1,alpha)
        },1);
    }

    private void OnDestroy()
    {
        if (fire) Destroy(fire.gameObject);
        if (smoke) Destroy(smoke.gameObject);
        if (farFire) Destroy(farFire.gameObject);
        if (farSmoke) Destroy(farSmoke.gameObject);
        Destroy(fireMaterial);
        Destroy(smokeMaterial);
    }
}
