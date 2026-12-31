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

    Cue hull, splash, damage, coin, menu, purchase, levelUp;
    Cue cardHover, cardLift, chestOpen, cardBurn;
    Cue thunder, thunderRoll;
    AudioSource cardSound, legendarySource;
    AudioClip legendaryClip;
    Transform listener;

    public void Initialize(Transform player, AudioManager settings)
    {
        listener = player;
        hull = new Cue(gameObject, settings, "HullStrike", .23f, .09f);
        splash = new Cue(gameObject, settings, "ShotSplash", .15f, .18f);
        damage = new Cue(gameObject, settings, "HullDamage", .36f, .15f);
        coin = new Cue(gameObject, settings, "Doubloon", .18f, .075f);
        menu = new Cue(gameObject, settings, "MenuClick", .22f, .04f);
        purchase = new Cue(gameObject, settings, "PortUpgrade", .26f, .08f);
        levelUp = new Cue(gameObject, settings, "LevelUp", .38f, 0);
        cardHover = new Cue(gameObject, settings, "CardHover", .18f, .04f);
        cardLift = new Cue(gameObject, settings, "CardLift", .26f, 0);
        chestOpen = new Cue(gameObject, settings, "ChestOpen", .6f, 0);
        cardBurn = new Cue(gameObject, settings, "CardBurn", .52f, 0);
        thunder = new Cue(gameObject, settings, "Thunder", .38f, 0);
        thunderRoll = new Cue(gameObject, settings, "ThunderRoll", .35f, 0);
        cardSound = gameObject.AddComponent<AudioSource>();
        cardSound.playOnAwake = false;
        if (settings) settings.sfxSources.Add(cardSound);
        legendarySource = gameObject.AddComponent<AudioSource>();
        legendarySource.playOnAwake = false;
        if (settings) settings.sfxSources.Add(legendarySource);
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
    public void MenuClick() => menu.Play();
    public void Purchase() => purchase.Play();
    public void LevelUp() => levelUp.Play();
    public void CardHover() => cardHover.Play();
    public void CardLift() => cardLift.Play();
    public void ChestOpen() => chestOpen.Play();
    public void CardBurn() => cardBurn.Play();
    public void Legendary(string cue, bool reveal)
    {
        if (!legendaryClip || legendaryClip.name != cue)
            legendaryClip = Resources.Load<AudioClip>("Voyage/" + cue);
        if (!legendaryClip) return;
        legendarySource.pitch = reveal ? .88f : 1;
        legendarySource.PlayOneShot(legendaryClip, reveal ? .52f : .32f);
        if (reveal) levelUp.Play();
    }

    public void StopLegendary() => legendarySource.Stop();

    public void Thunder()
    {
        thunder.Play();
        (thunder, thunderRoll) = (thunderRoll, thunder);
    }

    public void SelectCard(Card card)
    {
        var clip = Resources.Load<AudioClip>("Voyage/Card" + card.RarityLabel);
        if (!clip) return;
        // A new choice replaces the previous flourish while the game is paused.
        cardSound.Stop();
        cardSound.PlayOneShot(clip, .24f);
    }
}
