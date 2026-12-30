using UnityEngine;

// The visual can drift after the wave manager has released the enemy and its colliders.
public sealed class PredatorDeath : MonoBehaviour
{
    private MeshRenderer skin;
    private MaterialPropertyBlock pose;
    private Vector4 stroke, bite;
    private Vector3 origin, recoil, wound;
    private Quaternion heading;
    private float elapsed, duration, turn, scale, roll, rate;
    private bool tailSplash;
    private int trail;

    internal void Begin(MaterialPropertyBlock settings, Vector2 hit, Vector2 incoming, PredatorMotion.Species species)
    {
        skin = GetComponent<MeshRenderer>();
        pose = settings;
        stroke = pose.GetVector("_Stroke");
        bite = pose.GetVector("_Bite");
        origin = transform.position;
        heading = transform.rotation;
        wound = transform.InverseTransformPoint(hit);
        // Physics contours can extend past the tapered nose and fins.
        wound.x = Mathf.Clamp(wound.x,-.4f,.42f);
        wound.y = Mathf.Clamp(wound.y,-.087f,.087f);
        hit = transform.TransformPoint(wound);
        scale = Mathf.Clamp(Mathf.Sqrt(stroke.w)*.64f,.4f,1.35f);
        (duration,turn,roll,rate) = species switch
        {
            PredatorMotion.Species.Piranha => (1.42f,104f, 2.95f, 24f),
            PredatorMotion.Species.Shark => (2.38f,43f, 2.54f, 14f),
            _ => (3.45f,18f, 1.32f, 8f)
        };
        if (pose.GetVector("_Jaw").w > 0)
        {
            // Keep the heavy body in the water during its final roll.
            turn *= .42f;
            rate *= .68f;
            duration += .9f;
            scale = Mathf.Min(2.42f,Mathf.Sqrt(stroke.w)*.64f);
        }
        turn *= wound.y > 0 ? -1 : 1;
        recoil = (Vector3)incoming * (.32f/scale) + transform.right * (.21f*scale);
        var sea = CannonballEffects.Current;
        if (sea)
        {
            sea.Splash(hit,incoming,scale);
            sea.BloodCloud(hit,incoming,scale);
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed/duration);
        float kick = 1-Mathf.SmoothStep(0,1,t/.48f);
        float sink = Mathf.SmoothStep(0,1,(t-.29f)/.71f);
        float thrash = Mathf.Sin(elapsed*rate)*kick;
        float bank = Mathf.SmoothStep(0,1,t/.66f);
        transform.position = origin + recoil*(1-Mathf.Exp(-elapsed*4)) +
            Vector3.up*scale*(.12f*Mathf.Sin(t*6)-.48f*sink) + Vector3.right*(.21f*t);
        transform.rotation = heading*Quaternion.Euler(0,0,turn*(bank+.14f*thrash)-sink*24);
        stroke.x += Time.deltaTime*rate*kick;
        pose.SetVector("_Stroke",stroke);
        pose.SetVector("_Bite",new Vector4(Mathf.Lerp(bite.x,.28f,Mathf.Clamp01(t*14))+
            .57f*Mathf.Sin(Mathf.Clamp01(t*4)*Mathf.PI),thrash,thrash*1.6f,sink));
        pose.SetVector("_Death",new Vector4(roll*bank,1-kick,sink,0));
        skin.SetPropertyBlock(pose);

        if (!tailSplash && t >= .18f)
        {
            tailSplash = true;
            var sea = CannonballEffects.Current;
            if (sea) sea.Splash(transform.TransformPoint(-.39f,0,0),-transform.right,scale*.54f);
        }
        if (trail < 4 && t >= .09f*(trail+1))
        {
            trail++;
            var sea = CannonballEffects.Current;
            if (sea) sea.BloodCloud(transform.TransformPoint(wound),Vector2.right,scale*.64f,3);
        }
        if (t >= 1) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (pose != null) PredatorMotion.ReleaseVisual();
    }
}
