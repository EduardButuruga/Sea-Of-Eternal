using UnityEngine;

// A detached visual only. Its waterline stays in world space as the deck rolls under.
public sealed class Shipwreck : MonoBehaviour
{
    public static event System.Action<Vector2, bool, bool> Started;
    private Material canvas;
    private Mesh grid;
    private SpriteRenderer[] guns;
    private Quaternion initial;
    private Vector2 keel;
    private Vector2 momentum;
    private MeshRenderer hull;
    private float scale, width, height, line, duration, lean;
    private float age, nextPulse, glow;
    private int burst, pulse;
    private bool large;

    public void Begin(Material material, Mesh mesh, float waterline, bool flagship, Vector2 velocity, bool player = false)
    {
        Started?.Invoke(transform.position, player, flagship);
        name = "Sinking Wreck";
        canvas = material;
        grid = mesh;
        hull = GetComponent<MeshRenderer>();
        hull.enabled = true;
        momentum = Vector2.ClampMagnitude(velocity,3);
        guns = GetComponentsInChildren<SpriteRenderer>();
        large = flagship;
        duration = large ? 5.85f : 4.25f;
        initial = transform.rotation;
        scale = transform.lossyScale.x;
        Vector4 size = canvas.GetVector("_Size");
        width = size.x * scale;
        height = size.y * scale;
        line = Mathf.Lerp(waterline, size.y*.5f, .66f);
        keel = transform.TransformPoint(Vector3.down*line);
        lean = Mathf.Sin(keel.x*3+keel.y+Time.time) > 0 ? 1 : -1;
    }

    private Vector2 Deck(float x)
    {
        return transform.TransformPoint(new Vector3(x*width/scale, .5f-line, 0));
    }

    private void Update()
    {
        if (Time.deltaTime <= 0) return;
        age += Time.deltaTime;
        float drag = Mathf.Exp(-2.2f*Time.deltaTime);
        keel += momentum*((1-drag)/2.2f);
        momentum *= drag;
        float t = Mathf.Clamp01(age/duration);
        float pitch = Mathf.SmoothStep(0,1,t);
        float angle = lean*(pitch*51 + 4*Mathf.Sin(age*7)*Mathf.Exp(-age*1.6f));
        transform.rotation = initial * Quaternion.Euler(0,0,angle);
        float surface = keel.y + .055f*Mathf.Sin(ShipMotion.WavePhase(keel,Time.time));
        float drop = height*(.12f*t+1.12f*t*t);
        Vector2 center = new Vector2(keel.x + lean*.16f*width*pitch, surface-drop);
        transform.position = (Vector3)center + transform.up*(line*scale);
        foreach (var gun in guns)
        {
            float clearance = gun.transform.position.y-surface;
            gun.color = new Color(.73f,.68f,.6f,Mathf.SmoothStep(0,1,(clearance+.06f)/.23f));
        }

        glow = Mathf.Max(0,glow-Time.deltaTime*3.9f);
        if (CannonballEffects.Current && hull.isVisible)
            Plume(CannonballEffects.Current,t,surface,center.x);
        canvas.SetVector("_Sinking",new Vector4(t,surface,glow,0));
        if (t >= 1) Destroy(gameObject);
    }

    private void Plume(CannonballEffects sea, float t, float surface, float x)
    {
        float strength = large ? 1.42f : 1;
        if (burst < (large ? 3 : 2) && age >= burst*.43f)
        {
            float offset = burst == 0 ? -.21f : burst == 1 ? .23f : 0;
            sea.Detonate(Deck(offset*lean),strength,surface);
            glow = .88f;
            burst++;
        }
        // Sample by elapsed time, with bounded catch-up after a frame hitch.
        nextPulse = Mathf.Max(nextPulse,age-.12f);
        while (nextPulse <= age)
        {
            nextPulse += .042f;
            pulse++;
            if (t < .56f)
            {
                for (int i=0; i<burst+1; i++)
                {
                    Vector2 fire = Deck((i-1)*.21f*lean + .042f*Mathf.Sin(pulse*5+i));
                    if (fire.y > surface) sea.Burn(fire,strength);
                }
            }
            float span = width*Mathf.Lerp(.48f,.07f,t);
            // Follow the exposed mast towards the low side as the hull disappears.
            float contact = x - lean*height*.46f*t*t;
            Vector2 water = new Vector2(contact+span*Mathf.Sin(pulse*2.4f),surface);
            if (pulse%13 == 3 && t<.9f) sea.Splash(water,Vector2.zero,strength*(.72f-.39f*t));
            if (t<.92f) sea.Churn(water,strength,pulse%6 == 2 && t<.62f);
        }
    }

    private void OnDestroy()
    {
        Destroy(canvas);
        Destroy(grid);
    }
}
