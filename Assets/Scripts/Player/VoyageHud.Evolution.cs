using UnityEngine;
using UnityEngine.UI;

public sealed partial class VoyageHud
{
    private RectTransform evolutionPanel;
    private float evolutionSpeed;
    public bool ChoosingEvolution => evolutionPanel;

    public void ShowEvolution(WaveManager.VoyageTotals voyage, EvolutionOffer[] offers)
    {
        if (ChoosingEvolution || offers.Length == 0) return;
        evolutionSpeed = Time.timeScale;
        Time.timeScale = 0;
        var canvas = player.levelText.canvas.rootCanvas.transform;
        var shade = Block(canvas, "Weapon evolution", 0, 0, 0, 0, new Color32(5, 14, 33, 215));
        shade.raycastTarget = true;
        var panel = evolutionPanel = shade.rectTransform;
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        var waveNumber = offers[0].Wave;
        var tier = waveNumber == 5 ? "Choose your branch" :
            waveNumber == 15 ? "Choose a specialization" : "Choose your legendary";
        ShopLabel(panel, $"WAVE {waveNumber} CLEARED    /    WEAPON EVOLUTION", 0, 393, 980, 46, 30, Brass);
        ShopLabel(panel, tier, 0, 322, 1280, 96, 76, Cream);
        var path = ShopLabel(panel, "Build", 0, 164, 1200, 46, 31, Cream);
        var confirm = WoodButton(panel, "Confirm evolution", 0, -302, 470, 86);
        confirm.transform.SetAsLastSibling();
        var confirmText = ShopLabel(confirm.transform, "Confirm", 0, 0, 444, 60, 32, Brass);
        ShopLabel(panel, "Choose one ability   /   Lasts for this voyage", 0, -390, 1070, 46, 27, Cream);

        var tabs = new Image[offers.Length];
        var slots = new Image[3];
        var titles = new Text[3];
        var descriptions = new Text[3];
        var symbols = new RawImage[3];
        var atlas = Resources.Load<Texture2D>("Merchant/Evolution");
        int selected = -1;
        EvolutionOffer offer = null;
        Bind(confirm, () =>
        {
            if (panel != evolutionPanel || selected < 0 || WaveManager.Instance?.Run != voyage) return;
            var rewards = player.rewardSelection;
            var available = EvolutionOffer.Available(voyage.Evolution, waveNumber,
                rewards.weaponUnlocks, rewards.checkboxCtrl);
            if (System.Array.Exists(available, item => item.Weapon == offer.Weapon) &&
                voyage.Evolution.TryChoose(offer.Weapon, waveNumber, selected))
                VoyageSounds.Current?.Purchase();
            CloseEvolution();
        });
        var confirmButton = confirm.GetComponent<Button>();

        void SelectOption(int index)
        {
            selected = index;
            for (int i = 0; i < slots.Length; i++)
            {
                bool chosen = i == index;
                slots[i].color = index < 0 || chosen ? Color.white : new Color(.73f, .72f, .7f);
                slots[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 425, chosen ? -31 : -51);
                titles[i].color = chosen ? Rust : Ink;
            }
            confirmButton.interactable = index >= 0;
            confirmText.text = index < 0 ? "Select an ability" : "Confirm " + offer.Choices[index].Name;
            if (index >= 0) VoyageSounds.Current?.CardLift();
        }

        void SelectWeapon(int index)
        {
            offer = offers[index];
            path.text = waveNumber == 5 ? "Your primary weapon stays with you for this voyage." : offer.PreviousChoices;
            for (int i = 0; i < tabs.Length; i++) tabs[i].color = i == index ? Brass : Color.white;
            for (int i = 0; i < slots.Length; i++)
            {
                var option = offer.Choices[i];
                titles[i].text = option.Name;
                descriptions[i].text = option.Description;
                symbols[i].color = offer.Weapon == WeaponKind.DoubleCannon ? new Color(.56f, .9f, 1) :
                    offer.Weapon == WeaponKind.Barrels ? new Color(1, .73f, .42f) :
                    offer.Weapon == WeaponKind.Harpoon ? new Color(.54f, 1, .81f) : Color.white;
                symbols[i].uvRect = new Rect(option.Icon / 9f, 0, 1f / 9, 1);
            }
            SelectOption(-1);
        }

        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            var tab = tabs[i] = WoodButton(panel, "Primary " + offers[i].WeaponName,
                (i - (tabs.Length - 1) * .5f) * 289, 225, 280, 72);
            tab.transform.SetAsLastSibling();
            ShopLabel(tab.transform, offers[i].WeaponName, 0, 0, 250, 47, 31, Brass);
            if (tabs.Length > 1) Bind(tab, () => SelectWeapon(index));
        }
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            var slot = slots[i] = Paper(panel, 0, 0, 392, 355);
            slot.name = "Evolution option " + (i + 1);
            slot.transform.SetAsLastSibling();
            Bind(slot, () => SelectOption(index));
            symbols[i] = Block(slot.transform, "Emblem", 0, 80, 132, 132, Color.white);
            symbols[i].texture = atlas;
            titles[i] = ShopLabel(slot.transform, "Ability", 0, -15, 347, 54, 37, Ink);
            Block(slot.transform, "Rule", 0, -48, 246, 4, Rust);
            descriptions[i] = ShopLabel(slot.transform, "Effect", 0, -95, 330, 88, 27, Ink);
        }
        SelectWeapon(0);
        VoyageSounds.Current?.CardLift();
    }

    public void CloseEvolution()
    {
        if (!evolutionPanel) return;
        evolutionPanel.gameObject.SetActive(false);
        Destroy(evolutionPanel.gameObject);
        evolutionPanel = null;
        Time.timeScale = evolutionSpeed;
    }
}
