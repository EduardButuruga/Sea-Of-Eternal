using System.Collections.Generic;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip portMusic;
    public AudioClip seaMusic;
    public PlayerCtrl playerCtrl;
    public WaveManager waveManager;
    public AudioClip bossMusic;

    const float FadeSeconds = 2f;
    readonly System.Random random = new();
    readonly Dictionary<GameObject, AudioClip> themes = new();
    AudioClip[] ambience;
    readonly Dictionary<string, AudioClip> rewardThemes = new();
    AudioClip sinking, rewardMusic;
    bool rewardPending;
    AudioSource current, previous, weather, wrecks;
    int lastSound = -1;
    float fade, nextSound, nextWreck, duckUntil;
    float previousGain;

    static AudioClip Load(string name) => Resources.Load<AudioClip>("Voyage/" + name);

    void Start()
    {
        ambience = new[] { Load("Surf"), Load("Wind"), Load("Rigging"), Load("Gulls") };
        sinking = Load("Shipwreck");
        rewardThemes["Common"] = Load("LanternDrift");
        rewardThemes["Rare"] = Load("ReefRunner");
        rewardThemes["Epic"] = Load("BlackTide");
        rewardThemes["Legendary"] = Load("StormCrown");
        rewardThemes["Demonic"] = Load("AbyssUnbound");
        foreach (var wave in waveManager.waves)
            if (wave.bossPrefab) themes[wave.bossPrefab] = BossTheme(wave.bossPrefab);

        // The serialized source remains the volume control for both sides of a fade.
        audioSource.Stop();
        current = NewSource(true);
        previous = NewSource(true);
        weather = NewSource(false);
        wrecks = NewSource(false);
        var settings = FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
        gameObject.AddComponent<VoyageSounds>().Initialize(playerCtrl.transform, settings);
        if (settings)
        {
            settings.sfxSources.Add(weather);
            settings.sfxSources.Add(wrecks);
        }
        nextSound = Time.time + 4f;
        Play(DesiredTrack());
    }

    AudioSource NewSource(bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        if (loop) source.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
        return source;
    }

    AudioClip BossTheme(GameObject boss)
    {
        if (boss.GetComponentInChildren<PiranhaBossHealth>(true)) return Load("Piranha");
        if (boss.GetComponentInChildren<SharkBossHealth>(true)) return Load("Shark");
        if (boss.GetComponentInChildren<GhostBossHealth>(true)) return Load("Ghost");
        if (boss.GetComponentInChildren<OrcaBossHealth>(true)) return Load("Orca");
        if (boss.GetComponentInChildren<HellBossHealth>(true)) return Load("Inferno");
        return bossMusic;
    }

    AudioClip DesiredTrack()
    {
        if (playerCtrl.isInPort) return portMusic;
        if (waveManager.isBossWave && waveManager.currentWave < waveManager.waves.Count)
        {
            var boss = waveManager.waves[waveManager.currentWave].bossPrefab;
            if (boss && themes.TryGetValue(boss, out var theme) && theme) return theme;
            return bossMusic;
        }
        if (rewardMusic && (rewardPending ||
            (current.clip == rewardMusic && current.time < rewardMusic.length - FadeSeconds)))
            return rewardMusic;
        return seaMusic;
    }

    void Play(AudioClip clip)
    {
        (current, previous) = (previous, current);
        previousGain = fade;
        fade = 0;
        current.clip = clip;
        current.volume = 0;
        current.Play();
    }

    void Update()
    {
        var clip = DesiredTrack();
        if (clip != current.clip) Play(clip);
        if (rewardPending && clip == rewardMusic)
        {
            current.time = 0f;
            rewardPending = false;
        }
        fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime / FadeSeconds);
        float volume = audioSource.volume * (Time.time < duckUntil ? .35f : 1f);
        current.volume = volume * fade;
        previous.volume = volume * previousGain * (1 - fade);
        if (fade >= 1 && previous.isPlaying) previous.Stop();

        if (Time.timeScale == 0 || Time.time < nextSound || Time.time < duckUntil) return;
        int index;
        do index = random.Next(ambience.Length); while (index == lastSound);
        lastSound = index;
        weather.pitch = .94f + (float)random.NextDouble() * .12f;
        weather.panStereo = (float)random.NextDouble() - .5f;
        weather.PlayOneShot(ambience[index], waveManager.isBossWave ? .065f : .12f);
        nextSound = Time.time + random.Next(10, 21);
    }

    void OnEnable()
    {
        Shipwreck.Started += PlayWreck;
        RewardSelection.CardConfirmed += OnCardConfirmed;
    }

    void OnDisable()
    {
        Shipwreck.Started -= PlayWreck;
        RewardSelection.CardConfirmed -= OnCardConfirmed;
    }

    void OnCardConfirmed(Card card)
    {
        if (!rewardThemes.TryGetValue(card.RarityLabel, out var theme) || !theme) return;
        rewardMusic = theme;
        rewardPending = true;
    }

    void PlayWreck(Vector2 position, bool player, bool flagship)
    {
        if (!wrecks) return;
        float distance = Vector2.Distance(position, playerCtrl.transform.position);
        if (!player && !flagship && (Time.time < nextWreck || distance > 25f)) return;
        nextWreck = Time.time + 2.5f;
        if (player)
        {
            weather.Stop();
            wrecks.Stop();
            duckUntil = Time.time + 4f;
        }
        float gain = player ? .52f : flagship ? .32f : .15f / (1 + distance * .1f);
        wrecks.PlayOneShot(sinking, gain);
    }
}
