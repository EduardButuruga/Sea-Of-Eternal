using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UnlockManager : MonoBehaviour
{
    [System.Serializable]
    public class Weapon
    {
        public string name;
        public int price;
        public Image weaponImage;
        public Button buyButton;
        public Text priceText;
        public GameObject associatedBuilding;
        public GameObject weaponGameObject;
        public bool unlocksBarrels;
        public Button relatedUnlockButton;
        public MonoBehaviour scriptToEnable;
        [System.NonSerialized] public Color lockedColor;
        [System.NonSerialized] public bool initiallyActive;
    }

    public const string CrewName = "Musketeers";
    public const int CrewPrice = 45;

    public void BuyCrew()
    {
        if (weaponUnlocks.isMusketeersUnlocked || !CoinManager.instance.TrySpendInPort(CrewPrice)) return;
        weaponUnlocks.isMusketeersUnlocked = true;
        weaponUnlocks.equipMusketeers = true;
    }

    public Weapon[] weapons;
    public PlayerCtrl playerCtrl;
    public WeaponUnlocks weaponUnlocks; // Referință la WeaponUnlocks

    void Start()
    {
        foreach (var weapon in weapons)
        {
            weapon.lockedColor = weapon.weaponImage.color;
            weapon.initiallyActive = weapon.weaponGameObject && weapon.weaponGameObject.activeSelf;
            if (weapon.price == 0)
            {
                SetOwned(weapon, true);
                continue;
            }
            weapon.priceText.text = weapon.price.ToString();
            weapon.buyButton.onClick.AddListener(() => BuyWeapon(weapon));

            if (weapon.relatedUnlockButton != null)
            {
                weapon.relatedUnlockButton.gameObject.SetActive(false);
            }

            if (weapon.scriptToEnable != null)
            {
                weapon.scriptToEnable.enabled = false;
            }
        }
    }

    private void BuyWeapon(Weapon weapon)
    {
        if (weapon.buyButton.gameObject.activeSelf && CoinManager.instance.TrySpendInPort(weapon.price))
            SetOwned(weapon, true);
    }

    public void UpdateWeaponStates(List<string> unlockedWeapons, bool crewDisabled = false)
    {
        weaponUnlocks.isMusketeersUnlocked = unlockedWeapons.Contains(CrewName);
        weaponUnlocks.equipMusketeers = !crewDisabled;
        // Loading replaces ownership, including purchases made since the last save.
        foreach (var weapon in weapons)
            SetOwned(weapon, weapon.price == 0 || unlockedWeapons.Contains(weapon.name));
    }

    private void SetOwned(Weapon weapon, bool owned)
    {
        weapon.weaponImage.color = owned ? Color.white : weapon.lockedColor;
        weapon.buyButton.gameObject.SetActive(!owned);
        weapon.priceText.gameObject.SetActive(!owned);
        if (weapon.associatedBuilding) weapon.associatedBuilding.SetActive(owned);
        if (weapon.weaponGameObject) weapon.weaponGameObject.SetActive(owned || weapon.initiallyActive);
        if (weapon.unlocksBarrels) playerCtrl.areBarrelsUnlocked = owned;
        if (weapon.relatedUnlockButton) weapon.relatedUnlockButton.gameObject.SetActive(owned);
        if (weapon.scriptToEnable) weapon.scriptToEnable.enabled = owned;

        switch (weapon.name)
        {
            case "Cannon":
                weaponUnlocks.isHandCannonUnlocked = owned;
                break;
            case "Harpoon":
                weaponUnlocks.isHarpoonUnlocked = owned;
                break;
            case "Tunuri":
                weaponUnlocks.isDoubleCannonUnlocked = owned;
                break;
            case "Explosive Barrel":
                weaponUnlocks.isBarrelUnlocked = owned;
                break;
        }
    }
}
