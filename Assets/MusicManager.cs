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

    const float FadeSeconds = 5f;
    const double CardIntervalSeconds = 60;
    double nextCardAt;
    readonly System.Random random = new();
    readonly Dictionary<GameObject, AudioClip> themes = new();
    AudioClip[] ambience;
    readonly Dictionary<string, AudioClip> rewardThemes = new();
    AudioClip sinking, pendingReward;
    AudioSource current, weather, wrecks;
    AudioSource rain, wind;
    float weatherGain = 1f;
    readonly List<AudioSource> musicSources = new();
    readonly List<float> startGains = new();
    int lastSound = -1;
    float fade, nextSound, nextWreck, duckUntil;


    static AudioClip Load(string name) => Resources.Load<AudioClip>("Voyage/" + name);

    void Start()
    {
        ambience = new[] { Load("Surf"), Load("Rigging"), Load("Gulls") };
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
        weather = NewSource(false);
        rain = StormLoop("StormRain");
        wind = StormLoop("StormWind");
        wrecks = NewSource(false);
        var settings = FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
        gameObject.AddComponent<VoyageSounds>().Initialize(playerCtrl.transform, settings);
        if (settings)
        {
            settings.sfxSources.Add(weather);
            settings.sfxSources.Add(wrecks);
        }
        nextSound = Time.time + 4f;
        UpdateTrack(AudioSettings.dspTime);
    }

    AudioSource NewSource(bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        if (loop) source.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
        return source;
    }

    AudioSource StormLoop(string name)
    {
        var source = NewSource(false);
        source.loop = true;
        source.clip = Load(name);
        source.volume = 0;
        source.Play();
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

    AudioClip PortOrBossTheme()
    {
        if (playerCtrl.isInPort) return portMusic;
        if (waveManager.isBossWave && waveManager.currentWave < waveManager.waves.Count)
        {
            var boss = waveManager.waves[waveManager.currentWave].bossPrefab;
            if (boss && themes.TryGetValue(boss, out var theme) && theme) return theme;
            return bossMusic;
        }
        return null;
    }

    void UpdateTrack(double now)
    {
        var clip = PortOrBossTheme();
        if (!clip)
        {
            // Only a confirmed card starts the interval. Port and boss themes always win.
            if (now < nextCardAt && current && rewardThemes.ContainsValue(current.clip)) return;
            clip = seaMusic;
            if (pendingReward && now >= nextCardAt)
            {
                clip = pendingReward;
                pendingReward = null;
                nextCardAt = now + CardIntervalSeconds;
            }
        }
        if (!current || current.clip != clip) Play(clip);
    }

    void Play(AudioClip clip)
    {
        // Keep every audible source alive if another transition interrupts the fade.
        AudioSource target = null;
        for (int i = 0; i < musicSources.Count; i++)
        {
            var source = musicSources[i];
            startGains[i] = Gain(i);
            if (source.clip == clip) target = source;
        }
        if (!target)
            target = musicSources.Find(source => !source.clip);
        if (!target)
        {
            target = NewSource(true);
            musicSources.Add(target);
            startGains.Add(0f);
        }
        if (!target.clip)
        {
            target.clip = clip;
            target.volume = 0f;
            target.Play();
        }
        current = target;
        fade = 0f;
    }

    float Gain(int index)
    {
        float start = startGains[index];
        float end = musicSources[index] == current ? 1f : 0f;
        float blend = Mathf.Sin(fade * Mathf.PI * .5f);
        return Mathf.Sqrt(Mathf.Lerp(start * start, end, blend * blend));
    }

    void Update()
    {
        UpdateTrack(AudioSettings.dspTime);
        fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime / FadeSeconds);
        float volume = audioSource.volume * (Time.time < duckUntil ? .35f : 1f);
        for (int i = 0; i < musicSources.Count; i++)
        {
            var source = musicSources[i];
            if (!source.clip) continue;
            source.volume = volume * Gain(i);
            if (fade >= 1 && source != current)
            {
                source.Stop();
                source.clip = null;
            }
        }

        // Follow the effects slider while preserving the balance between layers.
        float stormGain = Time.timeScale == 0 ? 0 : weather.volume;
        if (waveManager.isBossWave || Time.time < duckUntil) stormGain *= .55f;
        float step = weather.volume == 0 ? 1f : Time.unscaledDeltaTime * 2f;
        weatherGain = Mathf.MoveTowards(weatherGain, stormGain, step);
        rain.volume = weatherGain * .38f * SeaAtmosphere.Rain;
        wind.volume = weatherGain * .29f * SeaAtmosphere.Wind;

        if (Time.timeScale == 0 || Time.time < nextSound || Time.time < duckUntil) return;
        int index;
        do index = random.Next(ambience.Length); while (index == lastSound);
        lastSound = index;
        weather.pitch = .94f + (float)random.NextDouble() * .12f;
        weather.panStereo = (float)random.NextDouble() - .5f;
        float intensity = index == 2 ? 1f - SeaAtmosphere.Rain : .3f + .7f * SeaAtmosphere.Swell;
        weather.PlayOneShot(ambience[index], intensity * (waveManager.isBossWave ? .065f : .12f));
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
        pendingReward = theme;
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
