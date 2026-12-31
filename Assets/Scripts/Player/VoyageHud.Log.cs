using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class VoyageHud
{
    private Image logButton;
    private Text primaryLine, nextLine, relicLine, secretLine;
    private RectTransform book;
    private float bookSpeed, nextRead, secretUntil;
    private WaveManager.VoyageTotals displayed;
    private string seenSecret;
    private List<string>[] reportPages;
    private static readonly string[] Sections = { "Voyage", "Weapons", "Gear", "Cards", "Combos", "Hunts", "Damage" };

    private static string Relics(WaveManager.VoyageTotals run)
    {
        var owned = run.Relics.Owned;
        return owned.Count == 0 ? "No relics" : owned.Count == 1 ? owned[0].Name : owned[0].Name + "  +  " + owned[1].Name;
    }

    private void UpdateLog()
    {
        var manager = WaveManager.Instance;
        var run = manager ? manager.Run : null;
        if (book)
        {
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape)) CloseLog();
            return;
        }
        bool show = run != null && Time.timeScale > 0 && !manager.Preparation.Shopping;
        if (logButton) logButton.gameObject.SetActive(show);
        if (!show)
        {
            if (secretLine) secretLine.gameObject.SetActive(false);
            if (run == null) displayed = null;
            return;
        }
        if (!logButton)
        {
            logButton = WoodButton(coinFrame.transform, "Ship log", -83, -154, 368, 120);
            primaryLine = ShopLabel(logButton.transform, "", 0, 30, 330, 34, 27, Brass);
            nextLine = ShopLabel(logButton.transform, "", 0, 0, 330, 30, 24, Cream);
            relicLine = ShopLabel(logButton.transform, "", 0, -30, 330, 32, 24, Cream);
            Bind(logButton, OpenLog);
            secretLine = Caption(player.levelText.canvas.rootCanvas.transform, "Secret discovery", 0, -290, 920, 60, 36, true);
            secretLine.color = Brass;
            secretLine.gameObject.SetActive(false);
        }
        if (run != displayed)
        {
            displayed = run;
            seenSecret = null;
            nextRead = secretUntil = 0;
        }
        if (Input.GetKeyDown(KeyCode.Tab)) { OpenLog(); return; }
        if (run.Log.Secret != seenSecret)
        {
            seenSecret = run.Log.Secret;
            secretLine.text = "Secret discovered   •   " + seenSecret;
            secretUntil = Time.time + 3;
        }
        secretLine.gameObject.SetActive(Time.time < secretUntil);
        if (Time.unscaledTime < nextRead) return;
        nextRead = Time.unscaledTime + .25f;
        int n = manager.currentWave + (manager.Preparation.Active ? 2 : 1);
        string next = n <= 5 ? "Branch 5" : n <= 10 ? "Relic 10" : n <= 15 ? "Specialization 15" :
            n <= 20 ? "Relic 20" : n <= 25 ? "Legendary 25" : "Final boss 30";
        primaryLine.text = $"{run.Log.Primary}   /   {run.Log.Tier}";
        nextLine.text = $"{run.Souls.Earned} Souls    •    {next}";
        relicLine.text = Relics(run) + "   [Tab]";
    }

    private List<string>[] Snapshot(WaveManager.VoyageTotals run)
    {
        var pages = new List<string>[Sections.Length];
        for (int i = 0; i < pages.Length; i++) pages[i] = new();
        var p = player.playerStats;
        var log = run.Log;
        var market = run.Market;
        var rewards = player.rewardSelection;
        var equipped = EvolutionOffer.Available(new WeaponEvolution(), 5, rewards.weaponUnlocks, rewards.checkboxCtrl);
        pages[0].Add(log.Primary + "   /   " + log.Tier);
        pages[0].Add(log.Choices);
        pages[0].Add($"Gold earned {run.Gold.Earned}   •   Unspent {run.Gold.Balance}   •   Souls {run.Souls.Earned}");
        pages[0].Add($"Hull {p.currentHealth}/{p.maxHealth}    Armor {p.armor:0.#}    Regen {p.lifeRegen:0.#}/s    Speed {p.moveSpeed:0.##}");
        pages[0].Add($"Damage x{p.dmgMultiplier:0.##}    Taken x{p.DamageTakenMultiplier:0.##}    XP x{p.xpMultiplier:0.##}    Luck {p.luck:0.#}");
        foreach (var relic in run.Relics.Owned) pages[0].Add(relic.Name + "    /    " + relic.Description);
        if (run.Relics.Owned.Count == 0) pages[0].Add("Relics are awarded after waves 10 and 20.");
        foreach (var option in equipped)
        {
            var kind = option.Weapon;
            string stats;
            if (kind == WeaponKind.HandCannon || kind == WeaponKind.DoubleCannon)
            {
                var gun = new CannonStats(p, kind, market.Ammunition);
                var build = new BroadsideBuild(run.Evolution, market.Ammunition);
                bool side = kind == WeaponKind.DoubleCannon;
                float interval = side ? build.Interval(gun.Interval) : gun.Interval;
                stats = $"{gun.Damage:0.#} dmg   /   {interval:0.##}s   /   {gun.CriticalChance:P0} crit";
                if (side) stats += $"   /   {build.Guns(gun.ShotsPerSide)} per side";
            }
            else if (kind == WeaponKind.Barrels)
            {
                var barrel = new BarrelStats(p);
                stats = $"{barrel.Damage:0.#} dmg   /   {barrel.Cooldown:0.##}s   /   {barrel.Radius * run.Cannon.Build.Radius:0.#} radius";
            }
            else if (kind == WeaponKind.Harpoon)
                stats = $"{18 * p.dmgMultiplier:0.#} dmg   /   {p.maxDistance:0.#} reach   /   {p.launchSpeed:0.#} speed";
            else
                stats = $"{new MusketeerBuild(run.Evolution, market.Ammunition).Size(p.musketCount)} gunners   /   {p.musketDamage * p.dmgMultiplier:0.#} dmg   /   {p.musketReload:0.##}s reload";
            pages[1].Add(option.WeaponName + (kind == run.Evolution.Primary ? "   *   " : "   /   ") + stats);
        }
        pages[1].Add("Primary   /   " + log.Choices);
        foreach (GearSlot slot in System.Enum.GetValues(typeof(GearSlot)))
        {
            int index = market.EquippedIndex(slot);
            pages[2].Add(slot + "    /    " + (index < 0 ? "Empty" : market.Owned(index).Name + "    " + market.Owned(index).Fitting.label));
        }
        for (int i = 0; i < market.OwnedCount; i++)
            pages[2].Add(market.Owned(i).Name + "    /    " + market.Owned(i).Description);
        pages[3].AddRange(log.Cards);
        foreach (var recipe in log.Discovered())
        {
            var parts = new List<string>();
            foreach (var item in MerchantItem.Catalog)
                if ((item.Modifier & recipe.Items) != 0) parts.Add(item.Name);
            string state = (market.Ammunition & recipe.Items) == recipe.Items ? "Active" : "Inactive";
            pages[4].Add(state + (recipe.Id.EndsWith("10") ? " secret" : "") + "   /   " + recipe.Name +
                "    •    " + recipe.Evolution + " + " + string.Join(" + ", parts));
            pages[4].Add(recipe.Description);
        }
        var hunt = WaveManager.Instance.Horde;
        if (hunt != null) pages[5].Add($"{hunt.Scroll.Name}    /    {hunt.Kills} of {hunt.Scroll.Count}    /    +{hunt.Scroll.Reward} Souls");
        else if (market.CanHunt && market.Contract != null) pages[5].Add("Selected    /    " + market.Contract.Name);
        if (market.Saved != null) pages[5].Add($"Kept through wave {market.ExpiresAfter}    /    {market.Saved.Name}");
        pages[5].Add($"Completed {log.Completed}    /    {log.Prizes} Souls from contracts");
        pages[5].AddRange(log.Hunts);
        float total = 0;
        foreach (float amount in log.Damage) total += amount;
        pages[6].Add($"Total damage    /    {total:N0}");
        for (int i = 0; i < log.Damage.Length; i++)
            pages[6].Add($"{VoyageLog.Weapon((WeaponKind)i)}    /    {log.Damage[i]:N0}    •    {log.Damage[i] / Mathf.Max(1, total):P0}");
        return pages;
    }

    private void OpenLog()
    {
        var manager = WaveManager.Instance;
        if (!manager || manager.Run == null || Time.timeScale <= 0 || manager.Preparation.Shopping) return;
        ShowLog(Snapshot(manager.Run), false);
    }

    public void CaptureReport(WaveManager.VoyageTotals run, Transform sheet)
    {
        reportPages = run == null ? null : Snapshot(run);
        var existing = sheet.Find("Full report");
        if (existing) { existing.gameObject.SetActive(run != null); return; }
        if (run == null) return;
        var full = WoodButton(sheet, "Full report", 333, 272, 228, 70);
        ShopLabel(full.transform, "Ship log", 0, 0, 190, 48, 32, Brass);
        Bind(full, () => ShowLog(reportPages, true));
    }

    private void ShowLog(List<string>[] pages, bool report)
    {
        if (book || pages == null) return;
        bookSpeed = Time.timeScale;
        Time.timeScale = 0;
        var canvas = player.levelText.canvas.rootCanvas.transform;
        var shade = Block(canvas, "Captain's log", 0, 0, 0, 0, new Color32(5, 14, 33, 225));
        shade.raycastTarget = true;
        book = shade.rectTransform;
        book.anchorMin = Vector2.zero;
        book.anchorMax = Vector2.one;
        var panel = Paper(book, 0, 0, 1370, 818);
        panel.pixelsPerUnitMultiplier = .48f;
        var root = panel.transform;
        var bounds = ((RectTransform)canvas).rect.size;
        root.localScale = Vector3.one * Mathf.Min(1, bounds.x / 1410, bounds.y / 855);
        ShopLabel(root, report ? "Voyage report" : "Captain's log", 0, 312, 850, 90, 68, Rust);
        var tabs = new Image[Sections.Length];
        var rows = new Text[7];
        int section = 0, start = 0;
        Text footer = ShopLabel(root, "", 0, -306, 490, 48, 29, Ink);
        var prev = WoodButton(root, "Previous page", -413, -304, 210, 69);
        var next = WoodButton(root, "Next page", 413, -304, 210, 69);
        var close = WoodButton(root, "Close log", 496, 309, 192, 65);
        ShopLabel(close.transform, "Close", 0, 0, 158, 44, 30, Brass);
        ShopLabel(prev.transform, "Previous", 0, 0, 180, 44, 30, Brass);
        ShopLabel(next.transform, "Next", 0, 0, 180, 44, 30, Brass);
        Bind(close, CloseLog);
        void Draw()
        {
            var list = pages[section];
            for (int i = 0; i < tabs.Length; i++) tabs[i].color = i == section ? Brass : Color.white;
            for (int i = 0; i < rows.Length; i++)
            {
                int index = start + i;
                rows[i].text = index < list.Count ? list[index] : index == 0 ?
                    (section == 3 ? "No cards collected yet" : "No combos discovered yet") : "";
            }
            prev.gameObject.SetActive(start > 0);
            next.gameObject.SetActive(start + rows.Length < list.Count);
            footer.text = $"Page {start / rows.Length + 1} of {Mathf.Max(1, (list.Count + rows.Length - 1) / rows.Length)}";
        }
        Bind(prev, () => { start -= rows.Length; Draw(); });
        Bind(next, () => { start += rows.Length; Draw(); });
        for (int i = 0; i < tabs.Length; i++)
        {
            int pick = i;
            var tab = tabs[i] = WoodButton(root, "Log " + Sections[i], (i - 3) * 167, 213, 162, 68);
            ShopLabel(tab.transform, Sections[i], 0, 0, 143, 45, 28, Cream);
            Bind(tab, () => { section = pick; start = 0; Draw(); VoyageSounds.Current?.MenuClick(); });
        }
        for (int i = 0; i < rows.Length; i++)
        {
            float y = 131 - i * 58;
            if (i % 2 == 0) Block(root, "Stripe", 0, y, 1168, 57, new Color(.26f,.12f,.03f,.08f));
            rows[i] = ShopLabel(root, "Entry", 0, y, 1112, 54, 32, i == 0 ? Rust : Ink);
            rows[i].alignment = TextAnchor.MiddleLeft;
        }
        Draw();
    }

    private void CloseLog()
    {
        if (!book) return;
        book.gameObject.SetActive(false);
        Destroy(book.gameObject);
        book = null;
        Time.timeScale = bookSpeed;
    }
}
