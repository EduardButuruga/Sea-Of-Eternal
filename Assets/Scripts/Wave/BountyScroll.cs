using System.Collections.Generic;
using UnityEngine;

public sealed class BountyScroll
{
    public readonly string Name, Enemy, PrefabName, Risk;
    public readonly int Count, Reward, Limit;
    public readonly float HealthFactor, SpeedFactor;

    private BountyScroll(string name, string enemy, string prefab, int count, int reward,
        int limit, string risk, float health = 1, float speed = 1)
    {
        Name = name;
        Enemy = enemy;
        PrefabName = prefab;
        Count = count;
        Reward = reward;
        Limit = limit;
        Risk = risk;
        HealthFactor = health;
        SpeedFactor = speed;
    }

    public static readonly BountyScroll[] All =
    {
        new("Shark Hunter", "sharks", "Enemy 3", 400, 25, 40, "High • 10 packs"),
        new("Piranha Frenzy", "piranhas", "Enemy 2", 180, 12, 30, "Medium • 6 packs"),
        new("Orca Hunt", "orcas", "Enemy 1", 90, 15, 15, "High • 6 packs"),
        new("Pirate Invasion", "pirate ships", "GrayBoat", 36, 16, 9, "High • 4 fleets"),
        new("Endless Horde", "piranhas", "Enemy 2", 300, 18, 30, "High • 10 fast packs", 1, 1.15f),
        new("Blood Moon", "sharks", "Enemy 3", 100, 19, 20, "High • +40% speed", 1, 1.4f),
        new("Undead Waters", "ghost ships", "Ghost Boat", 24, 18, 6, "High • +25% HP", 1.25f),
        new("Royal Armada", "warships", "HellBoat", 15, 22, 5, "Extreme • +35% HP", 1.35f),
        new("Cursed Swarm", "piranhas", "Enemy 2", 160, 20, 32, "Cursed • double HP", 2),
        new("Cursed Deep", "orcas", "Enemy 1", 60, 24, 12, "Cursed • +50% HP & speed", 1.5f, 1.5f)
    };

    // Contract targets have a linear curve instead of compounding 20% for 30 waves.
    public float HealthScale(int wave) => HealthFactor * (1 + .05f * Mathf.Max(0, wave - 2));

    public static WaveManager.WaveConfig Plan(WaveManager.WaveConfig source, int wave,
        BountyScroll scroll, GameObject target)
    {
        source ??= new WaveManager.WaveConfig();
        bool replace = scroll != null && target && !source.bossPrefab && wave > 0 && wave % 5 != 0;
        var copy = new WaveManager.WaveConfig
        {
            bossPrefab = source.bossPrefab,
            timeBetweenEnemies = replace ? .12f : source.timeBetweenEnemies,
            enemyConfigs = new List<WaveManager.EnemyConfig>()
        };
        if (source.enemyConfigs != null)
            foreach (var group in source.enemyConfigs)
            {
                if (group == null || !group.enemyPrefab || group.count <= 0 ||
                    (replace && !group.enemyPrefab.CompareTag("Treasure"))) continue;
                copy.enemyConfigs.Add(new WaveManager.EnemyConfig { enemyPrefab = group.enemyPrefab, count = group.count });
            }
        if (replace)
        {
            copy.contract = scroll;
            copy.enemyConfigs.Add(new WaveManager.EnemyConfig { enemyPrefab = target, count = scroll.Count, bounty = true });
        }
        return copy;
    }
}
