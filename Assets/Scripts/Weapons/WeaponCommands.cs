using UnityEngine;
using UnityEngine.EventSystems;

public static class WeaponCommands
{
    public static bool Paused => Time.timeScale <= 0 || WaveManager.Instance?.Preparation.Shopping == true;

    // Automatic fire stays on the gun's own timer.
    public static bool Pressed(WeaponKind weapon, bool continuous = false) => weapon switch
    {
        WeaponKind.HandCannon => (continuous ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0)) &&
            !(WaveManager.Instance?.Preparation.Active == true &&
              EventSystem.current?.IsPointerOverGameObject() == true),
        WeaponKind.Harpoon => Input.GetMouseButtonDown(1),
        WeaponKind.Barrels => Input.GetKeyDown(KeyCode.Space),
        _ => false
    };
}
