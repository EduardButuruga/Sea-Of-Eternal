using UnityEngine;

// Keep the sounds alive after their projectile or coin is destroyed.
public sealed class VoyageSounds : MonoBehaviour
{
    public static VoyageSounds Current { get; private set; }

    sealed class Cue
    {
        readonly AudioSource source;
        readonly AudioClip clip;
        readonly float gain, spacing;
        float nextTime;

        public Cue(GameObject owner, AudioManager settings, string name, float gain, float spacing)
        {
            clip = Resources.Load<AudioClip>("Voyage/" + name);
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            if (settings) settings.sfxSources.Add(source);
            this.gain = gain;
            this.spacing = spacing;
        }

        public void Play(float offset = 0)
        {
            // Group simultaneous hits and bulk coin collections into one audible cue.
            if (!clip || Time.unscaledTime < nextTime) return;
            nextTime = Time.unscaledTime + spacing;
            source.panStereo = Mathf.Clamp(offset / 24f, -.55f, .55f);
            source.PlayOneShot(clip, gain);
        }
    }

    Cue hull, splash, damage, coin;
    Transform listener;

    public void Initialize(Transform player, AudioManager settings)
    {
        listener = player;
        hull = new Cue(gameObject, settings, "HullStrike", .23f, .09f);
        splash = new Cue(gameObject, settings, "ShotSplash", .15f, .18f);
        damage = new Cue(gameObject, settings, "HullDamage", .36f, .15f);
        coin = new Cue(gameObject, settings, "Doubloon", .18f, .075f);
        Current = this;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public void HitHull(Vector2 position) => hull.Play(position.x - listener.position.x);
    public void SplashDown(Vector2 position) => splash.Play(position.x - listener.position.x);
    public void TakeDamage() => damage.Play();
    public void CollectCoin() => coin.Play();
}
