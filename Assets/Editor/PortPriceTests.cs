using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class PortPriceTests
{
    [Test]
    public void LoadingWithoutStarterPurchaseKeepsOnlyStarterAndSavedWeapons()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        try
        {
            var manager = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UnlockManager>(true)).Single();
            manager.UpdateWeaponStates(new() { "Harpoon" });
            Assert.IsTrue(manager.weaponUnlocks.isHarpoonUnlocked);
            manager.UpdateWeaponStates(new() { UnlockManager.CrewName });
            Assert.True(manager.weaponUnlocks.MusketeersActive);
            manager.UpdateWeaponStates(new() { UnlockManager.CrewName }, true);
            Assert.True(manager.weaponUnlocks.isMusketeersUnlocked);
            Assert.False(manager.weaponUnlocks.MusketeersActive);
            manager.UpdateWeaponStates(new());
            Assert.False(manager.weaponUnlocks.isMusketeersUnlocked);
            Assert.IsTrue(manager.weaponUnlocks.isHandCannonUnlocked);
            Assert.IsFalse(manager.weaponUnlocks.isHarpoonUnlocked);
            foreach (var weapon in manager.weapons)
            {
                bool starter = weapon.name == "Cannon";
                Assert.AreEqual(starter, weapon.associatedBuilding.activeSelf, weapon.name);
                Assert.AreEqual(!starter, weapon.buyButton.gameObject.activeSelf, weapon.name);
                Assert.AreEqual(!starter, weapon.priceText.gameObject.activeSelf, weapon.name);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    [Test]
    public void ShipPurchasesAcrossConfiguredWaves()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var waves = roots.SelectMany(r => r.GetComponentsInChildren<WaveManager>(true)).Single().waves;
            var prices = roots.SelectMany(r => r.GetComponentsInChildren<Prices>(true)).Single();
            var ship = prices.statsUpgradePrices;
            var wallet = new SoulWallet();
            var run = new VoyageSouls(wallet);
            int[] checkpoints = { 1, 2, 3, 5, 10, 15, 20, 25, 30 };
            int[] rewards = { 2, 5, 8, 27, 58, 95, 136, 179, 327 };
            int[] mixed = { 0, 0, 1, 2, 5, 7, 10, 11, 16 };
            int[] healthOnly = { 0, 0, 1, 2, 4, 5, 6, 7, 9 };
            int check = 0;
            for (int n = 1; n <= waves.Count; n++)
            {
                var wave = waves[n - 1];
                foreach (var group in wave.enemyConfigs)
                {
                    if (group.enemyPrefab.CompareTag("Treasure")) continue;
                    for (int k = 0; k < group.count; k++) run.RecordKill();
                }
                if (wave.bossPrefab) run.RecordBossKill(n);
                run.CompleteWave(n);
                if (n == waves.Count) run.Finish(true);
                if (n != checkpoints[check]) continue;
                Assert.AreEqual(rewards[check], wallet.Balance, $"Wave {n}");
                Assert.AreEqual(mixed[check], BuyShipUpgrades(ship, wallet.Balance), $"Wave {n}");
                Assert.AreEqual(healthOnly[check], BuyShipUpgrades(ship, wallet.Balance, true), $"Wave {n}");
                check++;
            }
            Assert.AreEqual(checkpoints.Length, check);
            Assert.AreEqual(5, BuyShipUpgrades(ship, 2 * 27));
            Assert.AreEqual(23, BuyShipUpgrades(ship, 2 * wallet.Balance));
            Assert.AreEqual(35, BuyShipUpgrades(ship, 5 * wallet.Balance));
            var unlocks = roots.SelectMany(r => r.GetComponentsInChildren<UnlockManager>(true)).Single();
            int unlockCost = unlocks.weapons.Sum(w => w.price);
            Assert.That(unlockCost, Is.InRange(rewards[5] + 1, rewards[6]));
            Assert.That(unlockCost + UnlockManager.CrewPrice, Is.InRange(rewards[6] + 1, rewards[7]));
            Assert.AreEqual(0, unlocks.weapons.Single(w => w.name == "Cannon").price);
            Assert.LessOrEqual(ship.maxHealthPrice + prices.artilleryUpgrades.damagePrice, rewards[3]);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static int BuyShipUpgrades(StatsUpgradePrices ship, int budget, bool healthOnly = false)
    {
        var costs = new[] { ship.maxHealthPrice, ship.luckPrice, ship.armorPrice, ship.moveSpeedPrice, ship.lifeRegenPrice };
        var growth = new[] { ship.maxHealthPriceIncrease, ship.luckPriceIncrease, ship.armorPriceIncrease,
                             ship.moveSpeedPriceIncrease, ship.lifeRegenPriceIncrease };
        var percent = new[] { ship.isMaxHealthPriceIncreasePercentage, ship.isLuckPriceIncreasePercentage,
                              ship.isArmorPriceIncreasePercentage, ship.isMoveSpeedPriceIncreasePercentage,
                              ship.isLifeRegenPriceIncreasePercentage };
        int bought = 0;
        while (true)
        {
            int index = healthOnly ? 0 : System.Array.IndexOf(costs, costs.Min());
            Assert.Positive(costs[index]);
            if (budget < costs[index]) return bought;
            budget -= costs[index];
            costs[index] = Prices.NextPrice(costs[index], growth[index], percent[index]);
            bought++;
        }
    }

    [Test]
    public void OldPriceRanksAreRestoredOnlyOnce()
    {
        var data = new GameData
        {
            Coins = 1000, Souls = 27, maxHealth = 52, moveSpeed = 45,
            artilleryUpgradesData = new ArtilleryUpgradesData { damagePrice = 36 },
            barrelFactoryUpgradesData = new BarrelFactoryUpgradesData { barrelCooldownPrice = 1100 },
            harpoonStationUpgradesData = new HarpoonStationUpgradesData { launchSpeedPrice = 300 },
            arsenalHubUpgradesData = new ArsenalHubUpgradesData { bulletsPerSidePrice = 1000 }
        };
        data.PrepareSoulPrices();
        data = JsonUtility.FromJson<GameData>(JsonUtility.ToJson(data));
        data.PrepareSoulPrices();
        Assert.AreEqual(15, data.maxHealthPrice);
        Assert.AreEqual(17, data.moveSpeedPrice);
        Assert.AreEqual(15, data.artilleryUpgradesData.damagePrice);
        Assert.AreEqual(38, data.barrelFactoryUpgradesData.barrelCooldownPrice);
        Assert.AreEqual(15, data.harpoonStationUpgradesData.launchSpeedPrice);
        Assert.AreEqual(58, data.arsenalHubUpgradesData.bulletsPerSidePrice);
        Assert.AreEqual(1000, data.Coins);
        Assert.AreEqual(27, data.Souls);
    }

    [Test]
    public void LateRanksRemainAffordableAndNeverOverflow()
    {
        Assert.AreEqual(120, Prices.NextPrice(100, 40, true));
        Assert.AreEqual(150, Prices.NextPrice(100, 75, true));
        Assert.AreEqual(int.MaxValue, Prices.NextPrice(int.MaxValue - 1, 50, true));
    }
}
