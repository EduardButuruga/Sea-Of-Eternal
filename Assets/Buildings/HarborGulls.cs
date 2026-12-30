using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class HarborGulls : MonoBehaviour
{
    [SerializeField] private Texture2D flight;
    [SerializeField] private Shader flightShader;

    private const int FlightFrames = 12;
    private const int TrackPose = 23;
    private const float Tau = 2 * Mathf.PI;
    private const float DepartureDuration = 3.4f;
    private readonly Sprite[] poses = new Sprite[TrackPose + 1];
    private readonly SpriteRenderer[] tracks = new SpriteRenderer[12];
    private readonly float[] printedAt = new float[12];
    private Material plumage, shade, imprint;
    private GameObject flock;
    private enum Stage { Circling, Descending, Walking, Climbing }
    private Stage stage;
    private int visitor, steps, nextPrint;
    private float startPhase, departAt, nextVisit;
    private Vector2 touchdown, launch, start, velocity;
    private float initialLift;

    private sealed class Gull
    {
        public readonly Vector2 center, radius;
        public readonly float speed, phase, size;
        public SpriteRenderer bird, shadow;

        public Gull(Vector2 center, Vector2 radius, float speed, float phase, float size)
        {
            this.center = center;
            this.radius = radius;
            this.speed = speed;
            this.phase = phase;
            this.size = size;
        }
    }

    // Ellipses in local pier coordinates, traversed in both directions.
    private readonly Gull[] gulls =
    {
        new(new(-10.7f, .4f), new(4.5f, 3.4f), -.59f, 3.68f, .95f),
        new(new(-8.8f, -.3f), new(5.5f, 2.6f), -.48f, 4.1f, .78f),
        new(new(-4.6f, .5f), new(9.4f, 3.7f), .32f, 1.24f, 1.05f),
        new(new(1.7f, .6f), new(4.4f, 2.8f), -.61f, .3f, .88f),
        new(new(1.3f, -.4f), new(5.5f, 4.1f), .43f, 5.2f, .74f)
    };

    private void OnEnable()
    {
        if (!flight || !flightShader || !flightShader.isSupported) return;
        plumage = new Material(flightShader);
        shade = new Material(flightShader);
        shade.SetFloat("_Shadow", 1);
        imprint = new Material(flightShader);
        imprint.SetFloat("_Shadow", 2);
        int width = flight.width / poses.Length;
        for (int i = 0; i < poses.Length; i++)
            poses[i] = Sprite.Create(flight, new Rect(i * width, 0, width, flight.height),
                new Vector2(.4875f, i >= FlightFrames && i != TrackPose ? .1875f : .5f),
                36, 0, SpriteMeshType.FullRect);

        flock = new GameObject("Harbor gulls");
        flock.transform.SetParent(transform, false);
        var pier = GetComponent<SpriteRenderer>();
        foreach (var gull in gulls)
        {
            gull.bird = CreateRenderer("Gull", plumage, SortingLayer.NameToID("player"), 25);
            gull.shadow = CreateRenderer("Gull shadow", shade, pier.sortingLayerID, pier.sortingOrder + 1);
        }
        for (int i = 0; i < tracks.Length; i++)
        {
            tracks[i] = CreateRenderer("Gull print", imprint, pier.sortingLayerID, pier.sortingOrder+1);
            tracks[i].sprite = poses[TrackPose];
            tracks[i].transform.localScale = Vector3.one * .52f;
            tracks[i].enabled = false;
        }
        stage = Stage.Circling;
        visitor = 0;
        nextVisit = Time.time;
        LateUpdate();
    }

    private SpriteRenderer CreateRenderer(string label, Material material, int layer, int order)
    {
        var item = new GameObject(label);
        item.transform.SetParent(flock.transform, false);
        var renderer = item.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = layer;
        renderer.sortingOrder = order;
        return renderer;
    }

    // Same value noise and local surf phase as SeaNoise.cginc and Surf.cginc.
    private static float Frac(float x) => x - Mathf.Floor(x);

    private static float Hash(float x, float y)
    {
        float a = Frac(x*.1031f), b = Frac(y*.1030f), c = Frac(x*.0973f);
        float d = a*(b+33.33f) + b*(c+33.33f) + c*(a+33.33f);
        return Frac(((a+d)+(b+d))*(c+d));
    }

    private static float SurfPhase(Vector2 p, float time)
    {
        Vector2 q = p*.36f + Vector2.one*(time*.038f);
        float x = Mathf.Floor(q.x), y = Mathf.Floor(q.y);
        float u = Mathf.SmoothStep(0,1,q.x-x), v = Mathf.SmoothStep(0,1,q.y-y);
        float noise = Mathf.Lerp(Mathf.Lerp(Hash(x,y),Hash(x+1,y),u),
            Mathf.Lerp(Hash(x,y+1),Hash(x+1,y+1),u),v);
        return time*1.72f + 1.65f*noise + .36f*Mathf.Sin(.8f*p.x+.65f*p.y-time*.57f);
    }

    private static void Orbit(Gull gull, float t, out Vector2 point, out Vector2 tangent, out float lift)
    {
        float angle = t * gull.speed + gull.phase;
        float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
        point = gull.center + new Vector2(x, y) * gull.radius;
        tangent = new Vector2(-y, x) * gull.radius * gull.speed;
        lift = 1.12f + .28f * Mathf.Sin(2 * angle + gull.phase);
    }

    // Cubic flight arc with matching headings at both ends.
    private static void Arc(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float u,
        out Vector2 point, out Vector2 tangent)
    {
        var left = Vector2.Lerp(Vector2.Lerp(a,b,u),Vector2.Lerp(b,c,u),u);
        var right = Vector2.Lerp(Vector2.Lerp(b,c,u),Vector2.Lerp(c,d,u),u);
        point = Vector2.Lerp(left,right,u);
        tangent = right-left;
    }

    private void Visit(Gull gull, float t, ref Vector2 point, ref Vector2 tangent, ref float lift, ref int pose)
    {
        // Clear stretches of sand on either side of the village.
        float beachY = visitor % 2 == 0 ? 6.07f : -6.04f;
        float phase = SurfPhase(transform.TransformPoint(new Vector3(-6.35f,beachY)),t);
        if (stage == Stage.Circling)
        {
            if (t < nextVisit || Mathf.Repeat(phase,Tau) < 3.9f || Mathf.Repeat(phase,Tau) > 4.3f) return;
            startPhase = Mathf.Floor(phase/Tau)*Tau + 3.9f;
            start = point;
            velocity = tangent;
            initialLift = lift;
            touchdown = new Vector2(-9.43f,beachY+.18f);
            launch = new Vector2(-7.12f,beachY);
            stage = Stage.Descending;
            steps = 0;
        }
        float sinceLanding = phase-startPhase-Tau;
        if (stage == Stage.Descending && sinceLanding < 0)
        {
            float u = Mathf.Clamp01(1+sinceLanding/Tau);
            Arc(start,start+velocity,touchdown-Vector2.right*1.6f,touchdown,u,out point,out tangent);
            lift = initialLift*(1-Mathf.SmoothStep(0,1,u));
            pose = u > .91f ? 20 + Mathf.Min(2,(int)((1-u)*34)) : 0;
            return;
        }
        if (stage != Stage.Climbing)
        {
            stage = Stage.Walking;
            // Launch as the next crest starts its run up the beach.
            float progress = Mathf.Clamp01(sinceLanding/(Tau-3.9f+1.18f));
            float stride = progress*12;
            point = Vector2.Lerp(touchdown,launch,progress);
            while (steps < 12 && steps <= stride)
            {
                var mark = tracks[nextPrint];
                float foot = steps % 2 == 0 ? 1 : -1;
                mark.transform.localPosition = Vector2.Lerp(touchdown,launch,steps/12f)
                    + Vector2.up*(foot*.052f);
                mark.transform.localRotation = Quaternion.Euler(0,0,foot*14);
                mark.enabled = true;
                printedAt[nextPrint] = t;
                nextPrint = (nextPrint+1)%tracks.Length;
                steps++;
            }
            lift = 0;
            pose = FlightFrames + (int)(stride*4)%8;
            if (progress < 1) return;
            stage = Stage.Climbing;
            departAt = t;
        }

        float climb = (t-departAt)/DepartureDuration;
        if (climb >= 1)
        {
            stage = Stage.Circling;
            visitor = (visitor+1)%gulls.Length;
            nextVisit = t+1;
            return;
        }
        Orbit(gull,departAt+DepartureDuration,out var target,out var heading,out float height);
        Arc(launch,launch+Vector2.right*3.6f,target-heading,target,climb,out point,out tangent);
        lift = height*Mathf.SmoothStep(0,1,climb*3);
        if (climb < .08f) pose = 20 + (int)(climb*37);
        else if (climb < .6f) pose = (int)((climb-.08f)*124)%FlightFrames;
    }

    private void LateUpdate()
    {
        if (!flock) return;
        float t = Time.time;
        foreach (var gull in gulls)
        {
            Orbit(gull,t,out var point,out var tangent,out var lift);

            // End each burst on the outstretched pose and glide until the next one.
            float cycle = Mathf.Repeat(t * (2.1f + gull.size * .65f) + gull.phase, 9);
            float beat = Mathf.Min(cycle, 4);
            int pose = Mathf.FloorToInt(beat * FlightFrames) % FlightFrames;
            lift += .06f * Mathf.Sin(beat * 2 * Mathf.PI);
            if (gull == gulls[visitor]) Visit(gull,t,ref point,ref tangent,ref lift,ref pose);
            bool grounded = pose >= FlightFrames;
            var rotation = grounded ? Quaternion.identity :
                Quaternion.Euler(0, 0, Mathf.Atan2(-tangent.x, tangent.y) * Mathf.Rad2Deg);
            gull.bird.sprite = gull.shadow.sprite = poses[pose];
            gull.bird.transform.SetLocalPositionAndRotation(point + Vector2.up * lift, rotation);
            gull.shadow.transform.SetLocalPositionAndRotation(point + Vector2.right * (.38f * lift), rotation);
            gull.bird.transform.localScale = Vector3.one * gull.size;
            gull.shadow.transform.localScale = grounded ? new Vector3(gull.size,-.25f*gull.size,1) :
                Vector3.one * (gull.size * .91f);
        }
        for (int i = 0; i < tracks.Length; i++)
        {
            if (!tracks[i].enabled) continue;
            float age = t-printedAt[i];
            tracks[i].color = new Color(1,1,1,1-Mathf.SmoothStep(0,1,(age-1.6f)/2.5f));
            tracks[i].enabled = age < 4.1f;
        }
    }

    private void OnDisable()
    {
        if (!flock) return;
        flock.SetActive(false);
        Destroy(flock);
        Destroy(plumage);
        Destroy(shade);
        Destroy(imprint);
        foreach (var pose in poses) Destroy(pose);
    }
}
