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
        [NonSerialized] public bool bounty;
    }

    [System.Serializable]
    public class WaveConfig
    {
        public List<EnemyConfig> enemyConfigs;
        public GameObject bossPrefab;
        [NonSerialized] public BountyScroll contract;
        public float timeBetweenEnemies = 0.1f;
    }

    // Keep the full enemy roster and its rewards while easing the first encounters.
    public static (float healthCap, int damageCap, float spawnDelay) OpeningDifficulty(int wave) => wave switch
    {
        1 => (8f, 1, .52f),
        2 => (10f, 1, .45f),
        3 => (15f, 1, .38f),
        4 => (20f, 2, .34f),
        _ => (float.PositiveInfinity, int.MaxValue, 0f)
    };

    internal (float healthCap, int damageCap, float spawnDelay) Difficulty =>
        OpeningDifficulty(Horde == null ? currentWave + 1 : 0);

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
    public HordePool Horde { get; private set; }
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
        public VoyageLog Log { get; }
        public CannonCombat Cannon { get; }
        public VoyageTotals(SoulWallet wallet = null)
        {
            Souls = new VoyageSouls(wallet ?? CoinManager.instance.Souls);
            Market = new VoyageMarket(Evolution);
            Log = new VoyageLog(Evolution, Market);
            Cannon = new CannonCombat(this);
        }
        public VoyageRelics Relics { get; } = new();
        public WeaponEvolution Evolution { get; } = new();
        public VoyageSupplies Supplies { get; } = new();
        public VoyageGold Gold { get; } = new(startingGold: 25);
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
        if (Run != null || currentWave < 0 || currentWave >= waves.Count || waves[currentWave] == null) return;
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
        if (contract == null) return null;
        int slot = Array.FindIndex(BountyScroll.All, item => item.PrefabName == contract.PrefabName);
        if (slot < 0) return null;
        if (bountyEnemies != null && slot < bountyEnemies.Length && bountyEnemies[slot] &&
            bountyEnemies[slot].name == contract.PrefabName && bountyEnemies[slot].GetComponent<maxHealth>())
            return bountyEnemies[slot];

        // Scenes saved before bountyEnemies was added still contain the original wave prefabs.
        if (waves == null) return null;
        foreach (var wave in waves)
        {
            if (wave?.enemyConfigs == null) continue;
            foreach (var group in wave.enemyConfigs)
                if (group?.enemyPrefab && group.enemyPrefab.name == contract.PrefabName && group.enemyPrefab.GetComponent<maxHealth>())
                    return group.enemyPrefab;
        }
        return null;
    }

    private IEnumerator SpawnWaves()
    {
        PendingEnemies = CountPlannedEnemies(waves[currentWave]);
        ShowWaveAnnouncement();
        yield return new WaitForSeconds(3f);
        HideWaveAnnouncement();

        while (currentWave >= 0 && currentWave < waves.Count)
        {
            PrepareWaterChest();
            int number = currentWave + 1;
            var chosen = Run.Market.Wave == number ? Run.Market.Contract : null;
            Run.Market.CloseOffers();
            var waveConfig = BountyScroll.Plan(waves[currentWave], number, chosen, ResolveBountyEnemy(chosen));
            PendingEnemies = CountPlannedEnemies(waveConfig);
            var contract = waveConfig.contract;
            Horde = contract == null ? null : new HordePool(contract);
            foreach (var group in waveConfig.enemyConfigs)
            {
                var delay = new WaitForSeconds(Mathf.Max(waveConfig.timeBetweenEnemies, Difficulty.spawnDelay));
                for (int i = 0; i < group.count; i++)
                {
                    if (group.bounty && i > 0 && i % contract.Limit == 0)
                    {
                        while (CountActiveEnemies() > 0) yield return null;
                        yield return new WaitForSeconds(.65f);
                    }
                    SpawnEnemy(group.enemyPrefab, group.bounty);
                    if (!group.enemyPrefab.CompareTag("Treasure")) PendingEnemies--;
                    yield return delay;
                }
            }

            while (true)
            {
                int remaining = CountActiveEnemies();

                // A final volley can kill the last few enemies in the same frame.
                if (!bossSpawned && remaining <= 3 && waveConfig.bossPrefab != null)
                {
                    SpawnBoss(waveConfig.bossPrefab);
                    PendingEnemies--;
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
            CannonballEffects.Current?.ClearWhirlpools();
            PlayerHealth.Instance.GetComponent<HarpoonController>()?.CancelCombat();
            Barrels.Clear();
            Run.Supplies.EndWave();
            int beforeReward = Run.Souls.Earned;
            Run.Souls.CompleteWave(currentWave + 1);
            if (Horde != null)
            {
                bool paid = Horde.Kills == contract.Count && Run.Souls.TryCompleteContract(number, contract.Reward);
                Run.Log.Hunt(number, contract, paid);
            }
            CloseHorde();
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
            Run.Market.Prepare(currentWave + 2, waves[currentWave + 1]?.bossPrefab, stats, weapons,
                available: scroll => ResolveBountyEnemy(scroll));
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

    public IReadOnlyList<GameObject> WaveObjects => activeEnemies;
    public GameObject ActiveBoss { get; private set; }
    public int PendingEnemies { get; private set; }

    public static int CountPlannedEnemies(WaveConfig plan)
    {
        int count = plan.bossPrefab ? 1 : 0;
        if (plan.enemyConfigs == null) return count;
        foreach (var group in plan.enemyConfigs)
            if (group?.enemyPrefab && !group.enemyPrefab.CompareTag("Treasure"))
                count += Mathf.Max(0, group.count);
        return count;
    }

    public int CountActiveEnemies()
    {
        activeEnemies.RemoveAll(enemy => !enemy || !enemy.activeSelf);
        int count = 0;
        foreach (var enemy in activeEnemies)
            if (enemy && !enemy.CompareTag("Treasure")) count++;
        return count;
    }

    private void CloseHorde()
    {
        Horde?.Close();
        Horde = null;
    }

    private void SpawnEnemy(GameObject enemyPrefab, bool bounty)
    {
        Vector2 spawnPosition = GetRandomSpawnPosition();
        GameObject enemy;
        if (bounty)
        {
            bool reuse = enemyPrefab.GetComponent<PredatorMotion>();
            enemy = reuse ? Horde.Rent(enemyPrefab, spawnPosition, Quaternion.identity, out _)
                : Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            enemy.GetComponent<maxHealth>().BeginBounty(Horde, enemyPrefab, reuse, currentWave + 1);
        }
        else enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        activeEnemies.Add(enemy);
    }

    private void SpawnBoss(GameObject bossPrefab)
    {
        Vector2 spawnPosition = GetRandomSpawnPosition();
        GameObject boss = Instantiate(bossPrefab, spawnPosition, Quaternion.identity);
        ActiveBoss = boss;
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

        if (currentWave >= 0 && currentWave < waves.Count && waves[currentWave]?.bossPrefab != null)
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
        CannonballEffects.Current?.ClearWhirlpools();
        if (PlayerHealth.Instance) PlayerHealth.Instance.GetComponent<HarpoonController>()?.CancelAll();
        Preparation.Reset();
        CloseHorde();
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
        ActiveBoss = null;
        PendingEnemies = 0;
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
