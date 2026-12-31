using UnityEngine;

public sealed class HarpoonStatus : MonoBehaviour
{
    private GameObject scope;
    private float pinnedUntil, slowUntil;

    public static float Speed(Component actor)
    {
        if (!actor.TryGetComponent(out HarpoonStatus effect) || !effect.scope || !effect.scope.activeSelf) return 1;
        return effect.pinnedUntil > Time.time ? 0 : effect.slowUntil > Time.time ? .5f : 1;
    }

    public static void Apply(IFlatDamageTarget target, GameObject scope, float seconds, bool pin)
    {
        var actor = (Component)target;
        if (!actor.TryGetComponent(out HarpoonStatus effect))
            effect = actor.gameObject.AddComponent<HarpoonStatus>();
        if (effect.scope != scope)
        {
            effect.scope = scope;
            effect.pinnedUntil = effect.slowUntil = 0;
        }
        bool boss = target is not maxHealth;
        if (pin && !boss) effect.pinnedUntil = Mathf.Max(effect.pinnedUntil, Time.time + seconds);
        else effect.slowUntil = Mathf.Max(effect.slowUntil, Time.time + (boss ? .5f : seconds));
    }
}
