using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WaveManager : MonoBehaviour
{
    [System.Serializable]
    public class EnemyConfig
    {
        public GameObject enemyPrefab;
        public int count;
    }

    [System.Serializable]
    public class WaveConfig
    {
        public List<EnemyConfig> enemyConfigs;
        public GameObject bossPrefab;
        public float timeBetweenEnemies = 0.1f;
    }

    public static WaveManager Instance { get; private set; }

    public List<WaveConfig> waves;
    public Text waveText;
    public Text waveAnnouncementText;
    public Text warningText;
    [SerializeField] private GameObject[] bountyEnemies;
    public float spawnDistance = 20f;
    public float fadeDuration = 1f;

    public int currentWave = 0;
    private Camera mainCamera;
    private List<GameObject> activeEnemies = new List<GameObject>();
    private int totalEnemiesInWave;
    private bool bossSpawned = false;
    public bool isBossWave = false; // Boolean pentru a verifica dacă este o rundă de boss

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        mainCamera = Camera.main;
        UpdateWaveText();
    }

    public sealed class VoyageTotals
    {
        private readonly double departure = Time.timeAsDouble;
        public int Seconds => (int)(Time.timeAsDouble - departure);
        public VoyageMarket Market { get; }
        public CannonCombat Cannon { get; }
        public VoyageTotals(SoulWallet wallet = null)
        {
            Souls = new VoyageSouls(wallet ?? CoinManager.instance.Souls);
            Market = new VoyageMarket(Evolution);
            Cannon = new CannonCombat(this);
        }
        public VoyageRelics Relics { get; } = new();
        public WeaponEvolution Evolution { get; } = new();
        public VoyageSupplies Supplies { get; } = new();
        public VoyageGold Gold { get; } = new();
        public VoyageSouls Souls { get; }
        public int Experience, Cards, HealthLost;
    }

    public bool CombatActive { get; private set; }
    private LegendaryEffects legend;
    internal LegendaryEffects Legend => legend ? legend :
        legend = new GameObject("Legendary effects").AddComponent<LegendaryEffects>();

    public Musketeers Crew { get; private set; }
    public BarrelField Barrels { get; private set; }
    public VoyageTotals Run { get; private set; }
    public WavePreparation Preparation { get; } = new();
    private VoyageHud evolutionHud;
    public FloatingChest WaterChest { get; private set; }

    private void PrepareWaterChest()
    {
        if (WaterChest && WaterChest.Targeted) return;
        ClearWaterChest();
        var reward = VoyageChest.FloatingReward(currentWave + 1);
        if (reward == null) return;
        var stats = PlayerHealth.Instance.playerStats;
        var weapons = stats.GetComponent<PlayerXp>().rewardSelection.weaponUnlocks;
        if (weapons.isHarpoonUnlocked && stats.TryGetComponent(out HarpoonController hook) && hook.isActiveAndEnabled)
            WaterChest = FloatingChest.Spawn(reward, stats.transform, new HarpoonStats(stats).Reach);
    }

    private void ClearWaterChest()
    {
        if (WaterChest)
        {
            if (WaterChest.Targeted && PlayerHealth.Instance)
                PlayerHealth.Instance.GetComponent<HarpoonController>()?.CancelChest();
            Destroy(WaterChest.gameObject);
        }
        WaterChest = null;
    }

    public bool Retrieve(FloatingChest chest)
    {
        if (!chest || chest != WaterChest || !chest.Hooked || Run == null) return false;
        var selection = PlayerHealth.Instance.playerStats.GetComponent<PlayerXp>().rewardSelection;
        if (!selection.TryShowChest(chest.Reward, fromWater: true)) return false;
        ClearWaterChest();
        return true;
    }

    private void Update() => Run?.Supplies.Tick(Time.deltaTime);

    public void RecordBossKill()
    {
        Run?.Souls.RecordBossKill(currentWave + 1);
    }

    public void StartWaves() => StartWaves(null);

    internal void StartWaves(VoyageTotals voyage)
    {
        if (Run != null || currentWave >= waves.Count) return;
        Run = voyage ?? new VoyageTotals();
        UpdateWaveText();
        CombatActive = true;
        Barrels = new GameObject("Barrel field").AddComponent<BarrelField>();
        var player = PlayerHealth.Instance.playerStats;
        if (player.GetComponent<PlayerXp>().rewardSelection.weaponUnlocks.MusketeersActive)
            EnsureCrew();
        StartCoroutine(SpawnWaves());
    }

    internal void EnsureCrew()
    {
        if (Crew || Run == null) return;
        Crew = new GameObject("Musketeer crew").AddComponent<Musketeers>();
        Crew.Initialize(this, PlayerHealth.Instance.playerStats);
    }

    public GameObject ResolveBountyEnemy(BountyScroll contract)
    {
        int slot = Array.IndexOf(BountyScroll.All, contract);
        if (slot < 0) return null;
        if (bountyEnemies != null && slot < bountyEnemies.Length && bountyEnemies[slot])
            return bountyEnemies[slot];

        // Scenes saved before bountyEnemies was added still contain the original wave prefabs.
        foreach (var wave in waves)
        {
            if (wave?.enemyConfigs == null) continue;
            foreach (var group in wave.enemyConfigs)
                if (group?.enemyPrefab && group.enemyPrefab.name == contract.PrefabName)
                    return group.enemyPrefab;
        }
        return null;
    }

    private IEnumerator SpawnWaves()
    {
        ShowWaveAnnouncement();
        yield return new WaitForSeconds(3f);
        HideWaveAnnouncement();

        while (currentWave < waves.Count)
        {
            PrepareWaterChest();
            WaveConfig waveConfig = waves[currentWave];
            int killsAtStart = Run.Souls.Kills;
            var contract = Run.Market.Wave == currentWave + 1 ? Run.Market.Contract : null;
            var target = contract != null ? ResolveBountyEnemy(contract) : null;
            if (!target) contract = null;
            if (contract != null)
            {
                // Replace combat groups only. Treasure spawns and the serialized wave stay intact.
                var groups = waveConfig.enemyConfigs.FindAll(group => group.enemyPrefab.CompareTag("Treasure"));
                groups.Add(new EnemyConfig
                {
                    enemyPrefab = target,
                    count = contract.Count
                });
                waveConfig = new WaveConfig { enemyConfigs = groups, timeBetweenEnemies = .12f };
            }

            totalEnemiesInWave = 0;
            foreach (var enemyConfig in waveConfig.enemyConfigs)
            {
                totalEnemiesInWave += enemyConfig.count;
            }

            foreach (var enemyConfig in waveConfig.enemyConfigs)
            {
                for (int i = 0; i < enemyConfig.count; i++)
                {
                    if (contract != null && i > 0 && i % 40 == 0)
                    {
                        while (CountActiveEnemies() > 10) yield return null;
                        yield return new WaitForSeconds(1f);
                    }
                    SpawnEnemy(enemyConfig.enemyPrefab);
                    yield return new WaitForSeconds(waveConfig.timeBetweenEnemies);
                }
            }

            while (true)
            {
                activeEnemies.RemoveAll(enemy => enemy == null);

                int remaining = CountActiveEnemies();

                // A final volley can kill the last few enemies in the same frame.
                if (!bossSpawned && remaining <= 3 && waveConfig.bossPrefab != null)
                {
                    SpawnBoss(waveConfig.bossPrefab);
                    bossSpawned = true;
                    isBossWave = true;
                }
                else if (remaining == 0)
                {
                    break;
                }

                yield return null;
            }

            CombatActive = false;
            PlayerHealth.Instance.GetComponent<HarpoonController>()?.CancelCombat();
            Barrels.Clear();
            Run.Supplies.EndWave();
            int beforeReward = Run.Souls.Earned;
            Run.Souls.CompleteWave(currentWave + 1);
            if (contract != null && Run.Souls.Kills - killsAtStart >= contract.Count)
                Run.Souls.TryCompleteContract(currentWave + 1, contract.Reward);
            bossSpawned = false;
            isBossWave = false;
            if (currentWave == waves.Count - 1)
            {
                // Wait for gameplay to resume before showing the victory report.
                while (Time.timeScale == 0f)
                    yield return null;
                PlayerHealth.Instance.CompleteVoyage();
                yield break;
            }
            // The preparation panel replaces the incoming announcement after wave one.
            var stats = PlayerHealth.Instance.playerStats;
            var selection = stats.GetComponent<PlayerXp>().rewardSelection;
            var weapons = selection.weaponUnlocks;
            if (currentWave + 1 is 10 or 20)
            {
                while (Time.timeScale == 0f) yield return null;
                if (PlayerHealth.Instance.healthBar.TryGetComponent(out evolutionHud) && evolutionHud.isActiveAndEnabled)
                {
                    evolutionHud.ShowRelics(Run, currentWave + 1);
                    while (evolutionHud && evolutionHud.ChoosingEvolution) yield return null;
                }
                evolutionHud = null;
            }
            else if (waveConfig.bossPrefab)
            {
                // A harpoon delivery or the pause menu may already own the screen.
                while (Time.timeScale == 0f) yield return null;
                var offers = EvolutionOffer.Available(Run.Evolution, currentWave + 1, weapons, selection.checkboxCtrl);
                if (offers.Length > 0 && PlayerHealth.Instance.healthBar.TryGetComponent(out evolutionHud)
                    && evolutionHud.isActiveAndEnabled)
                {
                    evolutionHud.ShowEvolution(Run, offers);
                    while (evolutionHud && evolutionHud.ChoosingEvolution) yield return null;
                }
                evolutionHud = null;
            }
            bool targetsAvailable = Array.TrueForAll(BountyScroll.All, scroll => ResolveBountyEnemy(scroll));
            Run.Market.Prepare(currentWave + 2, waves[currentWave + 1].bossPrefab, stats, weapons, targetsAvailable);
            Preparation.Begin(Run.Souls.Earned - beforeReward);
            while (Preparation.Active || Preparation.Departing || Time.timeScale == 0f)
            {
                yield return null;
                if (Time.timeScale > 0f) Preparation.Tick(Time.deltaTime);
            }
            currentWave++;
            Barrels.enabled = true;
            CombatActive = true;
            Run.Supplies.StartWave(stats);
            UpdateWaveText();
        }
    }

    public int CountActiveEnemies()
    {
        int count = 0;
        foreach (var enemy in activeEnemies)
            if (enemy && !enemy.CompareTag("Treasure")) count++;
        return count;
    }

    private void SpawnEnemy(GameObject enemyPrefab)
    {
        Vector2 spawnPosition = GetRandomSpawnPosition();
        GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        activeEnemies.Add(enemy);
    }

    private void SpawnBoss(GameObject bossPrefab)
    {
        Vector2 spawnPosition = GetRandomSpawnPosition();
        GameObject boss = Instantiate(bossPrefab, spawnPosition, Quaternion.identity);
        activeEnemies.Add(boss);
    }

    private Vector2 GetRandomSpawnPosition()
    {
        // A circle beyond the viewport corners keeps travel distances uniform.
        float halfHeight = mainCamera.orthographicSize;
        float halfWidth = halfHeight * mainCamera.aspect;
        float radius = Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight) + spawnDistance;
        float angle = UnityEngine.Random.value * Mathf.PI * 2f;
        return (Vector2)mainCamera.transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }

    private void UpdateWaveText()
    {
        waveText.text = "Wave: " + (currentWave + 1);
    }

    public void ShowWaveAnnouncement()
    {
        waveAnnouncementText.text = "Wave " + (currentWave + 1) + " incoming...";
        StartCoroutine(FadeTextInAndOut(waveAnnouncementText));

        if (waves[currentWave].bossPrefab != null)
        {
            warningText.text = "BEWARE!!!";
            warningText.color = Color.red;
            StartCoroutine(FadeTextInAndOut(warningText));
        }
        else
        {
            warningText.gameObject.SetActive(false);
        }

        Debug.Log("Next wave: " + (currentWave + 1));
    }

    public void HideWaveAnnouncement()
    {
        waveAnnouncementText.gameObject.SetActive(false);
        warningText.gameObject.SetActive(false);
    }

    private IEnumerator FadeTextInAndOut(Text text)
    {
        text.gameObject.SetActive(true);
        for (float t = 0.01f; t < fadeDuration; t += Time.deltaTime)
        {
            text.color = new Color(text.color.r, text.color.g, text.color.b, Mathf.Lerp(0, 1, t / fadeDuration));
            yield return null;
        }

        yield return new WaitForSeconds(1f);

        for (float t = 0.01f; t < fadeDuration; t += Time.deltaTime)
        {
            text.color = new Color(text.color.r, text.color.g, text.color.b, Mathf.Lerp(1, 0, t / fadeDuration));
            yield return null;
        }

        text.gameObject.SetActive(false);
    }

    public void FinishVoyage()
    {
        if (evolutionHud) evolutionHud.CloseEvolution();
        evolutionHud = null;
        ClearWaterChest();
        CombatActive = false;
        if (PlayerHealth.Instance) PlayerHealth.Instance.GetComponent<HarpoonController>()?.CancelAll();
        Preparation.Reset();
        if (legend)
        {
            legend.gameObject.SetActive(false);
            Destroy(legend.gameObject);
            legend = null;
            VoyageSounds.Current?.StopLegendary();
        }
        if (Crew)
        {
            Crew.gameObject.SetActive(false);
            Destroy(Crew.gameObject);
            Crew = null;
        }
        if (Barrels)
        {
            Barrels.Clear();
            Destroy(Barrels.gameObject);
            Barrels = null;
        }
        Run?.Supplies.EndWave();
        Run?.Souls.Finish(false);
        Run?.Gold.Close();
        Run = null;
    }

    public void ResetWaves()
    {
        FinishVoyage();
        StopAllCoroutines();
        bossSpawned = false;
        isBossWave = false;
        waveAnnouncementText.gameObject.SetActive(false);
        warningText.gameObject.SetActive(false);
        currentWave = 0;
        activeEnemies.ForEach(enemy => Destroy(enemy));
        activeEnemies.Clear();
        UpdateWaveText();
    }
}
