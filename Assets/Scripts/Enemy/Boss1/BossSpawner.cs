using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossSpawner : MonoBehaviour
{
    [System.Serializable]
    public class EnemySpawnConfig
    {
        public GameObject enemyPrefab; // Prefab pentru inamicul de generat
        public int enemyCount; // Numărul de inamici de generat
    }

    public EnemySpawnConfig[] enemySpawnConfigs; // Configurațiile pentru fiecare tip de inamic
    public Transform[] spawnPoints; // Punctele din care pot fi generați inamicii
    public float spawnInterval = 5f; // Intervalul de timp între verificări și generări
    private bool canSpawn = true;
    private readonly List<GameObject> reinforcements = new();

    private void OnDestroy()
    {
        foreach (var reinforcement in reinforcements)
        {
            if (reinforcement != null)
                Destroy(reinforcement);
        }
    }

    void Start()
    {
        StartCoroutine(CheckAndSpawnEnemies());
    }

    private IEnumerator CheckAndSpawnEnemies()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            if (canSpawn && !AreEnemiesAlive())
            {
                Debug.Log("No enemies alive, spawning new enemies.");
                SpawnEnemies();
            }
            else
            {
                Debug.Log("Enemies still alive, waiting...");
            }
        }
    }

    private bool AreEnemiesAlive()
    {
        // Verifică dacă mai sunt inamici de tipurile specificate pe hartă
        foreach (var config in enemySpawnConfigs)
        {
            if (FindAnyObjectByType(config.enemyPrefab.GetComponent<Enemy>().GetType()) != null)
            {
                Debug.Log("Enemies found: " + config.enemyPrefab.name);
                return true;
            }
        }
        return false;
    }

    private void SpawnEnemies()
    {
        reinforcements.RemoveAll(enemy => enemy == null);
        var available = new List<Transform>(spawnPoints);
        available.RemoveAll(point => point == null);
        int ring = 0;
        if (available.Count == 0) return;
        foreach (var config in enemySpawnConfigs)
        {
            for (int i = 0; i < config.enemyCount; i++)
            {
                // Larger groups reuse the anchors on a wider ring.
                if (available.Count == 0)
                {
                    ring++;
                    foreach (var point in spawnPoints)
                        if (point != null) available.Add(point);
                }
                int index = Random.Range(0, available.Count);
                Transform spawnPoint = available[index];
                available.RemoveAt(index);
                Vector3 outward = (spawnPoint.position - transform.position).normalized;
                Vector3 position = spawnPoint.position + outward * (ring * 6f);
                reinforcements.Add(Instantiate(config.enemyPrefab, position, spawnPoint.rotation));
                Debug.Log("Spawned " + config.enemyPrefab.name + " at " + position);
            }
        }
    }
}
