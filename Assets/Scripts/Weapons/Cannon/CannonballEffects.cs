using System.Collections;
using UnityEngine;

// One set of world-space emitters per sea. They outlive the individual projectiles.
public sealed class CannonballEffects : MonoBehaviour
{
    [SerializeField] private Shader shotShader;
    [SerializeField] private Shader powderShader;
    public static CannonballEffects Current { get; private set; }

    private readonly Material[] materials = new Material[22];
    private ParticleSystem sparks, shock, lava, whirlpools, waveFront;
    private Sprite sphere, extendedShot;
    private ParticleSystem rings, drops, fragments, smoke, flash, jets, froth;
    private ParticleSystem driftwood, churn, blood, spray;
    private ParticleSystem playerSmoke, playerFlash, playerFragments;
    private ParticleSystem levelRing, levelStars, levelRays;
    private Unity.Mathematics.Random random;

    private void Awake()
    {
        if (!shotShader || !powderShader || !shotShader.isSupported || !powderShader.isSupported) return;
        random = new Unity.Mathematics.Random(19381);
        var white = Texture2D.whiteTexture;
        sphere = Sprite.Create(white,new Rect(0,0,white.width,white.height),
            Vector2.one*.5f,white.width/1.16f,0,SpriteMeshType.FullRect);
        // Extra space behind the projectile for the moving flame, without scaling its collider.
        extendedShot = Sprite.Create(white, sphere.rect, new Vector2(.75f,.5f),
            sphere.pixelsPerUnit / 4, 0, SpriteMeshType.FullRect);
        for (int i=0; i<materials.Length; i++)
        {
            materials[i] = new Material(i == 5 || i == 6 ? powderShader : shotShader);
            if (i != 5 && i != 6) materials[i].SetFloat("_Kind",i);
        }
        materials[6].SetFloat("_Fire",1);
        materials[8].SetFloat("_Kind",-1);
        spray = Emitter("Blood Spray",11,19,12,false);
        blood = Emitter("Blood in Water",10,6,0,true);
        rings = Emitter("Impact Ripples",2,-1,0,true);
        froth = Emitter("Impact Foam",3,-1,0,false);
        drops = Emitter("Salt Spray",3,-1,13,false);
        jets = Emitter("Splash Plume",7,-1,13,false);
        fragments = Emitter("Timber Splinters",4,19,10,false);
        driftwood = Emitter("Driftwood",4,12,0,false);
        churn = Emitter("Wreck Foam",9,14,0,false);
        smoke = Emitter("Impact Smoke",5,17,0,true);
        flash = Emitter("Hull Flash",6,18,0,false);
        sparks = Emitter("Cannon embers",15,19,0,false);
        shock = Emitter("Blast front",16,16,0,true);
        lava = Emitter("Burning sea",17,-1,0,false);
        whirlpools = Emitter("Vortex",18,-1,0,false);
        waveFront = Emitter("Blast Wave",19,15,0,true);
        var growth = whirlpools.sizeOverLifetime;
        growth.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
            new Keyframe(0,.15f), new Keyframe(.08f,1), new Keyframe(.9f,1), new Keyframe(1,.1f)));
        var fade = whirlpools.colorOverLifetime;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
            new[] { new GradientAlphaKey(1,0), new GradientAlphaKey(1,.84f), new GradientAlphaKey(0,1) });
        fade.color = gradient;
        var size = lava.sizeOverLifetime;
        size.enabled = false;
    }

    private void OnEnable()
    {
        if (sphere) Current = this;
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    private ParticleSystem Emitter(string label, int kind, int order, float gravity, bool expanding, int layer = 0)
    {
        var item = new GameObject(label);
        item.transform.SetParent(transform,false);
        var system = item.AddComponent<ParticleSystem>();
        system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1024;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        if (gravity > 0)
        {
            var force = system.forceOverLifetime;
            force.enabled = true;
            force.space = ParticleSystemSimulationSpace.World;
            force.y = -gravity;
        }
        if (kind == 4 || kind == 5)
        {
            var spin = system.rotationOverLifetime;
            float rate = kind == 4 && gravity > 0 ? 12 : .74f;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-rate,rate);
        }
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, expanding
            ? new AnimationCurve(new Keyframe(0,.12f,1.9f,1.9f),new Keyframe(1,1))
            : new AnimationCurve(new Keyframe(0,.86f),new Keyframe(.24f,1),new Keyframe(1,.31f)));
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
            new[] { new GradientAlphaKey(1,0), new GradientAlphaKey(.86f,.36f), new GradientAlphaKey(0,1) });
        fade.color = gradient;
        var renderer = item.GetComponent<ParticleSystemRenderer>();
        if (kind == 7 || kind == 14)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .092f;
            renderer.lengthScale = 1.4f;
        }
        renderer.sharedMaterial = materials[kind];
        renderer.sortingLayerID = layer;
        renderer.sortingOrder = order;
        system.Play();
        return system;
    }

    public void LevelBurst(SpriteRenderer hull)
    {
        if (!levelRing)
        {
            int layer = hull.sortingLayerID;
            int order = hull.sortingOrder;
            levelRing = Emitter("Golden Ripple", 12, order - 1, 0, true, layer);
            levelStars = Emitter("Golden Sparks", 13, order + 6, 0, false, layer);
            levelRays = Emitter("Golden Rays", 14, order - 1, 0, false, layer);
            var drag = levelStars.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.8f;
        }

        Vector2 center = hull.bounds.center;
        Emit(levelRing, center, Vector2.zero, 8.6f, .72f, 1);
        Emit(levelRing, center, Vector2.zero, 5.7f, .43f, .86f);
        for (int i = 0; i < 96; i++)
        {
            float angle = (i + random.NextFloat()) * (2 * Mathf.PI / 96);
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            if (i % 3 == 0)
                Emit(levelRays, center + direction * .55f, direction * random.NextFloat(6, 14),
                    random.NextFloat(.09f, .23f), random.NextFloat(.19f, .39f), 1);
            float size = i % 4 == 0 ? random.NextFloat(.35f, .64f) : random.NextFloat(.11f, .28f);
            Emit(levelStars, center + direction * random.NextFloat(.52f, 1.15f),
                direction * random.NextFloat(4, 11) + Vector2.up * 1.3f,
                size, random.NextFloat(.55f, 1.48f), 1);
        }
    }

    private static void Particle(ParticleSystem system, Vector2 p, Vector2 velocity, float diameter, float life, Color color)
    {
        system.Emit(new ParticleSystem.EmitParams {
            position = p, velocity = velocity, startSize = diameter, startLifetime = life, startColor = color
        }, 1);
    }

    public void Burst(Vector2 point, float radius, bool inward)
    {
        Color tint = inward ? new Color(.56f,.29f,1) : new Color(1,.38f,.04f);
        if (!inward)
        {
            Particle(shock, point, Vector2.zero, radius * 2.3f, .52f, tint);
            Particle(sparks, point, Vector2.zero, radius * 1.4f, .29f, tint);
            VoyageSounds.Current?.HitHull(point);
        }
        for (int i = 0; i < 38; i++)
        {
            Vector2 ray = (Vector2)random.NextFloat2Direction() * radius * random.NextFloat(.55f,1);
            float life = random.NextFloat(.24f,.51f);
            Particle(sparks, inward ? point + ray : point, (inward ? -ray : ray) / life,
                random.NextFloat(.16f,.48f), life, tint);
        }
    }

    public void Whirlpool(Vector2 center, float radius, float duration) =>
        Particle(whirlpools, center, Vector2.zero, 2 * radius, duration, Color.white);

    public void ClearWhirlpools() => whirlpools.Clear();

    public void BlastWave(Vector2 point, float radius)
    {
        Particle(waveFront, point, Vector2.zero, radius * 2.25f, .58f, Color.white);
        Particle(rings, point, Vector2.zero, radius * 2.65f, .87f, Color.white);
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI / 16;
            Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Particle(froth, point + ray * radius * .28f, ray * radius * random.NextFloat(1.2f, 1.8f),
                random.NextFloat(.22f,.54f), random.NextFloat(.35f,.62f), Color.white);
        }
    }

    public void LegendSparks(Vector2 point, Color tint, bool reveal)
    {
        int count = reveal ? 64 : 24;
        for (int i = 0; i < count; i++)
        {
            Vector2 ray = (Vector2)random.NextFloat2Direction();
            Particle(sparks, point + ray * .48f, ray * random.NextFloat(2, 8),
                random.NextFloat(.14f, .43f), random.NextFloat(.35f, reveal ? 1.15f : .64f),
                i % 4 == 0 ? Color.white : tint);
        }
    }

    public void BarrelRing(Vector2 point, float radius, Color tint)
    {
        Particle(shock, point, Vector2.zero, 2.3f * radius, .18f, tint);
    }

    public void Fuse(Vector2 point, Color tint) =>
        Particle(sparks, point, Vector2.up * .32f, .34f, .2f, tint);

    public void PoisonPool(Vector2 point, float radius)
    {
        Color mist = new Color(.22f,.84f,.12f,.82f);
        Particle(lava, point, Vector2.zero, radius * 2.22f, .6f, mist);
        for (int i = 0; i < 13; i++)
            Particle(sparks, point + (Vector2)random.NextFloat2Direction() * random.NextFloat(0,radius * .82f),
                Vector2.up * random.NextFloat(.3f,1.2f), random.NextFloat(.2f,.55f), .58f, Color.green);
    }

    public void Frost(Vector2 point, float radius, bool marked = false)
    {
        Color ice = marked ? new Color(1,.75f,.15f) : new Color(.22f,.9f,1);
        for (int i = 0; i < 10; i++)
        {
            Vector2 ray = Quaternion.Euler(0,0,i*36) * Vector2.right;
            Particle(sparks, point + ray * radius * .55f, ray * radius * 2, .22f * radius + .08f, .32f, ice);
        }
    }

    public void MusketFlash(Vector2 point, Vector2 aim)
    {
        Particle(sparks, point, Vector2.zero, .84f, .13f, new Color(1,.75f,.19f));
        Particle(sparks, point + aim * .19f, aim * 2.4f, .55f, .1f, Color.white);
        for (int i = 0; i < 4; i++)
        {
            Vector2 v = aim * random.NextFloat(.7f,1.8f) + Vector2.up * random.NextFloat(.5f,1.5f);
            Particle(smoke, point, v, random.NextFloat(.32f,.65f), .46f, new Color(1,.9f,.74f,.46f));
        }
    }

    public void Embers(Vector2 point, float radius, Color tint)
    {
        Particle(sparks, point, Vector2.zero, radius * 1.8f, .22f, tint);
        for (int i = 0; i < 6; i++)
            Particle(sparks, point + (Vector2)random.NextFloat2Direction() * radius * .4f,
                new Vector2(random.NextFloat(-1,1),random.NextFloat(1,3)), .32f, .39f, new Color(1,.24f,.02f));
    }

    public void FirePool(Vector2 point, float radius)
    {
        Particle(lava, point, Vector2.zero, radius * 2, .78f, new Color(1,1,1,.76f));
        for (int i = 0; i < 16; i++)
            Particle(sparks, point + (Vector2)random.NextFloat2Direction() * random.NextFloat(0,radius * .82f),
                Vector2.up * random.NextFloat(1,3), random.NextFloat(.16f,.46f), random.NextFloat(.42f,.78f), new Color(1,.36f,.02f));
    }

    public void RenderShot(SpriteRenderer shot, bool critical, bool rail)
    {
        shot.sprite = critical || rail ? extendedShot : sphere;
        shot.sharedMaterial = materials[(rail ? 20 : 0) + (critical ? 1 : 0)];
    }

    public void RenderEnemyShot(SpriteRenderer shot)
    {
        shot.sprite = sphere;
        shot.sharedMaterial = materials[8];
    }

    internal void BloodSpray(Vector2 point, Vector2 direction)
    {
        for (int i = 0; i < 13; i++)
        {
            Vector2 velocity = (Vector2)random.NextFloat2Direction() * random.NextFloat(.8f, 3.6f)
                             + Vector2.up * 1.65f + direction * 1.1f;
            Emit(spray, point, velocity, random.NextFloat(.065f, .18f), random.NextFloat(.24f, .53f), 1);
        }
    }

    public void BloodCloud(Vector2 point, Vector2 direction, float scale, int count = 9)
    {
        for (int j=0; j<count; j++)
        {
            Vector2 flow = (Vector2)random.NextFloat2Direction();
            flow.y *= .62f;
            Emit(blood,point+flow*(.12f*scale),flow*(scale*.19f)+direction*.086f,
                scale*random.NextFloat(1.24f,2.52f),random.NextFloat(3.1f,5.3f),.63f);
        }
    }

    public void Splash(Vector2 p, Vector2 direction, float scale = 1)
    {
        Emit(rings,p,Vector2.zero,3.8f*scale,1.72f,.87f);
        Emit(rings,p,Vector2.zero,2.38f*scale,1.05f,.75f);
        // The aerated patch remains on the surface as the column collapses.
        for (int i=0; i<54*scale; i++)
        {
            Vector2 outward = (Vector2)random.NextFloat2Direction();
            outward.y *= .57f;
            Emit(froth,p+outward*.08f,outward*random.NextFloat(.19f,1.1f)*scale,
                random.NextFloat(.075f,.32f),random.NextFloat(.44f,1.24f),.61f);
        }
        StartCoroutine(Backwash(p,scale));
        for (int i=0; i<36*scale; i++)
        {
            float rise = random.NextFloat(2.4f,6.1f)*Mathf.Sqrt(scale);
            Vector2 v = new Vector2(random.NextFloat(-1.3f,1.3f),rise) + direction*.32f;
            Emit(jets,p,v,random.NextFloat(.065f,.21f),rise/10,.78f);
        }
        // A narrow central jet and a lower, wider crown of outward-moving droplets.
        for (int i=0; i<108*scale; i++)
        {
            float spread = random.NextFloat(-1,1);
            float rise = random.NextFloat(2.4f,6.6f)*(1-.68f*Mathf.Abs(spread))*Mathf.Sqrt(scale);
            Vector2 velocity = new Vector2(spread*2.35f*scale,rise) + direction*.46f;
            float diameter = random.NextFloat(.024f,.093f);
            if (i%3 == 0) diameter *= 1.8f;
            Emit(drops,p+(Vector2)random.NextFloat2Direction()*.11f,velocity,diameter,2*rise/13,.91f);
        }
    }

    private IEnumerator Backwash(Vector2 p, float scale)
    {
        for (int burst=0; burst<4; burst++)
        {
            yield return new WaitForSeconds(.058f);
            for (int i=0; i<12*scale; i++)
            {
                float rise = random.NextFloat(2.6f,5.1f) * (1-.14f*burst) * Mathf.Sqrt(scale);
                Vector2 v = new Vector2(random.NextFloat(-.88f,.88f),rise);
                Emit(jets,p,v,random.NextFloat(.08f,.23f),rise/9,.69f);
            }
        }
    }

    public void HitHull(Collider2D target, Vector2 incoming, Vector2 velocity, bool stopped)
    {
        // Enemy detection circles extend beyond the artwork. Use the active hull if available.
        Vector2 hit = target.ClosestPoint(incoming);
        if (target.GetComponentInParent<EnemyColliderManager>() is EnemyColliderManager hull)
        {
            foreach (var face in hull.directionalColliders)
            {
                if (!face.colliderObject || !face.colliderObject.activeInHierarchy ||
                    !face.colliderObject.TryGetComponent(out Collider2D edge)) continue;
                hit = edge.ClosestPoint(incoming);
                break;
            }
        }
        Vector2 direction = velocity.normalized;
        float distance = Mathf.Max(0,Vector2.Dot(hit-incoming,direction)-.12f);
        float delay = stopped ? 0 : Mathf.Min(.35f,distance/Mathf.Max(.1f,velocity.magnitude));
        var motion = target.GetComponentInParent<ShipMotion>();
        bool player = motion && !motion.IsEnemy;
        if (player && !playerSmoke)
        {
            // Separate emitters keep simultaneous enemy hits and wrecks on their own layer.
            var hullRenderer = motion.GetComponent<SpriteRenderer>();
            int layer = hullRenderer.sortingLayerID;
            int order = hullRenderer.sortingOrder;
            playerSmoke = Emitter("Player Impact Smoke",5,order+2,0,true,layer);
            playerFlash = Emitter("Player Hull Flash",6,order+3,0,false,layer);
            playerFragments = Emitter("Player Splinters",4,order+4,10,false,layer);
        }
        if (motion && motion.IsEnemy && (motion.Facing == "Left" || motion.Facing == "Right"))
        {
            // Some detection circles extend below the visible broadside. Move only the VFX.
            float x = Mathf.Clamp((hit.x-motion.transform.position.x)/motion.HullScale,-.94f,.94f);
            Vector2 line = motion.ContactPoint(new Vector2(x,-motion.Waterline));
            if (hit.y < line.y) hit = line;
        }
        StartCoroutine(BurstAtHull(target.transform,target.transform.InverseTransformPoint(hit),hit,direction,delay,player));
    }

    private IEnumerator BurstAtHull(Transform target, Vector3 local, Vector2 hit, Vector2 direction, float delay, bool player)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);
        if (target) hit = target.TransformPoint(local);
        Splash(hit+Vector2.down*.34f,direction,.59f);
        Emit(player ? playerFlash : flash,hit,Vector2.zero,1.62f,.15f,.78f, hullImpact:true);
        for (int i=0; i<19; i++)
        {
            Vector2 v = (Vector2)random.NextFloat2Direction()*random.NextFloat(1.1f,3.8f)
                      + Vector2.up*2.12f - direction*.74f;
            Emit(player ? playerFragments : fragments,hit,v,random.NextFloat(.081f,.34f),random.NextFloat(.4f,.91f),1, hullImpact:true);
        }
        for (int i=0; i<11; i++)
        {
            Vector2 v = (Vector2)random.NextFloat2Direction()*.51f + Vector2.up*.68f + direction*.2f;
            Emit(player ? playerSmoke : smoke,hit,v,random.NextFloat(1.04f,1.96f),random.NextFloat(.95f,1.84f),.54f, hullImpact:true);
        }
    }

    public void Detonate(Vector2 p, float scale, float surface)
    {
        Emit(flash,p,Vector2.zero,4.6f*scale,.24f,.68f);
        for (int i=0; i<36; i++)
        {
            Vector2 v = (Vector2)random.NextFloat2Direction()*random.NextFloat(1,5);
            v.y = Mathf.Abs(v.y) + 1;
            float rise = v.y*scale;
            float flight = (rise + Mathf.Sqrt(rise*rise + 20*Mathf.Max(0,p.y-surface)))/10;
            Emit(fragments,p,v*scale,scale*random.NextFloat(.09f,.47f),flight,1);
            Emit(flash,p,v*scale,scale*random.NextFloat(.035f,.09f),random.NextFloat(.24f,.7f),1);
            if (i<12) Emit(flash,p,v*.61f*scale,random.NextFloat(.64f,1.36f)*scale,.4f,.82f);
        }
    }

    public void Burn(Vector2 p, float scale)
    {
        Vector2 drift = new Vector2(random.NextFloat(-.4f,.8f),random.NextFloat(1.3f,2.9f));
        Emit(flash,p,drift*scale,random.NextFloat(.44f,1.07f)*scale,random.NextFloat(.22f,.54f),.88f);
        Emit(smoke,p+Vector2.up*.38f*scale,drift*.7f+Vector2.right*.46f,
            random.NextFloat(1.56f,2.7f)*scale,random.NextFloat(1.55f,2.9f),.71f,.29f);
    }

    public void Churn(Vector2 p, float scale, bool timber)
    {
        if (timber)
            Emit(driftwood,p,new Vector2(random.NextFloat(-.6f,.68f),random.NextFloat(-.26f,.12f)),
                random.NextFloat(.24f,.65f)*scale,random.NextFloat(3,5),1);
        for (int i=0; i<7; i++)
        {
            Vector2 v = (Vector2)random.NextFloat2Direction();
            v.y *= .55f;
            Emit(churn,p+v*.11f,v*random.NextFloat(.18f,.89f),random.NextFloat(.19f,.56f)*scale,
                random.NextFloat(.8f,2.25f),.81f);
            float rise = random.NextFloat(.9f,3.3f);
            Emit(drops,p,new Vector2(v.x,rise),random.NextFloat(.03f,.083f),2*rise/13,.84f);
        }
    }

    private void Emit(ParticleSystem system, Vector2 p, Vector2 velocity, float size, float life, float alpha,
        float shade = 1, bool hullImpact = false)
    {
        system.Emit(new ParticleSystem.EmitParams
        {
            position = p, velocity = velocity, startSize = size, startLifetime = life,
            rotation = system == rings ? 0 : random.NextFloat(0,360),
            // Green distinguishes impact particles from wreck debris in the same emitter.
            startColor = new Color(shade,hullImpact ? 0 : shade,shade,alpha)
        },1);
    }

    private void OnDestroy()
    {
        Destroy(extendedShot);
        Destroy(sphere);
        foreach (var material in materials) Destroy(material);
    }
}
