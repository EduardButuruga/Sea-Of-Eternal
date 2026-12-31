using System;
using UnityEngine;

public class WeaponUnlocks : MonoBehaviour
{
    public bool isHandCannonUnlocked = false;
    public bool isHarpoonUnlocked = false;
    public bool isDoubleCannonUnlocked = false;
    public bool isBarrelUnlocked = false;

    public bool isMusketeersUnlocked;
    public bool equipMusketeers = true;
    public bool MusketeersActive => isMusketeersUnlocked && equipMusketeers;

    internal static WeaponUnlocks FindWithTag(string v)
    {
        throw new NotImplementedException();
    }
}
