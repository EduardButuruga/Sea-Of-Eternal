using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class ExperienceCurveTests
{
    [Test]
    public void ThresholdsIncreaseAndRewardsRoundDownPerKill()
    {
        Assert.AreEqual(600, ExperienceCurve.RequiredForNextLevel(1));
        Assert.AreEqual(761, ExperienceCurve.RequiredForNextLevel(2));
        Assert.AreEqual(16, ExperienceCurve.Reward(15, 1.1f));
        for (int level = 1; level < 100; level++)
            Assert.Greater(ExperienceCurve.RequiredForNextLevel(level + 1),
                           ExperienceCurve.RequiredForNextLevel(level));
    }

    [TestCase(1f, 153620, 29, 3890)]
    [TestCase(1.1f, 168866, 30, 5712)]
    [TestCase(1.6f, 245792, 35, 3423)]
    public void SimulateConfiguredWaves(float multiplier, int expectedTotal, int expectedLevel, int expectedRemainder)
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        try
        {
            var waves = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<WaveManager>(true)).Single().waves;
            Assert.AreEqual(30, waves.Count);
            int level = 1;
            int remaining = 0;
            int total = 0;
            int waveNumber = 0;
            foreach (var wave in waves)
            {
                waveNumber++;
                int earned = 0;
                foreach (var group in wave.enemyConfigs)
                    earned += group.count * ExperienceCurve.Reward(BaseXp(group.enemyPrefab), multiplier);
                if (wave.bossPrefab)
                    earned += ExperienceCurve.Reward(BaseXp(wave.bossPrefab), multiplier);

                total += earned;
                remaining += earned;
                while (remaining >= ExperienceCurve.RequiredForNextLevel(level))
                {
                    remaining -= ExperienceCurve.RequiredForNextLevel(level);
                    level++;
                }
                if (waveNumber == 1) Assert.AreEqual(2, level);
                if (waveNumber % 5 == 0)
                    TestContext.WriteLine($"Wave {waveNumber}: {total} XP, level {level}, {remaining} carried");
            }
            Assert.AreEqual(expectedTotal, total);
            Assert.AreEqual(expectedLevel, level);
            Assert.AreEqual(expectedRemainder, remaining);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static int BaseXp(GameObject prefab)
    {
        if (prefab.CompareTag("Treasure")) return 0;
        // The six bosses and regular enemies expose xpValue on different components.
        foreach (var component in prefab.GetComponents<MonoBehaviour>())
        {
            using var serialized = new SerializedObject(component);
            var xp = serialized.FindProperty("xpValue");
            if (xp != null) return xp.intValue;
        }
        Assert.Fail($"Missing XP reward on {prefab.name}");
        return 0;
    }
}
