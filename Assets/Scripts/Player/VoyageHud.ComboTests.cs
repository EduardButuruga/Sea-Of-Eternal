using UnityEngine;
using UnityEngine.UI;

public sealed partial class VoyageHud
{
    private static RectTransform comboPanel;
    public static bool ComboMenuOpen => comboPanel;
    private ComboTestSelection combo = new(WeaponKind.HandCannon);

    private void CloseComboMenu()
    {
        if (!comboPanel) return;
        comboPanel.gameObject.SetActive(false);
        Destroy(comboPanel.gameObject);
        comboPanel = null;
    }

    private void ToggleComboMenu()
    {
        if (comboPanel)
        {
            CloseComboMenu();
            return;
        }

        var canvas = player.levelText.canvas.rootCanvas.transform;
        var shade = Block(canvas, "Combo tests", 0, 0, 0, 0, new Color32(5, 14, 33, 246));
        shade.raycastTarget = true;
        comboPanel = shade.rectTransform;
        comboPanel.anchorMin = Vector2.zero;
        comboPanel.anchorMax = Vector2.one;
        var root = Block(comboPanel, "Loadout", 0, 0, 1400, 930, Color.clear).rectTransform;
        var size = ((RectTransform)canvas).rect.size;
        root.localScale = Vector3.one * Mathf.Min(1, size.x / 1400, size.y / 930);
        ShopLabel(root, "Combo test", 0, 400, 800, 86, 68, Cream);
        var close = WoodButton(root, "Close", 545, 400, 210, 68);
        ShopLabel(close.transform, "Close   F2", 0, 0, 178, 46, 28, Cream);
        Bind(close, CloseComboMenu);

        string[] weapons = { "Hand Cannon", "Double Cannon", "Barrels", "Harpoon", "Musketeers" };
        string[] tiers = { "BRANCH", "SPECIALIZATION", "LEGENDARY" };
        var tabs = new Image[weapons.Length];
        var cards = new Image[10];
        var titles = new Text[10];
        var subtitles = new Text[10];
        var launch = WoodButton(root, "Start wave 5", 0, -332, 480, 78);
        var action = ShopLabel(launch.transform, "", 0, 0, 440, 60, 36, Brass);
        Bind(launch, StartComboTest);
        var effect = ShopLabel(root, "", 0, -415, 1300, 78, 30, Cream);
        effect.name = "Combo effect";

        void Refresh()
        {
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].color = (int)combo.Weapon == i ? Brass : Color.white;
            for (int i = 0; i < cards.Length; i++)
            {
                var recipe = combo.Get(i);
                bool active = combo.Active(i);
                cards[i].color = active ? Brass : Color.white;
                titles[i].text = (active ? "+  " : "") + recipe.Id + "    " + recipe.Name;
                titles[i].color = active ? Brass : Cream;
                subtitles[i].text = (i == 9 ? "Secret   /   " : "") + recipe.Evolution;
            }
            launch.GetComponent<Button>().interactable = combo.Items != Ammo.None;
            action.text = combo.Items == Ammo.None ? "Select a combo" : "Start wave 5";
        }

        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            var tab = tabs[i] = WoodButton(root, weapons[i], (i - 2f) * 267, 299, 258, 78);
            ShopLabel(tab.transform, weapons[i], 0, 0, 240, 55, 29, Cream);
            Bind(tab, () =>
            {
                if ((int)combo.Weapon != index)
                {
                    combo = new ComboTestSelection((WeaponKind)index);
                    effect.text = "";
                }
                Refresh();
            });
        }
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            float x = i == 9 ? 0 : (i / 3 - 1) * 440;
            if (i < 9 && i % 3 == 0) ShopLabel(root, tiers[i / 3], x, 208, 410, 46, 27, Brass);
            var card = cards[i] = WoodButton(root, "Recipe " + i, x, i == 9 ? -229 : 127 - i % 3 * 117, 424, 110);
            titles[i] = ShopLabel(card.transform, "", 0, 17, 382, 47, 33, Cream);
            subtitles[i] = ShopLabel(card.transform, "", 0, -22, 380, 36, 24, Cream);
            Bind(card, () =>
            {
                combo.Toggle(index);
                var recipe = combo.Get(index);
                effect.text = $"<color=#FFCE79>{recipe.Name}</color>\n{recipe.Description}";
                Refresh();
            });
        }
        Refresh();
    }

    private void StartComboTest()
    {
        var health = PlayerHealth.Instance;
        var start = health.startWaves;
        var manager = WaveManager.Instance;
        if (!comboPanel || combo.Items == Ammo.None || !start || !start.Activ || !manager ||
            start.waveManager != manager || manager.Run != null || manager.waves.Count < 5 ||
            player.playerStats.InVoyage || Time.timeScale <= 0) return;

        if (combo.Weapon == WeaponKind.Musketeers)
        {
            CloseComboMenu();
            manager.currentWave = 4;
            var test = new WaveManager.VoyageTotals(new SoulWallet());
            start.Depart(test);
            manager.EnsureCrew();
            combo.Apply(test.Evolution, test.Market, player.playerStats);
            return;
        }

        var armory = FindAnyObjectByType<UnlockManager>(FindObjectsInactive.Include);
        string name = combo.Weapon switch
        {
            WeaponKind.DoubleCannon => "Tunuri",
            WeaponKind.Barrels => "Explosive Barrel",
            WeaponKind.Harpoon => "Harpoon",
            _ => "Cannon"
        };
        var weapon = System.Array.Find(armory.weapons, entry => entry.name == name);
        if (weapon == null) return;

        // Borrow the combat components without buying the weapon or changing the save.
        bool visible = weapon.weaponGameObject.activeSelf;
        bool enabledBefore = weapon.scriptToEnable && weapon.scriptToEnable.enabled;
        bool barrels = start.playerController.areBarrelsUnlocked;
        weapon.weaponGameObject.SetActive(true);
        if (weapon.scriptToEnable) weapon.scriptToEnable.enabled = true;
        if (weapon.unlocksBarrels) start.playerController.areBarrelsUnlocked = true;
        health.VoyageEnded += Restore;
        void Restore(PlayerHealth ship)
        {
            ship.VoyageEnded -= Restore;
            if (weapon.scriptToEnable) weapon.scriptToEnable.enabled = enabledBefore;
            weapon.weaponGameObject.SetActive(visible);
            start.playerController.areBarrelsUnlocked = barrels;
        }

        CloseComboMenu();
        manager.currentWave = 4;
        var run = new WaveManager.VoyageTotals(new SoulWallet());
        start.Depart(run);
        combo.Apply(run.Evolution, run.Market, player.playerStats);
    }
}
